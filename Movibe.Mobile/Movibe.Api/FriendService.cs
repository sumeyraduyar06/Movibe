using Microsoft.EntityFrameworkCore;
using Movibe.Shared;

namespace Movibe.Api
{
    public class FriendService //arkadaşlık ve engelleme iş kurallarını ve veritabanı işlemlerini yönetir
    {
        private readonly AppDbContext _dbContext;

        public FriendService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<UserSearchResultDto>> SearchUsersAsync(
            Guid currentUserId,
            string? query,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return [];
            }

            var normalizedQuery = query.Trim().ToLowerInvariant();

            //her iki yöndeki engelleme kayıtlarını bul (arama sonuçlarından çıkarılacak)
            var blockedUserIds = await _dbContext.UserBlocks
                .AsNoTracking()
                .Where(b => b.BlockerUserId == currentUserId || b.BlockedUserId == currentUserId)
                .Select(b => b.BlockerUserId == currentUserId ? b.BlockedUserId : b.BlockerUserId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var matchingUsers = await _dbContext.Users
                .AsNoTracking()
                .Where(u => u.UserId != currentUserId
                    && !blockedUserIds.Contains(u.UserId)
                    && u.Username.ToLower().Contains(normalizedQuery))
                .OrderBy(u => u.Username)
                .Take(50)
                .ToListAsync(cancellationToken);

            if (matchingUsers.Count == 0)
            {
                return [];
            }

            var matchedUserIds = matchingUsers.Select(u => u.UserId).ToList();

            //eşleşen kullanıcılarla mevcut aktif arkadaşlık/istek kayıtlarını tek sorguda çek
            var activeFriendships = await _dbContext.Friendships
                .AsNoTracking()
                .Where(f => f.Status != FriendshipStatus.Rejected
                    && ((f.SenderUserId == currentUserId && matchedUserIds.Contains(f.RecipientUserId))
                        || (f.RecipientUserId == currentUserId && matchedUserIds.Contains(f.SenderUserId))))
                .ToListAsync(cancellationToken);

            var results = new List<UserSearchResultDto>(matchingUsers.Count);

            foreach (var user in matchingUsers)
            {
                var friendship = activeFriendships.FirstOrDefault(f =>
                    (f.SenderUserId == currentUserId && f.RecipientUserId == user.UserId)
                    || (f.SenderUserId == user.UserId && f.RecipientUserId == currentUserId));

                var relationStatus = friendship switch
                {
                    null => RelationshipStatus.None,
                    { Status: FriendshipStatus.Accepted } => RelationshipStatus.Accepted,
                    { Status: FriendshipStatus.Pending } when friendship.SenderUserId == currentUserId => RelationshipStatus.PendingSent,
                    { Status: FriendshipStatus.Pending } => RelationshipStatus.PendingReceived,
                    _ => RelationshipStatus.None
                };

                results.Add(new UserSearchResultDto
                {
                    UserId = user.UserId,
                    Username = user.Username,
                    FullName = user.FullName,
                    ProfilePhotoUrl = user.ProfilePhotoUrl,
                    RelationshipStatus = relationStatus
                });
            }

            return results;
        }

        public async Task<FriendshipStatus> SendRequestAsync(
            Guid senderUserId,
            Guid recipientUserId,
            CancellationToken cancellationToken = default)
        {
            if (recipientUserId == Guid.Empty)
            {
                throw new ArgumentException("Alıcı kullanıcı zorunludur.");
            }

            if (senderUserId == recipientUserId)
            {
                throw new ArgumentException("Kendinize arkadaşlık isteği gönderemezsiniz.");
            }

            var recipientExists = await _dbContext.Users
                .AsNoTracking()
                .AnyAsync(u => u.UserId == recipientUserId, cancellationToken);

            if (!recipientExists)
            {
                throw new KeyNotFoundException("Kullanıcı bulunamadı.");
            }

            var isBlocked = await HasBlockBetweenAsync(senderUserId, recipientUserId, cancellationToken);
            if (isBlocked)
            {
                throw new UnauthorizedAccessException("Engelleme nedeniyle bu kullanıcıya arkadaşlık isteği gönderilemez.");
            }

            var existingFriendships = await _dbContext.Friendships
                .Where(f => (f.SenderUserId == senderUserId && f.RecipientUserId == recipientUserId)
                    || (f.SenderUserId == recipientUserId && f.RecipientUserId == senderUserId))
                .ToListAsync(cancellationToken);

            if (existingFriendships.Any(f => f.Status == FriendshipStatus.Accepted))
            {
                throw new InvalidOperationException("Bu kullanıcı ile zaten arkadaşsınız.");
            }

            var sameDirection = existingFriendships.FirstOrDefault(f =>
                f.SenderUserId == senderUserId && f.RecipientUserId == recipientUserId);

            if (sameDirection is { Status: FriendshipStatus.Pending })
            {
                throw new InvalidOperationException("Bu kullanıcıya zaten bekleyen bir arkadaşlık isteğiniz var.");
            }

            var reverseDirection = existingFriendships.FirstOrDefault(f =>
                f.SenderUserId == recipientUserId && f.RecipientUserId == senderUserId);

            var now = DateTimeOffset.UtcNow;

            //karşılıklı bekleyen istek çakışması: mevcut ters yönlü istek otomatik olarak Accepted yapılır
            if (reverseDirection is { Status: FriendshipStatus.Pending })
            {
                reverseDirection.Status = FriendshipStatus.Accepted;
                reverseDirection.UpdatedAt = now;

                if (sameDirection is not null)
                {
                    _dbContext.Friendships.Remove(sameDirection);
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                return FriendshipStatus.Accepted;
            }

            //reddedilen isteğin yeniden gönderilmesi: aynı yöndeki satır güncellenir
            if (sameDirection is { Status: FriendshipStatus.Rejected })
            {
                sameDirection.Status = FriendshipStatus.Pending;
                sameDirection.CreatedAt = now;
                sameDirection.UpdatedAt = now;

                if (reverseDirection is not null)
                {
                    _dbContext.Friendships.Remove(reverseDirection);
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                return FriendshipStatus.Pending;
            }

            //ters yönde reddedilmiş satır varsa yön güncellenerek tek satır korunur
            if (reverseDirection is { Status: FriendshipStatus.Rejected })
            {
                reverseDirection.SenderUserId = senderUserId;
                reverseDirection.RecipientUserId = recipientUserId;
                reverseDirection.Status = FriendshipStatus.Pending;
                reverseDirection.CreatedAt = now;
                reverseDirection.UpdatedAt = now;

                await _dbContext.SaveChangesAsync(cancellationToken);
                return FriendshipStatus.Pending;
            }

            var newRequest = new Friendship
            {
                Id = Guid.NewGuid(),
                SenderUserId = senderUserId,
                RecipientUserId = recipientUserId,
                Status = FriendshipStatus.Pending,
                CreatedAt = now,
                UpdatedAt = null
            };

            _dbContext.Friendships.Add(newRequest);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return FriendshipStatus.Pending;
        }

        public async Task<List<FriendRequestDto>> GetReceivedRequestsAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            return await (
                from friendship in _dbContext.Friendships.AsNoTracking()
                join sender in _dbContext.Users.AsNoTracking()
                    on friendship.SenderUserId equals sender.UserId
                where friendship.RecipientUserId == currentUserId
                    && friendship.Status == FriendshipStatus.Pending
                orderby friendship.CreatedAt descending
                select new FriendRequestDto
                {
                    FriendshipId = friendship.Id,
                    UserId = sender.UserId,
                    Username = sender.Username,
                    FullName = sender.FullName,
                    ProfilePhotoUrl = sender.ProfilePhotoUrl,
                    CreatedAt = friendship.CreatedAt
                })
                .ToListAsync(cancellationToken);
        }

        public async Task AcceptRequestAsync(
            Guid currentUserId,
            Guid requestId,
            CancellationToken cancellationToken = default)
        {
            if (requestId == Guid.Empty)
            {
                throw new ArgumentException("Geçersiz istek kimliği.");
            }

            var friendship = await _dbContext.Friendships
                .FirstOrDefaultAsync(f => f.Id == requestId, cancellationToken);

            if (friendship is null)
            {
                throw new KeyNotFoundException("Arkadaşlık isteği bulunamadı.");
            }

            if (friendship.RecipientUserId != currentUserId)
            {
                throw new UnauthorizedAccessException("Bu arkadaşlık isteğini kabul etme yetkiniz yok.");
            }

            if (friendship.Status != FriendshipStatus.Pending)
            {
                throw new ArgumentException("Yalnızca bekleyen arkadaşlık istekleri kabul edilebilir.");
            }

            var isBlocked = await HasBlockBetweenAsync(currentUserId, friendship.SenderUserId, cancellationToken);
            if (isBlocked)
            {
                throw new UnauthorizedAccessException("Engelleme nedeniyle bu istek kabul edilemez.");
            }

            friendship.Status = FriendshipStatus.Accepted;
            friendship.UpdatedAt = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task RejectRequestAsync(
            Guid currentUserId,
            Guid requestId,
            CancellationToken cancellationToken = default)
        {
            if (requestId == Guid.Empty)
            {
                throw new ArgumentException("Geçersiz istek kimliği.");
            }

            var friendship = await _dbContext.Friendships
                .FirstOrDefaultAsync(f => f.Id == requestId, cancellationToken);

            if (friendship is null)
            {
                throw new KeyNotFoundException("Arkadaşlık isteği bulunamadı.");
            }

            if (friendship.RecipientUserId != currentUserId)
            {
                throw new UnauthorizedAccessException("Bu arkadaşlık isteğini reddetme yetkiniz yok.");
            }

            if (friendship.Status != FriendshipStatus.Pending)
            {
                throw new ArgumentException("Yalnızca bekleyen arkadaşlık istekleri reddedilebilir.");
            }

            friendship.Status = FriendshipStatus.Rejected;
            friendship.UpdatedAt = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<FriendDto>> GetFriendsAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            var friendUserIds = await _dbContext.Friendships
                .AsNoTracking()
                .Where(f => f.Status == FriendshipStatus.Accepted
                    && (f.SenderUserId == currentUserId || f.RecipientUserId == currentUserId))
                .Select(f => f.SenderUserId == currentUserId ? f.RecipientUserId : f.SenderUserId)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (friendUserIds.Count == 0)
            {
                return [];
            }

            return await _dbContext.Users
                .AsNoTracking()
                .Where(u => friendUserIds.Contains(u.UserId))
                .OrderBy(u => u.Username)
                .Select(u => new FriendDto
                {
                    UserId = u.UserId,
                    Username = u.Username,
                    FullName = u.FullName,
                    ProfilePhotoUrl = u.ProfilePhotoUrl
                })
                .ToListAsync(cancellationToken);
        }

        public async Task RemoveFriendAsync(
            Guid currentUserId,
            Guid friendUserId,
            CancellationToken cancellationToken = default)
        {
            if (friendUserId == Guid.Empty)
            {
                throw new ArgumentException("Geçersiz kullanıcı kimliği.");
            }

            var friendship = await _dbContext.Friendships
                .FirstOrDefaultAsync(f => f.Status == FriendshipStatus.Accepted
                    && ((f.SenderUserId == currentUserId && f.RecipientUserId == friendUserId)
                        || (f.SenderUserId == friendUserId && f.RecipientUserId == currentUserId)),
                    cancellationToken);

            if (friendship is null)
            {
                throw new KeyNotFoundException("Arkadaşlık kaydı bulunamadı.");
            }

            //arkadaşlıktan çıkarmada kayıt veritabanından fiziksel olarak silinir
            _dbContext.Friendships.Remove(friendship);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task BlockUserAsync(
            Guid blockerUserId,
            Guid blockedUserId,
            CancellationToken cancellationToken = default)
        {
            if (blockedUserId == Guid.Empty)
            {
                throw new ArgumentException("Geçersiz kullanıcı kimliği.");
            }

            if (blockerUserId == blockedUserId)
            {
                throw new ArgumentException("Kendinizi engelleyemezsiniz.");
            }

            var targetExists = await _dbContext.Users
                .AsNoTracking()
                .AnyAsync(u => u.UserId == blockedUserId, cancellationToken);

            if (!targetExists)
            {
                throw new KeyNotFoundException("Kullanıcı bulunamadı.");
            }

            var alreadyBlocked = await _dbContext.UserBlocks
                .AsNoTracking()
                .AnyAsync(b => b.BlockerUserId == blockerUserId && b.BlockedUserId == blockedUserId, cancellationToken);

            if (alreadyBlocked)
            {
                throw new InvalidOperationException("Bu kullanıcı zaten engellenmiş.");
            }

            //aradaki tüm arkadaşlık / istek kayıtları fiziksel olarak silinir; eski tavsiyeler silinmez
            var existingFriendships = await _dbContext.Friendships
                .Where(f => (f.SenderUserId == blockerUserId && f.RecipientUserId == blockedUserId)
                    || (f.SenderUserId == blockedUserId && f.RecipientUserId == blockerUserId))
                .ToListAsync(cancellationToken);

            if (existingFriendships.Count > 0)
            {
                _dbContext.Friendships.RemoveRange(existingFriendships);
            }

            _dbContext.UserBlocks.Add(new UserBlock
            {
                BlockerUserId = blockerUserId,
                BlockedUserId = blockedUserId,
                CreatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task UnblockUserAsync(
            Guid blockerUserId,
            Guid blockedUserId,
            CancellationToken cancellationToken = default)
        {
            if (blockedUserId == Guid.Empty)
            {
                throw new ArgumentException("Geçersiz kullanıcı kimliği.");
            }

            var block = await _dbContext.UserBlocks
                .FirstOrDefaultAsync(b => b.BlockerUserId == blockerUserId && b.BlockedUserId == blockedUserId,
                    cancellationToken);

            if (block is null)
            {
                throw new KeyNotFoundException("Engelleme kaydı bulunamadı.");
            }

            _dbContext.UserBlocks.Remove(block);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<FriendDto>> GetBlockedUsersAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            return await (
                from block in _dbContext.UserBlocks.AsNoTracking()
                join blocked in _dbContext.Users.AsNoTracking()
                    on block.BlockedUserId equals blocked.UserId
                where block.BlockerUserId == currentUserId
                orderby block.CreatedAt descending
                select new FriendDto
                {
                    UserId = blocked.UserId,
                    Username = blocked.Username,
                    FullName = blocked.FullName,
                    ProfilePhotoUrl = blocked.ProfilePhotoUrl
                })
                .ToListAsync(cancellationToken);
        }

        private Task<bool> HasBlockBetweenAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken)
        {
            return _dbContext.UserBlocks
                .AsNoTracking()
                .AnyAsync(b => (b.BlockerUserId == firstUserId && b.BlockedUserId == secondUserId)
                    || (b.BlockerUserId == secondUserId && b.BlockedUserId == firstUserId),
                    cancellationToken);
        }
    }
}

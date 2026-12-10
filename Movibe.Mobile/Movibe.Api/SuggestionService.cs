using Microsoft.EntityFrameworkCore;
using Movibe.Shared;

namespace Movibe.Api
{
    public class SuggestionService //arkadaşlar arası film tavsiyesi iş kurallarını ve veritabanı işlemlerini yönetir
    {
        private readonly AppDbContext _dbContext;
        private readonly TmdbService _tmdbService;

        public SuggestionService(AppDbContext dbContext, TmdbService tmdbService)
        {
            _dbContext = dbContext;
            _tmdbService = tmdbService;
        }

        public async Task<MovieSuggestionDto> CreateSuggestionAsync(
            Guid senderUserId,
            CreateMovieSuggestionDto dto,
            CancellationToken cancellationToken = default)
        {
            if (dto.RecipientUserId == Guid.Empty)
            {
                throw new ArgumentException("Alıcı kullanıcı zorunludur.");
            }

            if (senderUserId == dto.RecipientUserId)
            {
                throw new ArgumentException("Kendinize film tavsiyesi gönderemezsiniz.");
            }

            if (dto.TmdbId <= 0)
            {
                throw new ArgumentException("Geçerli bir film seçiniz.");
            }

            var normalizedMessage = string.IsNullOrWhiteSpace(dto.Message)
                ? null
                : dto.Message.Trim();

            if (normalizedMessage is not null && normalizedMessage.Length > 250)
            {
                throw new ArgumentException("Tavsiye notu en fazla 250 karakter olabilir.");
            }

            var recipient = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == dto.RecipientUserId, cancellationToken);

            if (recipient is null)
            {
                throw new KeyNotFoundException("Kullanıcı bulunamadı.");
            }

            var sender = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == senderUserId, cancellationToken);

            if (sender is null)
            {
                throw new KeyNotFoundException("Kullanıcı bulunamadı.");
            }

            var isBlocked = await _dbContext.UserBlocks
                .AsNoTracking()
                .AnyAsync(b => (b.BlockerUserId == senderUserId && b.BlockedUserId == dto.RecipientUserId)
                    || (b.BlockerUserId == dto.RecipientUserId && b.BlockedUserId == senderUserId),
                    cancellationToken);

            if (isBlocked)
            {
                throw new UnauthorizedAccessException("Engelleme nedeniyle bu kullanıcıya film tavsiyesi gönderilemez.");
            }

            var areFriends = await _dbContext.Friendships
                .AsNoTracking()
                .AnyAsync(f => f.Status == FriendshipStatus.Accepted
                    && ((f.SenderUserId == senderUserId && f.RecipientUserId == dto.RecipientUserId)
                        || (f.SenderUserId == dto.RecipientUserId && f.RecipientUserId == senderUserId)),
                    cancellationToken);

            if (!areFriends)
            {
                throw new UnauthorizedAccessException("Yalnızca arkadaşlarınıza film tavsiyesi gönderebilirsiniz.");
            }

            var duplicateExists = await _dbContext.MovieSuggestions
                .AsNoTracking()
                .AnyAsync(s => s.SenderUserId == senderUserId
                    && s.RecipientUserId == dto.RecipientUserId
                    && s.TmdbId == dto.TmdbId,
                    cancellationToken);

            if (duplicateExists)
            {
                throw new InvalidOperationException("Bu filmi bu arkadaşınıza zaten tavsiye ettiniz.");
            }

            var suggestion = new MovieSuggestion
            {
                Id = Guid.NewGuid(),
                SenderUserId = senderUserId,
                RecipientUserId = dto.RecipientUserId,
                TmdbId = dto.TmdbId,
                Message = normalizedMessage,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.MovieSuggestions.Add(suggestion);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var movie = await GetMovieSummaryOrFallbackAsync(suggestion.TmdbId, cancellationToken);

            return new MovieSuggestionDto
            {
                Id = suggestion.Id,
                Movie = movie,
                SenderUserId = sender.UserId,
                SenderUsername = sender.Username,
                RecipientUserId = recipient.UserId,
                RecipientUsername = recipient.Username,
                Message = suggestion.Message,
                CreatedAt = suggestion.CreatedAt
            };
        }

        public async Task<List<MovieSuggestionDto>> GetReceivedSuggestionsAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            var blockedUserIds = await GetBlockedUserIdsAsync(currentUserId, cancellationToken);

            var rows = await (
                from suggestion in _dbContext.MovieSuggestions.AsNoTracking()
                join sender in _dbContext.Users.AsNoTracking()
                    on suggestion.SenderUserId equals sender.UserId
                join recipient in _dbContext.Users.AsNoTracking()
                    on suggestion.RecipientUserId equals recipient.UserId
                where suggestion.RecipientUserId == currentUserId
                    && !blockedUserIds.Contains(suggestion.SenderUserId)
                orderby suggestion.CreatedAt descending
                select new SuggestionRow(
                    suggestion.Id,
                    suggestion.TmdbId,
                    sender.UserId,
                    sender.Username,
                    recipient.UserId,
                    recipient.Username,
                    suggestion.Message,
                    suggestion.CreatedAt))
                .ToListAsync(cancellationToken);

            return await MapSuggestionsWithMoviesAsync(rows, cancellationToken);
        }

        public async Task<List<MovieSuggestionDto>> GetSentSuggestionsAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            var blockedUserIds = await GetBlockedUserIdsAsync(currentUserId, cancellationToken);

            var rows = await (
                from suggestion in _dbContext.MovieSuggestions.AsNoTracking()
                join sender in _dbContext.Users.AsNoTracking()
                    on suggestion.SenderUserId equals sender.UserId
                join recipient in _dbContext.Users.AsNoTracking()
                    on suggestion.RecipientUserId equals recipient.UserId
                where suggestion.SenderUserId == currentUserId
                    && !blockedUserIds.Contains(suggestion.RecipientUserId)
                orderby suggestion.CreatedAt descending
                select new SuggestionRow(
                    suggestion.Id,
                    suggestion.TmdbId,
                    sender.UserId,
                    sender.Username,
                    recipient.UserId,
                    recipient.Username,
                    suggestion.Message,
                    suggestion.CreatedAt))
                .ToListAsync(cancellationToken);

            return await MapSuggestionsWithMoviesAsync(rows, cancellationToken);
        }

        public async Task DeleteSuggestionAsync(
            Guid currentUserId,
            Guid suggestionId,
            CancellationToken cancellationToken = default)
        {
            if (suggestionId == Guid.Empty)
            {
                throw new ArgumentException("Geçersiz tavsiye kimliği.");
            }

            var suggestion = await _dbContext.MovieSuggestions
                .FirstOrDefaultAsync(s => s.Id == suggestionId, cancellationToken);

            if (suggestion is null)
            {
                throw new KeyNotFoundException("Film tavsiyesi bulunamadı.");
            }

            //yalnızca tavsiyeyi gönderen veya alan kullanıcı silebilir
            if (suggestion.SenderUserId != currentUserId && suggestion.RecipientUserId != currentUserId)
            {
                throw new UnauthorizedAccessException("Bu film tavsiyesini silme yetkiniz yok.");
            }

            _dbContext.MovieSuggestions.Remove(suggestion);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        private Task<List<Guid>> GetBlockedUserIdsAsync(Guid currentUserId, CancellationToken cancellationToken)
        {
            return _dbContext.UserBlocks
                .AsNoTracking()
                .Where(b => b.BlockerUserId == currentUserId || b.BlockedUserId == currentUserId)
                .Select(b => b.BlockerUserId == currentUserId ? b.BlockedUserId : b.BlockerUserId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        private async Task<List<MovieSuggestionDto>> MapSuggestionsWithMoviesAsync(
            List<SuggestionRow> rows,
            CancellationToken cancellationToken)
        {
            if (rows.Count == 0)
            {
                return [];
            }

            //tekrar eden TmdbId değerleri için TMDB'ye yalnızca bir kez istek atılır
            var moviesById = new Dictionary<int, MovieDto>();

            foreach (var tmdbId in rows.Select(r => r.TmdbId).Distinct())
            {
                moviesById[tmdbId] = await GetMovieSummaryOrFallbackAsync(tmdbId, cancellationToken);
            }

            return rows.Select(r => new MovieSuggestionDto
            {
                Id = r.Id,
                Movie = moviesById[r.TmdbId],
                SenderUserId = r.SenderUserId,
                SenderUsername = r.SenderUsername,
                RecipientUserId = r.RecipientUserId,
                RecipientUsername = r.RecipientUsername,
                Message = r.Message,
                CreatedAt = r.CreatedAt
            }).ToList();
        }

        private async Task<MovieDto> GetMovieSummaryOrFallbackAsync(int tmdbId, CancellationToken cancellationToken)
        {
            var movie = await _tmdbService.GetMovieSummaryAsync(tmdbId, cancellationToken);

            return movie ?? new MovieDto
            {
                TmdbId = tmdbId,
                Title = $"Film #{tmdbId}"
            };
        }

        private sealed record SuggestionRow(
            Guid Id,
            int TmdbId,
            Guid SenderUserId,
            string SenderUsername,
            Guid RecipientUserId,
            string RecipientUsername,
            string? Message,
            DateTimeOffset CreatedAt);
    }
}

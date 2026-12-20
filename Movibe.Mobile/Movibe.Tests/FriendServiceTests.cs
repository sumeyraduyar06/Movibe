using Microsoft.EntityFrameworkCore;
using Movibe.Api;
using Movibe.Shared;
using Xunit;

namespace Movibe.Tests
{
    public class FriendServiceTests
    {
        [Fact]
        public async Task SearchUsersAsync_EmptyOrWhitespaceQuery_ReturnsEmptyList()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            await db.SaveChangesAsync();

            var service = new FriendService(db);

            Assert.Empty(await service.SearchUsersAsync(alice.UserId, ""));
            Assert.Empty(await service.SearchUsersAsync(alice.UserId, "   "));
            Assert.Empty(await service.SearchUsersAsync(alice.UserId, null));
        }

        [Fact]
        public async Task SearchUsersAsync_CaseInsensitive_ExcludesSelfAndBlockedBothDirections_AndMapsRelationshipStatus()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice_dev");
            var bobNone = TestDbFactory.CreateUser("bob_dev");
            var carolSent = TestDbFactory.CreateUser("carol_dev");
            var daveReceived = TestDbFactory.CreateUser("dave_dev");
            var eveAccepted = TestDbFactory.CreateUser("eve_dev");
            var frankBlockedByMe = TestDbFactory.CreateUser("frank_dev");
            var graceBlockedMe = TestDbFactory.CreateUser("grace_dev");

            db.Users.AddRange(alice, bobNone, carolSent, daveReceived, eveAccepted, frankBlockedByMe, graceBlockedMe);
            db.Friendships.AddRange(
                new Friendship { SenderUserId = alice.UserId, RecipientUserId = carolSent.UserId, Status = FriendshipStatus.Pending },
                new Friendship { SenderUserId = daveReceived.UserId, RecipientUserId = alice.UserId, Status = FriendshipStatus.Pending },
                new Friendship { SenderUserId = eveAccepted.UserId, RecipientUserId = alice.UserId, Status = FriendshipStatus.Accepted });
            db.UserBlocks.AddRange(
                new UserBlock { BlockerUserId = alice.UserId, BlockedUserId = frankBlockedByMe.UserId },
                new UserBlock { BlockerUserId = graceBlockedMe.UserId, BlockedUserId = alice.UserId });
            await db.SaveChangesAsync();

            var service = new FriendService(db);
            var results = await service.SearchUsersAsync(alice.UserId, "  DEV  ");

            Assert.Equal(4, results.Count);
            Assert.DoesNotContain(results, r => r.UserId == alice.UserId);
            Assert.DoesNotContain(results, r => r.UserId == frankBlockedByMe.UserId);
            Assert.DoesNotContain(results, r => r.UserId == graceBlockedMe.UserId);

            Assert.Equal(RelationshipStatus.None, results.Single(r => r.UserId == bobNone.UserId).RelationshipStatus);
            Assert.Equal(RelationshipStatus.PendingSent, results.Single(r => r.UserId == carolSent.UserId).RelationshipStatus);
            Assert.Equal(RelationshipStatus.PendingReceived, results.Single(r => r.UserId == daveReceived.UserId).RelationshipStatus);
            Assert.Equal(RelationshipStatus.Accepted, results.Single(r => r.UserId == eveAccepted.UserId).RelationshipStatus);
        }

        [Fact]
        public async Task SendRequestAsync_SelfOrEmptyGuid_ThrowsArgumentException()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            db.Users.Add(alice);
            await db.SaveChangesAsync();

            var service = new FriendService(db);

            await Assert.ThrowsAsync<ArgumentException>(() => service.SendRequestAsync(alice.UserId, alice.UserId));
            await Assert.ThrowsAsync<ArgumentException>(() => service.SendRequestAsync(alice.UserId, Guid.Empty));
        }

        [Fact]
        public async Task SendRequestAsync_MissingUser_ThrowsKeyNotFoundException()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            db.Users.Add(alice);
            await db.SaveChangesAsync();

            var service = new FriendService(db);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SendRequestAsync(alice.UserId, Guid.NewGuid()));
        }

        [Fact]
        public async Task SendRequestAsync_DuplicatePendingOrAlreadyAccepted_ThrowsInvalidOperationException()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            var carol = TestDbFactory.CreateUser("carol");
            db.Users.AddRange(alice, bob, carol);
            db.Friendships.Add(new Friendship { SenderUserId = alice.UserId, RecipientUserId = carol.UserId, Status = FriendshipStatus.Accepted });
            await db.SaveChangesAsync();

            var service = new FriendService(db);

            var status = await service.SendRequestAsync(alice.UserId, bob.UserId);
            Assert.Equal(FriendshipStatus.Pending, status);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.SendRequestAsync(alice.UserId, bob.UserId));
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.SendRequestAsync(alice.UserId, carol.UserId));
        }

        [Fact]
        public async Task SendRequestAsync_MutualPendingRequest_AutoAcceptsAndUpdatesExistingRow()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            await db.SaveChangesAsync();

            var service = new FriendService(db);

            // Bob -> Alice Pending
            var firstStatus = await service.SendRequestAsync(bob.UserId, alice.UserId);
            Assert.Equal(FriendshipStatus.Pending, firstStatus);

            // Alice -> Bob gönderince mevcut istek otomatik Accepted olmalı (Karar 16)
            var secondStatus = await service.SendRequestAsync(alice.UserId, bob.UserId);
            Assert.Equal(FriendshipStatus.Accepted, secondStatus);

            var rows = await db.Friendships.ToListAsync();
            Assert.Single(rows);
            Assert.Equal(FriendshipStatus.Accepted, rows[0].Status);
            Assert.NotNull(rows[0].UpdatedAt);
        }

        [Fact]
        public async Task SendRequestAsync_AfterRejection_ReusesRowAndSetsPendingAgain()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            await db.SaveChangesAsync();

            var service = new FriendService(db);

            await service.SendRequestAsync(alice.UserId, bob.UserId);
            var received = await service.GetReceivedRequestsAsync(bob.UserId);
            var requestId = Assert.Single(received).FriendshipId;

            await service.RejectRequestAsync(bob.UserId, requestId);
            Assert.Empty(await service.GetReceivedRequestsAsync(bob.UserId));

            // Aynı yönde yeniden gönderim
            var resendStatus = await service.SendRequestAsync(alice.UserId, bob.UserId);
            Assert.Equal(FriendshipStatus.Pending, resendStatus);

            var rows = await db.Friendships.ToListAsync();
            Assert.Single(rows);
            Assert.Equal(FriendshipStatus.Pending, rows[0].Status);

            // Tekrar reddedip bu kez ters yönde (Bob -> Alice) gönderim
            await service.RejectRequestAsync(bob.UserId, rows[0].Id);
            var reverseResend = await service.SendRequestAsync(bob.UserId, alice.UserId);
            Assert.Equal(FriendshipStatus.Pending, reverseResend);

            rows = await db.Friendships.ToListAsync();
            Assert.Single(rows);
            Assert.Equal(bob.UserId, rows[0].SenderUserId);
            Assert.Equal(alice.UserId, rows[0].RecipientUserId);
        }

        [Fact]
        public async Task AcceptAndRejectRequestAsync_OnlyRecipientOnPendingRequest_EnforcesAuthorization()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            var charlie = TestDbFactory.CreateUser("charlie");
            db.Users.AddRange(alice, bob, charlie);
            await db.SaveChangesAsync();

            var service = new FriendService(db);
            await service.SendRequestAsync(alice.UserId, bob.UserId);
            var requestId = (await service.GetReceivedRequestsAsync(bob.UserId)).Single().FriendshipId;

            // Gönderen veya 3. kişi kabul/reddedemez
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.AcceptRequestAsync(alice.UserId, requestId));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.AcceptRequestAsync(charlie.UserId, requestId));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.RejectRequestAsync(charlie.UserId, requestId));

            // Var olmayan istek -> 404
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.AcceptRequestAsync(bob.UserId, Guid.NewGuid()));

            // Alıcı kabul eder
            await service.AcceptRequestAsync(bob.UserId, requestId);

            // Kabul edilmiş isteğe tekrar işlem yapılamaz -> 400
            await Assert.ThrowsAsync<ArgumentException>(() => service.AcceptRequestAsync(bob.UserId, requestId));
            await Assert.ThrowsAsync<ArgumentException>(() => service.RejectRequestAsync(bob.UserId, requestId));

            var aliceFriends = await service.GetFriendsAsync(alice.UserId);
            Assert.Single(aliceFriends, f => f.UserId == bob.UserId);
        }

        [Fact]
        public async Task RemoveFriendAsync_PhysicallyDeletesFriendshipRow()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            db.Friendships.Add(new Friendship { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, Status = FriendshipStatus.Accepted });
            await db.SaveChangesAsync();

            var service = new FriendService(db);
            await service.RemoveFriendAsync(alice.UserId, bob.UserId);

            Assert.Empty(await db.Friendships.ToListAsync());
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.RemoveFriendAsync(alice.UserId, bob.UserId));
        }

        [Fact]
        public async Task BlockAndUnblockUserAsync_DeletesFriendships_PreservesSuggestions_AndBlocksRequestsBothWays()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            db.Friendships.Add(new Friendship { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, Status = FriendshipStatus.Accepted });
            db.MovieSuggestions.Add(new MovieSuggestion { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, TmdbId = 550, Message = "Harika film" });
            await db.SaveChangesAsync();

            var service = new FriendService(db);

            await Assert.ThrowsAsync<ArgumentException>(() => service.BlockUserAsync(alice.UserId, alice.UserId));
            await Assert.ThrowsAsync<ArgumentException>(() => service.BlockUserAsync(alice.UserId, Guid.Empty));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.BlockUserAsync(alice.UserId, Guid.NewGuid()));

            await service.BlockUserAsync(alice.UserId, bob.UserId);

            // Tekrar engelleme -> 409
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.BlockUserAsync(alice.UserId, bob.UserId));

            // Friendship fiziksel silindi, MovieSuggestion korundu
            Assert.Empty(await db.Friendships.ToListAsync());
            Assert.Single(await db.MovieSuggestions.ToListAsync());

            // Her iki yönden de arkadaşlık isteği atılamaz -> 403
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.SendRequestAsync(alice.UserId, bob.UserId));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.SendRequestAsync(bob.UserId, alice.UserId));

            // Engellenenler listesi yalnızca engelleyenin listesinde görünür
            var blockedByAlice = await service.GetBlockedUsersAsync(alice.UserId);
            Assert.Single(blockedByAlice, u => u.UserId == bob.UserId);
            Assert.Empty(await service.GetBlockedUsersAsync(bob.UserId));

            // Engel kaldırma
            await service.UnblockUserAsync(alice.UserId, bob.UserId);
            Assert.Empty(await service.GetBlockedUsersAsync(alice.UserId));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UnblockUserAsync(alice.UserId, bob.UserId));
        }
    }
}

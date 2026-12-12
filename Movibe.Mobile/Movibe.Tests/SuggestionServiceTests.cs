using System.Net;
using Movibe.Api;
using Movibe.Shared;
using Xunit;

namespace Movibe.Tests
{
    public class SuggestionServiceTests
    {
        [Fact]
        public async Task CreateSuggestionAsync_ValidFriend_TrimsMessageAndReturnsMovieSummary()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            db.Friendships.Add(new Friendship { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, Status = FriendshipStatus.Accepted });
            await db.SaveChangesAsync();

            var fakeTmdb = new FakeTmdbHttpMessageHandler();
            fakeTmdb.AddMovie(603, "The Matrix", "/matrix.jpg", "1999-03-31", [28, 878]);
            var service = new SuggestionService(db, fakeTmdb.CreateTmdbService());

            var result = await service.CreateSuggestionAsync(alice.UserId, new CreateMovieSuggestionDto
            {
                RecipientUserId = bob.UserId,
                TmdbId = 603,
                Message = "  Mutlaka izle!  "
            });

            Assert.Equal(603, result.Movie.TmdbId);
            Assert.Equal("The Matrix", result.Movie.Title);
            Assert.Equal("https://image.tmdb.org/t/p/w500/matrix.jpg", result.Movie.PosterUrl);
            Assert.Equal(1999, result.Movie.ReleaseYear);
            Assert.Equal("Mutlaka izle!", result.Message);
            Assert.Equal("alice", result.SenderUsername);
            Assert.Equal("bob", result.RecipientUsername);
            // Yalnızca tekil detay isteği atılmalı, credits isteği atılmamalı
            Assert.Single(fakeTmdb.RequestedUrls);
            Assert.DoesNotContain(fakeTmdb.RequestedUrls, u => u.Contains("credits", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public async Task CreateSuggestionAsync_InvalidInputs_ThrowsArgumentException()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            await db.SaveChangesAsync();

            var service = new SuggestionService(db, new FakeTmdbHttpMessageHandler().CreateTmdbService());

            await Assert.ThrowsAsync<ArgumentException>(() => service.CreateSuggestionAsync(alice.UserId,
                new CreateMovieSuggestionDto { RecipientUserId = Guid.Empty, TmdbId = 603 }));
            await Assert.ThrowsAsync<ArgumentException>(() => service.CreateSuggestionAsync(alice.UserId,
                new CreateMovieSuggestionDto { RecipientUserId = alice.UserId, TmdbId = 603 }));
            await Assert.ThrowsAsync<ArgumentException>(() => service.CreateSuggestionAsync(alice.UserId,
                new CreateMovieSuggestionDto { RecipientUserId = bob.UserId, TmdbId = 0 }));
            await Assert.ThrowsAsync<ArgumentException>(() => service.CreateSuggestionAsync(alice.UserId,
                new CreateMovieSuggestionDto { RecipientUserId = bob.UserId, TmdbId = 603, Message = new string('a', 251) }));
        }

        [Fact]
        public async Task CreateSuggestionAsync_NotAcceptedFriendOrBlocked_ThrowsUnauthorizedAccessException()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var stranger = TestDbFactory.CreateUser("stranger");
            var pendingUser = TestDbFactory.CreateUser("pendinguser");
            var blockedUser = TestDbFactory.CreateUser("blockeduser");
            db.Users.AddRange(alice, stranger, pendingUser, blockedUser);
            db.Friendships.Add(new Friendship { SenderUserId = alice.UserId, RecipientUserId = pendingUser.UserId, Status = FriendshipStatus.Pending });
            db.UserBlocks.Add(new UserBlock { BlockerUserId = blockedUser.UserId, BlockedUserId = alice.UserId });
            await db.SaveChangesAsync();

            var service = new SuggestionService(db, new FakeTmdbHttpMessageHandler().CreateTmdbService());

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateSuggestionAsync(alice.UserId,
                new CreateMovieSuggestionDto { RecipientUserId = stranger.UserId, TmdbId = 603 }));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateSuggestionAsync(alice.UserId,
                new CreateMovieSuggestionDto { RecipientUserId = pendingUser.UserId, TmdbId = 603 }));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateSuggestionAsync(alice.UserId,
                new CreateMovieSuggestionDto { RecipientUserId = blockedUser.UserId, TmdbId = 603 }));
        }

        [Fact]
        public async Task CreateSuggestionAsync_DuplicateSameFriendAndMovie_ThrowsInvalidOperationException()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            db.Friendships.Add(new Friendship { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, Status = FriendshipStatus.Accepted });
            await db.SaveChangesAsync();

            var fakeTmdb = new FakeTmdbHttpMessageHandler();
            fakeTmdb.AddMovie(550, "Fight Club");
            var service = new SuggestionService(db, fakeTmdb.CreateTmdbService());

            await service.CreateSuggestionAsync(alice.UserId, new CreateMovieSuggestionDto { RecipientUserId = bob.UserId, TmdbId = 550, Message = "   " });

            // Aynı (Sender, Recipient, TmdbId) tekrarı -> 409 Conflict (Karar 18)
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateSuggestionAsync(alice.UserId,
                new CreateMovieSuggestionDto { RecipientUserId = bob.UserId, TmdbId = 550 }));

            // Whitespace mesaj null kaydedilmiş olmalı
            Assert.Null(db.MovieSuggestions.Single().Message);
        }

        [Fact]
        public async Task GetReceivedAndSentSuggestionsAsync_HidesBlockedUsers_KeepsUnfriended_DeduplicatesTmdbCalls_AndFallsBackOn404()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob"); // arkadaşlıktan çıkarılmış ama engellenmemiş
            var carol = TestDbFactory.CreateUser("carol"); // engellenmiş
            db.Users.AddRange(alice, bob, carol);

            var older = DateTimeOffset.UtcNow.AddHours(-2);
            var newer = DateTimeOffset.UtcNow.AddHours(-1);

            db.MovieSuggestions.AddRange(
                new MovieSuggestion { SenderUserId = bob.UserId, RecipientUserId = alice.UserId, TmdbId = 603, Message = "Eski", CreatedAt = older },
                new MovieSuggestion { SenderUserId = bob.UserId, RecipientUserId = alice.UserId, TmdbId = 999999, Message = "Yeni (TMDB 404)", CreatedAt = newer },
                new MovieSuggestion { SenderUserId = carol.UserId, RecipientUserId = alice.UserId, TmdbId = 603, Message = "Gizli", CreatedAt = newer },
                new MovieSuggestion { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, TmdbId = 603, Message = "Gonderilen 1", CreatedAt = older },
                new MovieSuggestion { SenderUserId = alice.UserId, RecipientUserId = carol.UserId, TmdbId = 603, Message = "Engelliye gonderilen", CreatedAt = newer });

            db.UserBlocks.Add(new UserBlock { BlockerUserId = alice.UserId, BlockedUserId = carol.UserId });
            await db.SaveChangesAsync();

            var fakeTmdb = new FakeTmdbHttpMessageHandler();
            fakeTmdb.AddMovie(603, "The Matrix");
            fakeTmdb.AddError(999999, HttpStatusCode.NotFound);
            var service = new SuggestionService(db, fakeTmdb.CreateTmdbService());

            var received = await service.GetReceivedSuggestionsAsync(alice.UserId);

            // Carol'ın tavsiyesi gizlendi, Bob'un (arkadaşlıktan çıkarılsa bile) tavsiyeleri korundu ve yeniden eskiye sıralandı
            Assert.Equal(2, received.Count);
            Assert.Equal(999999, received[0].Movie.TmdbId);
            Assert.Equal("Film #999999", received[0].Movie.Title); // TMDB 404 güvenli yedek MovieDto
            Assert.Equal(603, received[1].Movie.TmdbId);
            Assert.Equal("The Matrix", received[1].Movie.Title);

            // Gönderilenlerde de Carol gizlenir, Bob görünür
            var sent = await service.GetSentSuggestionsAsync(alice.UserId);
            Assert.Single(sent);
            Assert.Equal(bob.UserId, sent[0].RecipientUserId);

            // Tekilleştirme kontrolü: 2 ayrı liste çağrısında aynı TmdbId için yalnızca gerekli çağrılar yapıldı
            var fakeTmdbDedup = new FakeTmdbHttpMessageHandler();
            fakeTmdbDedup.AddMovie(603, "The Matrix");
            var dedupService = new SuggestionService(db, fakeTmdbDedup.CreateTmdbService());

            // Aynı TmdbId'ye sahip 2 farklı kullanıcıdan (engel yok) gelen tavsiyeler tek TMDB çağrısı yapmalı
            var dave = TestDbFactory.CreateUser("dave");
            db.Users.Add(dave);
            db.MovieSuggestions.Add(new MovieSuggestion { SenderUserId = dave.UserId, RecipientUserId = alice.UserId, TmdbId = 603, CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            var allReceived = await dedupService.GetReceivedSuggestionsAsync(alice.UserId);
            Assert.Equal(3, allReceived.Count);
            Assert.Single(fakeTmdbDedup.RequestedUrls, u => u.Contains("/movie/603?"));
        }

        [Fact]
        public async Task DeleteSuggestionAsync_AllowsSenderAndRecipient_ForbidsThirdParty()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            var charlie = TestDbFactory.CreateUser("charlie");
            db.Users.AddRange(alice, bob, charlie);

            var s1 = new MovieSuggestion { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, TmdbId = 603 };
            var s2 = new MovieSuggestion { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, TmdbId = 550 };
            db.MovieSuggestions.AddRange(s1, s2);
            await db.SaveChangesAsync();

            var service = new SuggestionService(db, new FakeTmdbHttpMessageHandler().CreateTmdbService());

            // 3. kişi silemez -> 403 Forbidden (Karar 17)
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.DeleteSuggestionAsync(charlie.UserId, s1.Id));

            // Gönderen silebilir
            await service.DeleteSuggestionAsync(alice.UserId, s1.Id);
            Assert.Null(await db.MovieSuggestions.FindAsync(s1.Id));

            // Alıcı silebilir
            await service.DeleteSuggestionAsync(bob.UserId, s2.Id);
            Assert.Null(await db.MovieSuggestions.FindAsync(s2.Id));

            // Olmayan tavsiye -> 404
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteSuggestionAsync(alice.UserId, Guid.NewGuid()));
        }
    }
}

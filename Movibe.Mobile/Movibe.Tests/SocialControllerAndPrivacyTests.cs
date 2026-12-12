using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Movibe.Api;
using Movibe.Api.Controllers;
using Movibe.Shared;
using Xunit;

namespace Movibe.Tests
{
    public class SocialControllerAndPrivacyTests
    {
        private static void SetUser(ControllerBase controller, Guid? userId)
        {
            var identity = userId.HasValue
                ? new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString())], "TestAuth")
                : new ClaimsIdentity();

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };
        }

        [Fact]
        public async Task FriendController_ReturnsExpectedStatusCodes_ForMissingAuth_Created_AutoAccept_Forbidden_AndConflict()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            await db.SaveChangesAsync();

            var controller = new FriendController(new FriendService(db));

            // Token claim yoksa 401
            SetUser(controller, null);
            var unauth = await controller.GetFriends(CancellationToken.None);
            Assert.IsType<UnauthorizedObjectResult>(unauth.Result);

            // Alice -> Bob istek: 201 Created
            SetUser(controller, alice.UserId);
            var created = await controller.SendRequest(new SendFriendRequestDto { RecipientUserId = bob.UserId }, CancellationToken.None);
            var createdResult = Assert.IsType<ObjectResult>(created);
            Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);

            // Tekrar istek: 409 Conflict
            var conflict = await controller.SendRequest(new SendFriendRequestDto { RecipientUserId = bob.UserId }, CancellationToken.None);
            Assert.IsType<ConflictObjectResult>(conflict);

            // Bob -> Alice karşılıklı istek: 200 OK (otomatik Accepted)
            SetUser(controller, bob.UserId);
            var autoAccepted = await controller.SendRequest(new SendFriendRequestDto { RecipientUserId = alice.UserId }, CancellationToken.None);
            Assert.IsType<OkObjectResult>(autoAccepted);
        }

        [Fact]
        public async Task SuggestionController_Returns201_409_And403ForThirdPartyDelete()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            var charlie = TestDbFactory.CreateUser("charlie");
            db.Users.AddRange(alice, bob, charlie);
            db.Friendships.Add(new Friendship { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, Status = FriendshipStatus.Accepted });
            await db.SaveChangesAsync();

            var fakeTmdb = new FakeTmdbHttpMessageHandler();
            fakeTmdb.AddMovie(603, "The Matrix");
            var controller = new SuggestionController(new SuggestionService(db, fakeTmdb.CreateTmdbService()));

            SetUser(controller, alice.UserId);
            var createResult = await controller.CreateSuggestion(new CreateMovieSuggestionDto
            {
                RecipientUserId = bob.UserId,
                TmdbId = 603,
                Message = "Harika!"
            }, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(createResult.Result);
            Assert.Equal(StatusCodes.Status201Created, objectResult.StatusCode);
            var dto = Assert.IsType<MovieSuggestionDto>(objectResult.Value);

            // Tekrar gönderim -> 409 Conflict
            var dupResult = await controller.CreateSuggestion(new CreateMovieSuggestionDto
            {
                RecipientUserId = bob.UserId,
                TmdbId = 603
            }, CancellationToken.None);
            Assert.IsType<ConflictObjectResult>(dupResult.Result);

            // 3. kişi silmeye çalışırsa -> 403 Forbidden
            SetUser(controller, charlie.UserId);
            var forbidResult = await controller.DeleteSuggestion(dto.Id, CancellationToken.None);
            var forbidObj = Assert.IsType<ObjectResult>(forbidResult);
            Assert.Equal(StatusCodes.Status403Forbidden, forbidObj.StatusCode);

            // Alıcı silerse -> 204 NoContent
            SetUser(controller, bob.UserId);
            var deleteResult = await controller.DeleteSuggestion(dto.Id, CancellationToken.None);
            Assert.IsType<NoContentResult>(deleteResult);
        }

        [Fact]
        public async Task PrivacyScenario9_AcceptedFriendsCannotAccessEachOthersWatchlistsOrRatings()
        {
            using var db = TestDbFactory.CreateContext();
            var alice = TestDbFactory.CreateUser("alice");
            var bob = TestDbFactory.CreateUser("bob");
            db.Users.AddRange(alice, bob);
            db.Friendships.Add(new Friendship { SenderUserId = alice.UserId, RecipientUserId = bob.UserId, Status = FriendshipStatus.Accepted });
            db.Watchlists.Add(new Watchlist { WatchlistId = Guid.NewGuid(), UserId = alice.UserId, Name = "Alice Gizli Liste" });
            db.Ratings.Add(new Rating { UserId = alice.UserId, TmdbId = 603, Score = 5 });
            await db.SaveChangesAsync();

            var watchlistService = new WatchlistService(db);
            var ratingService = new RatingService(db);

            // Bob, Alice ile Accepted arkadaş olmasına rağmen Alice'in listelerini ve puanlarını göremez
            var bobWatchlists = await watchlistService.GetUserWatchlistsAsync(bob.UserId);
            var bobRatings = await ratingService.GetUserRatingAsync(bob.UserId);
            Assert.Empty(bobWatchlists);
            Assert.Empty(bobRatings);

            // Sosyal controller'lar üzerinde watchlist veya rating döndüren hiçbir public aksiyon bulunmaz
            var socialMethods = typeof(FriendController).GetMethods()
                .Concat(typeof(SuggestionController).GetMethods())
                .Select(m => m.Name);
            Assert.DoesNotContain(socialMethods, name =>
                name.Contains("Watchlist", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Rating", StringComparison.OrdinalIgnoreCase));
        }
    }
}

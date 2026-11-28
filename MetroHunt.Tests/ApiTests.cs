using System.Net;
using System.Net.Http.Json;
using MetroHunt.Server.Data;
using MetroHunt.Server.DTOs;
using MetroHunt.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MetroHunt.Tests
{
    public class ApiTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public ApiTests(ApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Health_reports_the_database()
        {
            var health = await _factory.CreateClient().GetFromJsonAsync<Dictionary<string, string>>("/api/health");
            Assert.Equal("ok", health!["status"]);
            Assert.Equal("ok", health["database"]);
        }

        [Theory]
        [InlineData("GET", "/api/game/state")]
        [InlineData("POST", "/api/game/advance-turn")]
        [InlineData("POST", "/api/game/work?tier=quick")]
        [InlineData("POST", "/api/game/abandon")]
        [InlineData("GET", "/api/market/properties")]
        [InlineData("POST", "/api/market/loan")]
        [InlineData("POST", "/api/market/buy/1")]
        public async Task Game_endpoints_require_a_signed_in_player(string method, string url)
        {
            var response = await _factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Theory]
        [InlineData("POST", "/api/game/reset")]
        [InlineData("POST", "/api/auth/google")]
        [InlineData("POST", "/api/auth/send-code")]
        [InlineData("GET", "/api/market/leaderboard")]
        public async Task Removed_unsafe_endpoints_stay_removed(string method, string url)
        {
            var response = await _factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task A_new_career_can_buy_and_play_a_turn()
        {
            var client = await _factory.CreatePlayerClientAsync();

            var state = await client.GetFromJsonAsync<PlayerStateDto>("/api/game/state");
            Assert.Equal(100_000, state!.LiquidBalance);

            var listings = await client.GetFromJsonAsync<List<PropertyDto>>("/api/market/properties");
            var cheapest = listings!.First();
            var buy = await client.PostAsJsonAsync($"/api/market/buy/{cheapest.Id}", new { rowVersionBase64 = cheapest.RowVersion });
            Assert.Equal(HttpStatusCode.OK, buy.StatusCode);

            var turn = await (await client.PostAsync("/api/game/advance-turn", null)).Content.ReadFromJsonAsync<AdvanceTurnResult>();
            Assert.Equal(1, turn!.TurnNumber);
            Assert.True(turn.RentCollected > 0);

            state = await client.GetFromJsonAsync<PlayerStateDto>("/api/game/state");
            Assert.Single(state!.OwnedProperties);
            Assert.Equal(1, state.TurnsSurvived);

            var ledger = await client.GetFromJsonAsync<List<AuditLogDto>>("/api/market/audit-logs");
            Assert.Contains(ledger!, entry => entry.ActionType == "Acquisition");
            Assert.Contains(ledger!, entry => entry.ActionType == "RentalIncome");
        }

        [Fact]
        public async Task Investor_names_are_unique()
        {
            await _factory.CreatePlayerClientAsync("Unique Name");
            var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register-investor",
                new { userName = "unique name", password = "other1" });
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task Five_wrong_passwords_lock_the_career()
        {
            await _factory.CreatePlayerClientAsync("Locked Out", "right1");
            var client = _factory.CreateClient();

            for (int attempt = 1; attempt <= 4; attempt++)
            {
                var wrong = await client.PostAsJsonAsync("/api/auth/login-investor", new { userName = "Locked Out", password = "wrong" });
                Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
            }

            var fifth = await client.PostAsJsonAsync("/api/auth/login-investor", new { userName = "Locked Out", password = "wrong" });
            Assert.Equal(HttpStatusCode.TooManyRequests, fifth.StatusCode);

            var right = await client.PostAsJsonAsync("/api/auth/login-investor", new { userName = "Locked Out", password = "right1" });
            Assert.Equal(HttpStatusCode.TooManyRequests, right.StatusCode);
        }

        [Fact]
        public async Task Players_do_not_share_turns_goals_or_resets()
        {
            var alice = await _factory.CreatePlayerClientAsync();
            var bob = await _factory.CreatePlayerClientAsync();

            for (int i = 0; i < 3; i++) await alice.PostAsync("/api/game/advance-turn", null);
            await alice.PostAsync("/api/game/target?target=2000000", null);
            await bob.PostAsync("/api/game/abandon", null);

            var aliceState = await alice.GetFromJsonAsync<PlayerStateDto>("/api/game/state");
            var bobState = await bob.GetFromJsonAsync<PlayerStateDto>("/api/game/state");
            Assert.Equal(3, aliceState!.TurnsSurvived);
            Assert.Equal(2_000_000, aliceState.TargetNetWorth);
            Assert.Equal(0, bobState!.TurnsSurvived);
            Assert.Equal(10_000_000, bobState.TargetNetWorth);
        }

        [Fact]
        public async Task Parallel_turns_never_lose_an_update()
        {
            var client = await _factory.CreatePlayerClientAsync();

            var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => client.PostAsync("/api/game/advance-turn", null)));

            Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));
            int succeeded = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
            var state = await client.GetFromJsonAsync<PlayerStateDto>("/api/game/state");
            Assert.Equal(succeeded, state!.TurnsSurvived);
        }

        [Fact]
        public async Task A_token_for_a_career_that_no_longer_exists_is_rejected()
        {
            var client = await _factory.CreatePlayerClientAsync();
            var state = await client.GetFromJsonAsync<PlayerStateDto>("/api/game/state");

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<MetroHuntDbContext>();
                db.Users.Remove(await db.Users.SingleAsync(u => u.Id == state!.Id));
                await db.SaveChangesAsync();
            }

            var response = await client.GetAsync("/api/game/state");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task The_lobby_hub_requires_a_signed_in_player()
        {
            var response = await _factory.CreateClient().PostAsync("/hubs/game/negotiate?negotiateVersion=1", null);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Loans_over_the_credit_limit_are_refused()
        {
            var client = await _factory.CreatePlayerClientAsync();

            var tooMuch = await client.PostAsJsonAsync("/api/market/loan", new { principal = 5_000_000 });
            Assert.Equal(HttpStatusCode.BadRequest, tooMuch.StatusCode);

            var fine = await client.PostAsJsonAsync("/api/market/loan", new { principal = 250_000 });
            Assert.Equal(HttpStatusCode.OK, fine.StatusCode);
        }
    }
}

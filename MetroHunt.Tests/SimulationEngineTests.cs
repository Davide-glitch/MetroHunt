using MetroHunt.Server.Models;
using MetroHunt.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace MetroHunt.Tests
{
    public class SimulationEngineTests : IDisposable
    {
        private readonly TestDatabase _db = new();

        public void Dispose() => _db.Dispose();

        // ------------------------------------------------------------ buying

        [Fact]
        public async Task Buying_moves_cash_and_ownership_and_writes_the_ledger()
        {
            var playerId = _db.AddPlayer(cash: 100_000);
            var propertyId = _db.AddProperty(price: 40_000);
            for (int i = 0; i < GameRules.MinOpenListings; i++) _db.AddProperty(price: 500_000);

            using var context = _db.CreateContext();
            var result = await _db.CreateEngine(context).BuyPropertyAsync(propertyId, playerId);

            Assert.True(result.Success, result.Message);
            Assert.Equal(60_000, result.NewBalance);
            Assert.Equal(100_000, result.NewNetWorth); // cash turned into property, not lost

            using var check = _db.CreateContext();
            Assert.Equal(playerId, (await check.Properties.FindAsync(propertyId))!.OwnerId);
            var log = await check.AuditLogs.SingleAsync();
            Assert.Equal(AuditActionType.Acquisition, log.ActionType);
            Assert.Equal(-40_000, log.Amount);
        }

        [Fact]
        public async Task Buying_without_enough_cash_fails_and_changes_nothing()
        {
            var playerId = _db.AddPlayer(cash: 10_000);
            var propertyId = _db.AddProperty(price: 40_000);

            using var context = _db.CreateContext();
            var result = await _db.CreateEngine(context).BuyPropertyAsync(propertyId, playerId);

            Assert.False(result.Success);
            using var check = _db.CreateContext();
            Assert.Null((await check.Properties.FindAsync(propertyId))!.OwnerId);
            Assert.Equal(10_000, (await check.Users.SingleAsync()).LiquidBalance);
        }

        [Fact]
        public async Task Buying_with_a_stale_listing_version_is_rejected()
        {
            var playerId = _db.AddPlayer(cash: 100_000);
            var propertyId = _db.AddProperty(price: 40_000);

            byte[] versionSeenByClient;
            using (var context = _db.CreateContext())
            {
                versionSeenByClient = (await context.Properties.FindAsync(propertyId))!.RowVersion;
            }

            using (var context = _db.CreateContext())
            {
                var listing = (await context.Properties.FindAsync(propertyId))!;
                listing.Price = 45_000; // someone else changes the listing
                await context.SaveChangesAsync();
            }

            using (var context = _db.CreateContext())
            {
                var result = await _db.CreateEngine(context).BuyPropertyAsync(propertyId, playerId, versionSeenByClient);
                Assert.False(result.Success);
                Assert.Contains("changed", result.Message);
            }
        }

        [Fact]
        public async Task Buying_tops_the_market_up_when_few_listings_are_left()
        {
            var playerId = _db.AddPlayer(cash: 100_000);
            var propertyId = _db.AddProperty(price: 40_000);

            using var context = _db.CreateContext();
            await _db.CreateEngine(context).BuyPropertyAsync(propertyId, playerId);

            using var check = _db.CreateContext();
            Assert.True(await check.Properties.CountAsync(p => p.OwnerId == null) >= GameRules.MinOpenListings);
        }

        // ------------------------------------------------------------ turns

        [Fact]
        public async Task A_turn_collects_rent_pays_upkeep_and_appreciates_holdings()
        {
            var playerId = _db.AddPlayer(cash: 1_000);
            var propertyId = _db.AddProperty(price: 100_000, condition: 100, district: "Suburbs", ownerId: playerId);

            using var context = _db.CreateContext();
            var result = await _db.CreateEngine(context).AdvanceTurnAsync(playerId);

            Assert.NotNull(result);
            Assert.Equal(1, result.TurnNumber);
            Assert.Equal(650, result.GrossRent);
            Assert.Equal(617.50m, result.RentCollected);      // 5% vacancy allowance
            Assert.Equal(83.33m, result.MaintenancePaid);     // 1% a year, monthly
            Assert.Equal(534.17m, result.NetCashflow);
            Assert.Equal(1_534.17m, result.NewBalance);
            Assert.Null(result.NewEventTitle);

            using var check = _db.CreateContext();
            var property = (await check.Properties.FindAsync(propertyId))!;
            Assert.Equal(100_300, property.Price);            // Suburbs +0.3% at 100% condition
            Assert.Equal(GameRules.MonthlyRentFor(100_300, 100), property.MonthlyRent);
        }

        [Fact]
        public async Task Unpaid_upkeep_wears_buildings_down()
        {
            var playerId = _db.AddPlayer(cash: 0);
            var propertyId = _db.AddProperty(price: 100_000, condition: 80, ownerId: playerId, occupied: false);

            using var context = _db.CreateContext();
            await _db.CreateEngine(context).AdvanceTurnAsync(playerId);

            using var check = _db.CreateContext();
            Assert.Equal(80 - GameRules.UnpaidMaintenanceWear, (await check.Properties.FindAsync(propertyId))!.Condition);
        }

        [Fact]
        public async Task Market_events_move_values_only_in_their_district()
        {
            var playerId = _db.AddPlayer(cash: 100_000);
            var downtownId = _db.AddProperty(price: 100_000, district: "Downtown", ownerId: playerId);
            var suburbsId = _db.AddProperty(price: 100_000, district: "Suburbs", ownerId: playerId);

            using (var context = _db.CreateContext())
            {
                context.MarketEvents.Add(new MarketEvent
                {
                    PlayerUserId = playerId,
                    Title = "Test boom",
                    Description = "+21% Downtown over 2 turns",
                    AffectedDistrict = "Downtown",
                    Multiplier = 1.21m,
                    DurationTurns = 2,
                    RemainingTurns = 2
                });
                await context.SaveChangesAsync();
            }

            using (var context = _db.CreateContext())
            {
                await _db.CreateEngine(context).AdvanceTurnAsync(playerId);
            }

            using var check = _db.CreateContext();
            Assert.Equal(110_440, (await check.Properties.FindAsync(downtownId))!.Price); // 100k x 1.004 x 1.1
            Assert.Equal(100_300, (await check.Properties.FindAsync(suburbsId))!.Price);  // trend only
            var evt = await check.MarketEvents.SingleAsync();
            Assert.Equal(1, evt.RemainingTurns);
            Assert.True(evt.IsActive);
        }

        [Fact]
        public async Task Events_belong_to_the_player_who_rolled_them()
        {
            var playerId = _db.AddPlayer(name: "roller");
            var otherId = _db.AddPlayer(name: "other");

            using (var context = _db.CreateContext())
            {
                var result = await _db.CreateEngine(context, nextDouble: 0.01).AdvanceTurnAsync(playerId);
                Assert.NotNull(result!.NewEventTitle);
            }

            using var check = _db.CreateContext();
            var engine = _db.CreateEngine(check);
            Assert.Single((await engine.GetPlayerStateAsync(playerId))!.ActiveEvents);
            Assert.Empty((await engine.GetPlayerStateAsync(otherId))!.ActiveEvents);
        }

        [Fact]
        public async Task A_missed_loan_payment_adds_interest_to_the_balance()
        {
            var playerId = _db.AddPlayer(cash: 0);
            using (var context = _db.CreateContext())
            {
                context.Loans.Add(new Loan
                {
                    PlayerUserId = playerId,
                    Principal = 120_000,
                    RemainingBalance = 120_000,
                    InterestRate = GameRules.LoanAnnualRate,
                    MonthlyPayment = GameRules.MonthlyLoanPayment(120_000)
                });
                await context.SaveChangesAsync();
            }

            using (var context = _db.CreateContext())
            {
                var result = await _db.CreateEngine(context).AdvanceTurnAsync(playerId);
                Assert.Equal(1, result!.MissedLoanPayments);
                Assert.Equal(0, result.LoanPaymentsPaid);
            }

            using var check = _db.CreateContext();
            Assert.Equal(120_650, (await check.Loans.SingleAsync()).RemainingBalance); // + one month at 6.5%
        }

        [Fact]
        public async Task A_loan_is_repaid_and_removed_after_its_term()
        {
            var playerId = _db.AddPlayer(cash: 200_000);
            using (var context = _db.CreateContext())
            {
                var taken = await _db.CreateEngine(context).TakeLoanAsync(playerId, 100_000);
                Assert.True(taken.Success, taken.Message);
            }

            for (int turn = 0; turn < GameRules.LoanTermMonths; turn++)
            {
                using var context = _db.CreateContext();
                await _db.CreateEngine(context).AdvanceTurnAsync(playerId);
            }

            using var check = _db.CreateContext();
            Assert.Empty(check.Loans);
            var cash = (await check.Users.SingleAsync()).LiquidBalance;
            Assert.InRange(cash, 193_000m, 194_000m); // 300k minus ~6.9k of interest
        }

        // ------------------------------------------------------------ loans

        [Fact]
        public async Task Loans_are_limited_to_three_times_net_worth()
        {
            var playerId = _db.AddPlayer(cash: 100_000);
            using var context = _db.CreateContext();
            var engine = _db.CreateEngine(context);

            Assert.False((await engine.TakeLoanAsync(playerId, 300_001)).Success);
            Assert.True((await engine.TakeLoanAsync(playerId, 300_000)).Success);
            Assert.False((await engine.TakeLoanAsync(playerId, 1_000)).Success);
        }

        [Fact]
        public async Task At_most_three_loans_at_once()
        {
            var playerId = _db.AddPlayer(cash: 1_000_000);
            using var context = _db.CreateContext();
            var engine = _db.CreateEngine(context);

            for (int i = 0; i < GameRules.MaxConcurrentLoans; i++)
            {
                Assert.True((await engine.TakeLoanAsync(playerId, 10_000)).Success);
            }

            var fourth = await engine.TakeLoanAsync(playerId, 10_000);
            Assert.False(fourth.Success);
            Assert.Contains("3 loans", fourth.Message);
        }

        // ------------------------------------------------------------ renovation, deals, goals

        [Theory]
        [InlineData(70, 112_000)] // 30 points x 0.4% = +12%
        [InlineData(99, 100_400)] // 1 point: almost nothing, no free money
        public async Task Renovation_value_gain_scales_with_the_condition_restored(int condition, decimal expectedPrice)
        {
            var playerId = _db.AddPlayer(cash: 100_000);
            var propertyId = _db.AddProperty(price: 100_000, condition: condition, ownerId: playerId);

            using var context = _db.CreateContext();
            var result = await _db.CreateEngine(context).RenovatePropertyAsync(propertyId, playerId);

            Assert.True(result.Success, result.Message);
            Assert.Equal(100, result.NewCondition);
            Assert.Equal(expectedPrice, result.NewPrice);
            Assert.Equal(95_000, result.NewBalance); // 5% of the old value
        }

        [Fact]
        public async Task Cannot_renovate_someone_elses_property()
        {
            var ownerId = _db.AddPlayer(name: "owner");
            var otherId = _db.AddPlayer(name: "other");
            var propertyId = _db.AddProperty(price: 100_000, condition: 70, ownerId: ownerId);

            using var context = _db.CreateContext();
            Assert.False((await _db.CreateEngine(context).RenovatePropertyAsync(propertyId, otherId)).Success);
        }

        [Fact]
        public async Task Work_deals_are_paced_by_their_length()
        {
            var playerId = _db.AddPlayer();
            using var context = _db.CreateContext();
            var engine = _db.CreateEngine(context);

            Assert.True((await engine.WorkDealAsync(playerId, "institutional")).Success);
            Assert.False((await engine.WorkDealAsync(playerId, "institutional")).Success);

            _db.Clock.Advance(TimeSpan.FromSeconds(12));
            var later = await engine.WorkDealAsync(playerId, "institutional");
            Assert.True(later.Success, later.Message);
            Assert.Equal(55_000, later.EarnedAmount); // FixedRandom pays the minimum
        }

        [Fact]
        public async Task Unknown_work_tiers_are_rejected()
        {
            var playerId = _db.AddPlayer();
            using var context = _db.CreateContext();
            Assert.False((await _db.CreateEngine(context).WorkDealAsync(playerId, "mega")).Success);
        }

        [Fact]
        public async Task Reaching_the_target_is_recorded_without_ending_the_game()
        {
            var playerId = _db.AddPlayer(cash: 2_500_000);
            using var context = _db.CreateContext();
            var engine = _db.CreateEngine(context);

            var state = await engine.SetTargetAsync(playerId, 2_000_000);
            Assert.Equal(0, state!.GoalReachedAtTurn);

            var turn = await engine.AdvanceTurnAsync(playerId);
            Assert.Equal(1, turn!.TurnNumber); // still playable

            state = await engine.SetTargetAsync(playerId, 10_000_000);
            Assert.Null(state!.GoalReachedAtTurn); // a new, higher goal starts over
        }

        [Fact]
        public async Task Abandoning_restarts_the_career_and_frees_its_properties()
        {
            var playerId = _db.AddPlayer(cash: 500_000);
            var propertyId = _db.AddProperty(price: 100_000, ownerId: playerId);
            using (var context = _db.CreateContext())
            {
                var engine = _db.CreateEngine(context, nextDouble: 0.01); // also rolls an event
                await engine.TakeLoanAsync(playerId, 50_000);
                await engine.AdvanceTurnAsync(playerId);
                Assert.True(await engine.AbandonCareerAsync(playerId));
            }

            using var check = _db.CreateContext();
            var player = await check.Users.SingleAsync();
            Assert.Equal(GameRules.StartingCash, player.LiquidBalance);
            Assert.Equal(0, player.TurnsSurvived);
            Assert.Null((await check.Properties.FindAsync(propertyId))!.OwnerId);
            Assert.Empty(check.Loans);
            Assert.Empty(check.MarketEvents);
            Assert.Empty(check.AuditLogs);
        }

        // ------------------------------------------------------------ concurrency

        [Fact]
        public async Task Two_writers_on_the_same_player_cannot_both_win()
        {
            var playerId = _db.AddPlayer(cash: 100_000);

            using var first = _db.CreateContext();
            using var second = _db.CreateContext();
            var a = await first.Users.SingleAsync(u => u.Id == playerId);
            var b = await second.Users.SingleAsync(u => u.Id == playerId);

            a.LiquidBalance += 10_000;
            b.LiquidBalance += 20_000;
            await first.SaveChangesAsync();

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
        }

        [Fact]
        public async Task Player_state_reports_credit_and_debt()
        {
            var playerId = _db.AddPlayer(cash: 100_000);
            using var context = _db.CreateContext();
            var engine = _db.CreateEngine(context);
            await engine.TakeLoanAsync(playerId, 100_000);

            var state = await engine.GetPlayerStateAsync(playerId);

            Assert.NotNull(state);
            Assert.Equal(200_000, state.LiquidBalance);
            Assert.Equal(100_000, state.TotalDebt);
            Assert.Equal(100_000, state.NetWorth);
            Assert.Equal(300_000, state.CreditLimit);
            Assert.Equal(200_000, state.AvailableCredit);
            Assert.Equal(2, state.LoanSlotsLeft);
            Assert.Equal(GameRules.MonthlyLoanPayment(100_000), state.MonthlyDebtService);
        }
    }
}

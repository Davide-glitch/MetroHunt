using MetroHunt.Server.Data;
using MetroHunt.Server.Models;
using MetroHunt.Server.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace MetroHunt.Tests.Support
{
    /// <summary>
    /// A private in-memory SQLite database per test. Contexts created from it share one open
    /// connection, so the data survives between them, like separate HTTP requests would see it.
    /// </summary>
    public sealed class TestDatabase : IDisposable
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");

        public TestDatabase()
        {
            _connection.Open();
            using var context = CreateContext();
            context.Database.EnsureCreated();
        }

        public ManualClock Clock { get; } = new();

        public WorkDealThrottle Throttle => _throttle ??= new WorkDealThrottle(Clock);
        private WorkDealThrottle? _throttle;

        public MetroHuntDbContext CreateContext() =>
            new(new DbContextOptionsBuilder<MetroHuntDbContext>().UseSqlite(_connection).Options);

        public SimulationEngine CreateEngine(MetroHuntDbContext context, double nextDouble = 0.99) =>
            new(context, NullLogger<SimulationEngine>.Instance, Throttle, new FixedRandom(nextDouble));

        public string AddPlayer(decimal cash = GameRules.StartingCash, string name = "tester")
        {
            using var context = CreateContext();
            var player = new PlayerUser
            {
                UserName = name,
                NormalizedUserName = name.ToUpperInvariant(),
                LiquidBalance = cash
            };
            context.Users.Add(player);
            context.SaveChanges();
            return player.Id;
        }

        public int AddProperty(
            decimal price,
            int condition = 100,
            string district = "Suburbs",
            string type = "Apartment",
            string? ownerId = null,
            bool occupied = true)
        {
            using var context = CreateContext();
            var property = new Property
            {
                Title = $"{price:0} Test Street",
                District = district,
                Type = type,
                Price = price,
                MonthlyRent = GameRules.MonthlyRentFor(price, condition),
                Condition = condition,
                OwnerId = ownerId,
                IsOccupied = ownerId != null && occupied
            };
            context.Properties.Add(property);
            context.SaveChanges();
            return property.Id;
        }

        public void Dispose() => _connection.Dispose();
    }

    /// <summary>Deterministic randomness: NextDouble returns a fixed value, Next returns the minimum.</summary>
    public sealed class FixedRandom : Random
    {
        private readonly double _nextDouble;

        public FixedRandom(double nextDouble) => _nextDouble = nextDouble;

        public override double NextDouble() => _nextDouble;
        public override int Next(int maxValue) => 0;
        public override int Next(int minValue, int maxValue) => minValue;
    }

    /// <summary>A clock the test moves by hand.</summary>
    public sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;

        public void Advance(TimeSpan by) => Now += by;
    }
}

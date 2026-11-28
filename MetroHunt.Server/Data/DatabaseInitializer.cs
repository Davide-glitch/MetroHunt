using MetroHunt.Server.Models;
using MetroHunt.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace MetroHunt.Server.Data
{
    /// <summary>
    /// Creates the database on first run and brings databases created by older
    /// versions of Metro Hunt up to the current schema. The project has no EF
    /// migrations, so every upgrade step here must be idempotent.
    /// </summary>
    public static class DatabaseInitializer
    {
        private static readonly string[] LegacyUpgrades =
        {
            // AuditLogs was added after the first release.
            """
            IF OBJECT_ID(N'AuditLogs', N'U') IS NULL
            CREATE TABLE AuditLogs (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                PlayerUserId NVARCHAR(450) NOT NULL,
                PropertyId INT NULL,
                ActionType INT NOT NULL,
                Description NVARCHAR(250) NOT NULL,
                Amount DECIMAL(18,2) NOT NULL,
                PostBalance DECIMAL(18,2) NOT NULL,
                TurnNumber INT NOT NULL,
                Timestamp DATETIME2 NOT NULL
            );
            """,
            // Goals used to live in a single GameSessions row shared by every player.
            """
            IF COL_LENGTH(N'AspNetUsers', N'TargetNetWorth') IS NULL
                ALTER TABLE AspNetUsers ADD TargetNetWorth DECIMAL(18,2) NOT NULL
                    CONSTRAINT DF_AspNetUsers_TargetNetWorth DEFAULT (10000000);
            """,
            """
            IF COL_LENGTH(N'AspNetUsers', N'GoalReachedAtTurn') IS NULL
                ALTER TABLE AspNetUsers ADD GoalReachedAtTurn INT NULL;
            """,
            // Market events used to be global; old rows keep a NULL owner and are ignored.
            """
            IF COL_LENGTH(N'MarketEvents', N'PlayerUserId') IS NULL
                ALTER TABLE MarketEvents ADD PlayerUserId NVARCHAR(450) NULL;
            """
        };

        /// <summary>How long to keep retrying while the database server is still starting (e.g. a fresh Docker container).</summary>
        public static TimeSpan StartupTimeout { get; set; } = TimeSpan.FromSeconds(90);

        public static async Task InitializeAsync(IServiceProvider services, ILogger logger)
        {
            var context = services.GetRequiredService<MetroHuntDbContext>();

            if (await EnsureCreatedWithRetryAsync(context, logger))
            {
                logger.LogInformation("Created the Metro Hunt database.");
            }
            else if (context.Database.IsSqlServer())
            {
                foreach (var sql in LegacyUpgrades)
                {
                    await context.Database.ExecuteSqlRawAsync(sql);
                }
            }

            await SeedListingsAsync(services, context, logger);
        }

        private static async Task<bool> EnsureCreatedWithRetryAsync(MetroHuntDbContext context, ILogger logger)
        {
            var deadline = DateTime.UtcNow + StartupTimeout;
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    return await context.Database.EnsureCreatedAsync();
                }
                catch (Exception ex) when (DateTime.UtcNow < deadline && IsConnectionFailure(ex))
                {
                    logger.LogWarning("Database not reachable yet (attempt {Attempt}): {Reason}. Retrying in 3 seconds...",
                        attempt, ex.GetBaseException().Message.TrimEnd('.'));
                    await Task.Delay(TimeSpan.FromSeconds(3));
                }
            }
        }

        private static bool IsConnectionFailure(Exception ex) =>
            ex is Microsoft.Data.SqlClient.SqlException || ex.GetBaseException() is System.Net.Sockets.SocketException;

        private static async Task SeedListingsAsync(IServiceProvider services, MetroHuntDbContext context, ILogger logger)
        {
            int openListings = await context.Properties.CountAsync(p => p.OwnerId == null);
            if (openListings < GameRules.MinOpenListings)
            {
                var engine = services.GetRequiredService<ISimulationEngine>();
                await engine.GenerateProceduralPropertiesAsync(8);
                logger.LogInformation("Seeded 8 new market listings.");
            }
        }
    }
}

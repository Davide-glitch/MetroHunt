using MetroHunt.Server.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MetroHunt.Server.Data
{
    public class MetroHuntDbContext : IdentityDbContext<PlayerUser>
    {
        public MetroHuntDbContext(DbContextOptions<MetroHuntDbContext> options)
            : base(options)
        {
        }

        public DbSet<Property> Properties => Set<Property>();
        public DbSet<Loan> Loans => Set<Loan>();
        public DbSet<MarketEvent> MarketEvents => Set<MarketEvent>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            RotatePlayerConcurrencyStamps();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            RotatePlayerConcurrencyStamps();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Identity already uses ConcurrencyStamp as an optimistic concurrency token, but only
        /// UserManager changes it. Rotating it on every player update means two requests that
        /// read the same balance (e.g. a double-clicked "Advance Turn") cannot both write it:
        /// the second one fails with DbUpdateConcurrencyException instead of silently
        /// overwriting the first.
        /// </summary>
        private void RotatePlayerConcurrencyStamps()
        {
            ChangeTracker.DetectChanges();
            foreach (var entry in ChangeTracker.Entries<PlayerUser>())
            {
                if (entry.State == EntityState.Modified)
                {
                    entry.Entity.ConcurrencyStamp = Guid.NewGuid().ToString();
                }
            }

            // SQL Server generates ROWVERSION values itself; other providers (SQLite) need the app to.
            if (!Database.IsSqlServer())
            {
                foreach (var entry in ChangeTracker.Entries<Property>())
                {
                    if (entry.State is EntityState.Added or EntityState.Modified)
                    {
                        entry.Entity.RowVersion = Guid.NewGuid().ToByteArray();
                    }
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Precision specifications for SQL Server (avoids truncation warnings)
            builder.Entity<PlayerUser>(entity =>
            {
                entity.Property(u => u.LiquidBalance)
                    .HasPrecision(18, 2);

                entity.Property(u => u.TargetNetWorth)
                    .HasPrecision(18, 2);
            });

            builder.Entity<Property>(entity =>
            {
                entity.Property(p => p.Price)
                    .HasPrecision(18, 2);

                entity.Property(p => p.MonthlyRent)
                    .HasPrecision(18, 2);

                // Optimistic concurrency token. On SQL Server it is a ROWVERSION column;
                // SQLite has no such type, so there the value is set in SaveChanges.
                var rowVersion = entity.Property(p => p.RowVersion).IsRowVersion();
                if (!Database.IsSqlServer())
                {
                    rowVersion.ValueGeneratedNever();
                }

                entity.HasOne(p => p.Owner)
                    .WithMany(u => u.OwnedProperties)
                    .HasForeignKey(p => p.OwnerId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<Loan>(entity =>
            {
                entity.Property(l => l.Principal)
                    .HasPrecision(18, 2);

                entity.Property(l => l.RemainingBalance)
                    .HasPrecision(18, 2);

                entity.Property(l => l.MonthlyPayment)
                    .HasPrecision(18, 2);

                entity.Property(l => l.InterestRate)
                    .HasPrecision(5, 4);

                entity.HasOne(l => l.PlayerUser)
                    .WithMany(u => u.ActiveLoans)
                    .HasForeignKey(l => l.PlayerUserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<MarketEvent>(entity =>
            {
                entity.Property(e => e.Multiplier)
                    .HasPrecision(5, 4);

                entity.HasOne(e => e.PlayerUser)
                    .WithMany()
                    .HasForeignKey(e => e.PlayerUserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<AuditLog>(entity =>
            {
                entity.Property(a => a.Amount)
                    .HasPrecision(18, 2);

                entity.Property(a => a.PostBalance)
                    .HasPrecision(18, 2);

                entity.HasOne(a => a.PlayerUser)
                    .WithMany()
                    .HasForeignKey(a => a.PlayerUserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(a => a.Property)
                    .WithMany()
                    .HasForeignKey(a => a.PropertyId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}

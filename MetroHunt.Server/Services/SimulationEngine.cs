using MetroHunt.Server.Data;
using MetroHunt.Server.DTOs;
using MetroHunt.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace MetroHunt.Server.Services
{
    public class SimulationEngine : ISimulationEngine
    {
        private static readonly string[] Districts = { "Downtown", "Financial", "Industrial", "Suburbs" };
        private static readonly string[] PropertyTypes = { "Apartment", "House", "Commercial", "HighRise" };
        private static readonly string[] StreetNames =
        {
            "Wall Street", "Lexington Ave", "Broad Canal", "Beacon Boulevard",
            "Venture Way", "Skyline Parkway", "Harbor View", "Crown Plaza"
        };

        private static readonly Dictionary<string, WorkTier> WorkTiers = new(StringComparer.OrdinalIgnoreCase)
        {
            ["quick"] = new(5_000, 12_000, TimeSpan.FromSeconds(3), new[]
            {
                "Wholesale Contract Assignment Fee",
                "Off-Market Architectural Consulting",
                "Luxury Staging Commission"
            }),
            ["syndicate"] = new(18_000, 38_000, TimeSpan.FromSeconds(6), new[]
            {
                "Commercial Retail Syndicate Brokerage Fee",
                "High-Yield Mezzanine Financing Fee",
                "Municipal Zoning Re-Classification Contract"
            }),
            ["institutional"] = new(55_000, 125_000, TimeSpan.FromSeconds(12), new[]
            {
                "Institutional REIT Portfolio M&A Advisory",
                "Downtown Skyline Land Assembly Commission",
                "Multi-Family Capital Restructuring Advisory"
            })
        };

        private readonly MetroHuntDbContext _context;
        private readonly ILogger<SimulationEngine> _logger;
        private readonly WorkDealThrottle _workThrottle;
        private readonly Random _random;

        public SimulationEngine(MetroHuntDbContext context, ILogger<SimulationEngine> logger, WorkDealThrottle workThrottle)
            : this(context, logger, workThrottle, Random.Shared)
        {
        }

        /// <summary>Lets tests pass a seeded <see cref="Random"/>.</summary>
        public SimulationEngine(MetroHuntDbContext context, ILogger<SimulationEngine> logger, WorkDealThrottle workThrottle, Random random)
        {
            _context = context;
            _logger = logger;
            _workThrottle = workThrottle;
            _random = random;
        }

        // ---------------------------------------------------------------- queries

        public async Task<PlayerStateDto?> GetPlayerStateAsync(string playerId)
        {
            var player = await LoadPlayerAsync(playerId);
            if (player == null) return null;

            var events = await _context.MarketEvents
                .Where(e => e.PlayerUserId == playerId && e.IsActive)
                .OrderByDescending(e => e.Id)
                .ToListAsync();

            decimal netWorth = NetWorth(player);
            decimal totalDebt = TotalDebt(player);
            decimal creditLimit = GameRules.CreditLimit(netWorth);

            return new PlayerStateDto
            {
                Id = player.Id,
                UserName = player.UserName ?? "Investor",
                LiquidBalance = player.LiquidBalance,
                TurnsSurvived = player.TurnsSurvived,
                PortfolioValue = PortfolioValue(player),
                TotalDebt = totalDebt,
                NetWorth = netWorth,
                TargetNetWorth = player.TargetNetWorth,
                GoalReachedAtTurn = player.GoalReachedAtTurn,
                CreditLimit = creditLimit,
                AvailableCredit = Math.Max(0m, creditLimit - totalDebt),
                LoanSlotsLeft = Math.Max(0, GameRules.MaxConcurrentLoans - player.ActiveLoans.Count),
                LoanAnnualRate = GameRules.LoanAnnualRate,
                MonthlyDebtService = player.ActiveLoans.Sum(l => l.MonthlyPayment),
                OwnedProperties = player.OwnedProperties.OrderBy(p => p.Id).Select(ToDto).ToList(),
                ActiveLoans = player.ActiveLoans.OrderBy(l => l.Id).Select(l => new LoanDto
                {
                    Id = l.Id,
                    Principal = l.Principal,
                    InterestRate = l.InterestRate,
                    RemainingBalance = l.RemainingBalance,
                    MonthlyPayment = l.MonthlyPayment
                }).ToList(),
                ActiveEvents = events.Select(e => new MarketEventDto
                {
                    Title = e.Title,
                    Description = e.Description,
                    AffectedDistrict = e.AffectedDistrict,
                    Multiplier = e.Multiplier,
                    RemainingTurns = e.RemainingTurns
                }).ToList()
            };
        }

        public async Task<List<PropertyDto>> GetOpenListingsAsync()
        {
            var listings = await _context.Properties
                .Where(p => p.OwnerId == null)
                .ToListAsync();
            // Sorted in memory: SQLite cannot ORDER BY decimal columns.
            return listings.OrderBy(p => p.Price).ThenBy(p => p.Id).Select(ToDto).ToList();
        }

        public async Task<List<AuditLogDto>> GetAuditLogsAsync(string playerId)
        {
            return await _context.AuditLogs
                .Where(a => a.PlayerUserId == playerId)
                .OrderByDescending(a => a.Id)
                .Take(50)
                .Select(a => new AuditLogDto
                {
                    Id = a.Id,
                    ActionType = a.ActionType.ToString(),
                    Description = a.Description,
                    Amount = a.Amount,
                    PostBalance = a.PostBalance,
                    TurnNumber = a.TurnNumber,
                    Timestamp = a.Timestamp,
                    PropertyTitle = a.Property != null ? a.Property.Title : null
                })
                .ToListAsync();
        }

        // ---------------------------------------------------------------- market

        public async Task<List<Property>> GenerateProceduralPropertiesAsync(int count)
        {
            count = Math.Clamp(count, 1, GameRules.MaxListingsPerBatch);
            var generated = new List<Property>(count);

            for (int i = 0; i < count; i++)
            {
                // The first two of every batch are cheap apartments so a new career can always buy something.
                string type = i < 2 ? "Apartment" : PropertyTypes[_random.Next(PropertyTypes.Length)];
                string district = Districts[_random.Next(Districts.Length)];

                decimal basePrice = type switch
                {
                    "Apartment" => 35_000m,
                    "House" => 120_000m,
                    "Commercial" => 350_000m,
                    "HighRise" => 950_000m,
                    _ => 75_000m
                };

                decimal districtMultiplier = district switch
                {
                    "Financial" => 1.4m,
                    "Downtown" => 1.25m,
                    "Suburbs" => 0.95m,
                    "Industrial" => 0.75m,
                    _ => 1.0m
                };

                decimal variance = (decimal)(0.85 + _random.NextDouble() * 0.30);
                decimal price = Math.Round(basePrice * districtMultiplier * variance, 0);
                int condition = _random.Next(70, 98);

                generated.Add(new Property
                {
                    Title = $"{_random.Next(100, 9999)} {StreetNames[_random.Next(StreetNames.Length)]}",
                    District = district,
                    Type = type,
                    Price = price,
                    MonthlyRent = GameRules.MonthlyRentFor(price, condition),
                    Condition = condition
                });
            }

            _context.Properties.AddRange(generated);
            await _context.SaveChangesAsync();
            return generated;
        }

        public async Task<PropertyBuyResult> BuyPropertyAsync(int propertyId, string playerId, byte[]? clientRowVersion = null)
        {
            var property = await _context.Properties.FirstOrDefaultAsync(p => p.Id == propertyId);
            if (property == null)
            {
                return new PropertyBuyResult { Message = "Property not found." };
            }

            if (property.OwnerId != null)
            {
                return new PropertyBuyResult { Message = "This property is no longer available." };
            }

            var player = await LoadPlayerAsync(playerId);
            if (player == null)
            {
                return new PropertyBuyResult { Message = "Player not found." };
            }

            if (player.LiquidBalance < property.Price)
            {
                return new PropertyBuyResult
                {
                    Message = $"Not enough cash. Required: ${property.Price:N0}, available: ${player.LiquidBalance:N0}."
                };
            }

            if (clientRowVersion is { Length: > 0 })
            {
                // Make the UPDATE fail if the listing changed since the client loaded it.
                _context.Entry(property).Property(p => p.RowVersion).OriginalValue = clientRowVersion;
            }

            player.LiquidBalance -= property.Price;
            property.OwnerId = player.Id;
            property.IsOccupied = true;
            player.OwnedProperties.Add(property);

            AddLog(player, AuditActionType.Acquisition, -property.Price,
                $"Acquired {property.Title} ({property.District}) for ${property.Price:N0}", property.Id);
            CheckGoal(player);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogInformation(ex, "Purchase of property {PropertyId} lost a race", propertyId);
                return new PropertyBuyResult
                {
                    Message = "This listing or your balance changed while you were buying. Refresh and try again."
                };
            }

            await TopUpListingsAsync();

            return new PropertyBuyResult
            {
                Success = true,
                Message = $"Acquired {property.Title} for ${property.Price:N0}.",
                PropertyId = property.Id,
                NewBalance = player.LiquidBalance,
                NewNetWorth = NetWorth(player)
            };
        }

        // ---------------------------------------------------------------- turns

        public async Task<AdvanceTurnResult?> AdvanceTurnAsync(string playerId)
        {
            var player = await LoadPlayerAsync(playerId);
            if (player == null) return null;

            int turn = ++player.TurnsSurvived;
            var properties = player.OwnedProperties.ToList();

            // 1. Rent, less a vacancy/collection allowance.
            decimal grossRent = properties.Where(p => p.IsOccupied).Sum(p => p.MonthlyRent);
            decimal rentCollected = Math.Round(grossRent * (1 - GameRules.VacancyAllowance), 2);

            // 2. Upkeep. What cannot be paid wears the buildings down.
            decimal maintenanceDue = properties.Sum(p => Math.Round(p.Price * GameRules.AnnualMaintenanceRate / 12m, 2));
            decimal maintenancePaid = Math.Min(maintenanceDue, Math.Max(0m, player.LiquidBalance + rentCollected));
            bool maintenanceShort = maintenancePaid < maintenanceDue;
            if (maintenanceShort)
            {
                foreach (var property in properties)
                {
                    property.Condition = Math.Max(GameRules.MinCondition, property.Condition - GameRules.UnpaidMaintenanceWear);
                }
            }

            // 3. Loan payments. A missed payment costs nothing now, but its interest is added to the balance.
            decimal cashForDebt = Math.Max(0m, player.LiquidBalance + rentCollected - maintenancePaid);
            decimal loanPaymentsPaid = 0m;
            int missedPayments = 0;
            foreach (var loan in player.ActiveLoans.OrderBy(l => l.Id).ToList()) // oldest loan first
            {
                decimal interestDue = Math.Round(loan.RemainingBalance * GameRules.LoanAnnualRate / 12m, 2);
                decimal amountDue = Math.Min(loan.MonthlyPayment, loan.RemainingBalance + interestDue);

                if (cashForDebt >= amountDue)
                {
                    loan.RemainingBalance = Math.Max(0m, loan.RemainingBalance - (amountDue - interestDue));
                    loanPaymentsPaid += amountDue;
                    cashForDebt -= amountDue;
                    if (loan.RemainingBalance == 0m)
                    {
                        player.ActiveLoans.Remove(loan);
                        _context.Loans.Remove(loan);
                    }
                }
                else
                {
                    loan.RemainingBalance = Math.Round(loan.RemainingBalance + interestDue, 2);
                    missedPayments++;
                }
            }

            decimal netCashflow = rentCollected - maintenancePaid - loanPaymentsPaid;
            player.LiquidBalance += netCashflow;

            if (rentCollected > 0)
                AddLog(player, AuditActionType.RentalIncome, rentCollected, $"Collected rent from {properties.Count} properties");
            if (maintenancePaid > 0)
                AddLog(player, AuditActionType.MaintenanceFee, -maintenancePaid,
                    maintenanceShort ? "Paid part of the upkeep; unpaid upkeep wore the buildings down" : $"Paid upkeep on {properties.Count} properties");
            if (loanPaymentsPaid > 0)
                AddLog(player, AuditActionType.DebtService, -loanPaymentsPaid, "Paid loan instalments");
            if (missedPayments > 0)
                AddLog(player, AuditActionType.DebtService, 0m, $"Missed {missedPayments} loan payment(s); interest added to the balance");

            // 4. Values move with the district trend, the building's condition and any active events.
            var activeEvents = await _context.MarketEvents
                .Where(e => e.PlayerUserId == player.Id && e.IsActive)
                .ToListAsync();

            foreach (var property in properties)
            {
                decimal trend = 1m + GameRules.MonthlyAppreciation(property.District) * property.Condition / 100m;
                decimal eventFactor = activeEvents
                    .Where(e => e.AffectedDistrict == null || e.AffectedDistrict == property.District)
                    .Aggregate(1m, (factor, e) => factor * PerTurnFactor(e));

                property.Price = Math.Round(property.Price * trend * eventFactor, 0);
                property.MonthlyRent = GameRules.MonthlyRentFor(property.Price, property.Condition);
            }

            foreach (var evt in activeEvents)
            {
                evt.RemainingTurns--;
                evt.IsActive = evt.RemainingTurns > 0;
            }

            // 5. Maybe start a new event; it takes effect from the next turn.
            MarketEvent? newEvent = null;
            if (_random.NextDouble() < GameRules.MarketEventChancePerTurn)
            {
                newEvent = CreateRandomMarketEvent(player.Id);
                _context.MarketEvents.Add(newEvent);
                AddLog(player, AuditActionType.MacroEventImpact, 0m, $"{newEvent.Title}: {newEvent.Description}");
            }

            CheckGoal(player);
            await _context.SaveChangesAsync();

            return new AdvanceTurnResult
            {
                TurnNumber = turn,
                GrossRent = grossRent,
                RentCollected = rentCollected,
                VacancyLoss = grossRent - rentCollected,
                MaintenancePaid = maintenancePaid,
                LoanPaymentsPaid = loanPaymentsPaid,
                MissedLoanPayments = missedPayments,
                NetCashflow = netCashflow,
                NewBalance = player.LiquidBalance,
                NewNetWorth = NetWorth(player),
                NewEventTitle = newEvent?.Title,
                NewEventDescription = newEvent?.Description
            };
        }

        // ---------------------------------------------------------------- actions

        public async Task<RenovationResult> RenovatePropertyAsync(int propertyId, string playerId)
        {
            var player = await LoadPlayerAsync(playerId);
            if (player == null) return new RenovationResult { Message = "Player not found." };

            var property = player.OwnedProperties.FirstOrDefault(p => p.Id == propertyId);
            if (property == null) return new RenovationResult { Message = "You do not own this property." };
            if (property.Condition >= 100) return new RenovationResult { Message = "This property is already in perfect condition." };

            decimal cost = Math.Round(property.Price * GameRules.RenovationCostRate, 0);
            if (player.LiquidBalance < cost)
            {
                return new RenovationResult
                {
                    Message = $"Not enough cash to renovate. Required: ${cost:N0}, available: ${player.LiquidBalance:N0}."
                };
            }

            int pointsRestored = 100 - property.Condition;
            decimal uplift = pointsRestored * GameRules.RenovationUpliftPerPoint;

            player.LiquidBalance -= cost;
            property.Condition = 100;
            property.Price = Math.Round(property.Price * (1 + uplift), 0);
            property.MonthlyRent = GameRules.MonthlyRentFor(property.Price, property.Condition);

            AddLog(player, AuditActionType.Renovation, -cost,
                $"Renovated {property.Title}: +{pointsRestored} condition, value +{uplift * 100:0.#}%", property.Id);
            CheckGoal(player);
            await _context.SaveChangesAsync();

            return new RenovationResult
            {
                Success = true,
                Message = $"Renovated {property.Title} for ${cost:N0}. Condition is 100% and its value rose {uplift * 100:0.#}%.",
                PropertyId = property.Id,
                NewCondition = property.Condition,
                NewMonthlyRent = property.MonthlyRent,
                NewPrice = property.Price,
                NewBalance = player.LiquidBalance
            };
        }

        public async Task<WorkDealResult> WorkDealAsync(string playerId, string tier)
        {
            if (!WorkTiers.TryGetValue(tier ?? string.Empty, out var work))
            {
                return new WorkDealResult { Message = "Unknown deal type. Choose quick, syndicate or institutional." };
            }

            var player = await LoadPlayerAsync(playerId);
            if (player == null) return new WorkDealResult { Message = "Player not found." };

            var wait = _workThrottle.TryClaim(playerId, work.Length);
            if (wait > TimeSpan.Zero)
            {
                return new WorkDealResult { Message = $"You are still closing your last deal. Try again in {Math.Ceiling(wait.TotalSeconds):0}s." };
            }

            string title = work.Titles[_random.Next(work.Titles.Length)];
            decimal experienceBonus = Math.Min(35_000m, player.TurnsSurvived * 800m);
            decimal earned = _random.Next(work.MinReward, work.MaxReward) + experienceBonus;

            player.LiquidBalance += earned;
            AddLog(player, AuditActionType.WorkIncome, earned, title);
            CheckGoal(player);
            await _context.SaveChangesAsync();

            return new WorkDealResult
            {
                Success = true,
                Message = $"Deal closed: {title} paid ${earned:N0}.",
                EarnedAmount = earned,
                NewBalance = player.LiquidBalance,
                NewNetWorth = NetWorth(player),
                DealTitle = title
            };
        }

        public async Task<TakeLoanResult> TakeLoanAsync(string playerId, decimal principal)
        {
            principal = Math.Round(principal, 0);
            if (principal <= 0)
            {
                return new TakeLoanResult { Message = "Choose a loan amount above $0." };
            }

            var player = await LoadPlayerAsync(playerId);
            if (player == null) return new TakeLoanResult { Message = "Player not found." };

            if (player.ActiveLoans.Count >= GameRules.MaxConcurrentLoans)
            {
                return new TakeLoanResult { Message = $"You already have {GameRules.MaxConcurrentLoans} loans. Repay one first." };
            }

            decimal availableCredit = GameRules.CreditLimit(NetWorth(player)) - TotalDebt(player);
            if (principal > availableCredit)
            {
                return new TakeLoanResult
                {
                    Message = $"The bank lends up to {GameRules.CreditLimitMultiplier:0}x your net worth. " +
                              $"You can borrow at most ${Math.Max(0m, availableCredit):N0} right now."
                };
            }

            var loan = new Loan
            {
                Principal = principal,
                InterestRate = GameRules.LoanAnnualRate,
                RemainingBalance = principal,
                MonthlyPayment = GameRules.MonthlyLoanPayment(principal),
                PlayerUserId = player.Id
            };

            player.LiquidBalance += principal;
            player.ActiveLoans.Add(loan);
            AddLog(player, AuditActionType.DebtService, principal,
                $"Borrowed ${principal:N0} at {GameRules.LoanAnnualRate * 100:0.#}% over {GameRules.LoanTermMonths} months");
            await _context.SaveChangesAsync();

            return new TakeLoanResult
            {
                Success = true,
                Message = $"Loan approved: ${principal:N0} at {GameRules.LoanAnnualRate * 100:0.#}%, ${loan.MonthlyPayment:N0}/month.",
                NewBalance = player.LiquidBalance,
                NewDebt = TotalDebt(player)
            };
        }

        public async Task<PlayerStateDto?> SetTargetAsync(string playerId, decimal target)
        {
            var player = await LoadPlayerAsync(playerId);
            if (player == null) return null;

            player.TargetNetWorth = Math.Clamp(target, GameRules.MinTarget, GameRules.MaxTarget);
            player.GoalReachedAtTurn = null;
            CheckGoal(player);
            await _context.SaveChangesAsync();

            return await GetPlayerStateAsync(playerId);
        }

        public async Task<bool> AbandonCareerAsync(string playerId)
        {
            var player = await LoadPlayerAsync(playerId);
            if (player == null) return false;

            foreach (var property in player.OwnedProperties)
            {
                property.OwnerId = null;
                property.IsOccupied = false;
            }
            player.OwnedProperties.Clear();

            _context.Loans.RemoveRange(player.ActiveLoans);
            _context.MarketEvents.RemoveRange(_context.MarketEvents.Where(e => e.PlayerUserId == playerId));
            _context.AuditLogs.RemoveRange(_context.AuditLogs.Where(a => a.PlayerUserId == playerId));

            player.LiquidBalance = GameRules.StartingCash;
            player.TurnsSurvived = 0;
            player.GoalReachedAtTurn = null;

            await _context.SaveChangesAsync();
            _workThrottle.Forget(playerId);
            return true;
        }

        // ---------------------------------------------------------------- helpers

        private Task<PlayerUser?> LoadPlayerAsync(string playerId) =>
            _context.Users
                .Include(u => u.OwnedProperties)
                .Include(u => u.ActiveLoans)
                .FirstOrDefaultAsync(u => u.Id == playerId);

        private static decimal PortfolioValue(PlayerUser player) => player.OwnedProperties.Sum(p => p.Price);

        private static decimal TotalDebt(PlayerUser player) => player.ActiveLoans.Sum(l => l.RemainingBalance);

        private static decimal NetWorth(PlayerUser player) =>
            player.LiquidBalance + PortfolioValue(player) - TotalDebt(player);

        private void CheckGoal(PlayerUser player)
        {
            if (player.GoalReachedAtTurn == null && NetWorth(player) >= player.TargetNetWorth)
            {
                player.GoalReachedAtTurn = player.TurnsSurvived;
                _logger.LogInformation("{Player} reached ${Target:N0} on turn {Turn}",
                    player.UserName, player.TargetNetWorth, player.TurnsSurvived);
            }
        }

        private void AddLog(PlayerUser player, AuditActionType type, decimal amount, string description, int? propertyId = null)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                PlayerUserId = player.Id,
                PropertyId = propertyId,
                ActionType = type,
                Description = description.Length > 250 ? description[..250] : description,
                Amount = amount,
                PostBalance = player.LiquidBalance,
                TurnNumber = player.TurnsSurvived
            });
        }

        private async Task TopUpListingsAsync()
        {
            if (await _context.Properties.CountAsync(p => p.OwnerId == null) < GameRules.MinOpenListings)
            {
                await GenerateProceduralPropertiesAsync(GameRules.MinOpenListings);
            }
        }

        /// <summary>Spreads an event's total multiplier evenly across its duration.</summary>
        private static decimal PerTurnFactor(MarketEvent evt) =>
            evt.DurationTurns <= 0 ? 1m : (decimal)Math.Pow((double)evt.Multiplier, 1d / evt.DurationTurns);

        private MarketEvent CreateRandomMarketEvent(string playerId)
        {
            string district = Districts[_random.Next(Districts.Length)];
            var (title, description, affected, multiplier, duration) = _random.Next(4) switch
            {
                0 => ("Tech Sector Boom", $"Venture capital floods into {district}: values there rise 25% over 4 turns.", district, 1.25m, 4),
                1 => ("Credit Crunch", "Rate hikes cool the whole city: all values fall 18% over 3 turns.", (string?)null, 0.82m, 3),
                2 => ("Transit Line Approved", $"A new metro line reaches {district}: values there rise 18% over 5 turns.", district, 1.18m, 5),
                _ => ("Industrial Re-Zoning", "Warehouses get new zoning: Industrial values rise 15% over 4 turns.", "Industrial", 1.15m, 4)
            };

            return new MarketEvent
            {
                PlayerUserId = playerId,
                Title = title,
                Description = description,
                AffectedDistrict = affected,
                Multiplier = multiplier,
                DurationTurns = duration,
                RemainingTurns = duration,
                IsActive = true
            };
        }

        private static PropertyDto ToDto(Property p) => new()
        {
            Id = p.Id,
            Title = p.Title,
            District = p.District,
            Type = p.Type,
            Price = p.Price,
            MonthlyRent = p.MonthlyRent,
            Condition = p.Condition,
            IsOccupied = p.IsOccupied,
            RowVersion = Convert.ToBase64String(p.RowVersion)
        };

        private sealed record WorkTier(int MinReward, int MaxReward, TimeSpan Length, string[] Titles);
    }
}

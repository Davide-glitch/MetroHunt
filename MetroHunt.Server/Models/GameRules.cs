namespace MetroHunt.Server.Models
{
    /// <summary>All the tuning numbers of the simulation, in one place.</summary>
    public static class GameRules
    {
        public const decimal StartingCash = 100_000m;
        public const decimal DefaultTarget = 10_000_000m;
        public const decimal MinTarget = 1_000_000m;
        public const decimal MaxTarget = 1_000_000_000m;

        /// <summary>Monthly gross rent as a share of value, for a property in perfect condition.</summary>
        public const decimal MonthlyRentYield = 0.0065m;
        /// <summary>Share of gross rent lost to vacancy and collection each turn.</summary>
        public const decimal VacancyAllowance = 0.05m;
        /// <summary>Yearly upkeep as a share of value, charged monthly.</summary>
        public const decimal AnnualMaintenanceRate = 0.01m;
        /// <summary>Condition lost per turn when upkeep cannot be paid in full.</summary>
        public const int UnpaidMaintenanceWear = 2;
        public const int MinCondition = 10;

        public const decimal RenovationCostRate = 0.05m;
        /// <summary>Value gained per condition point restored by a renovation (0.4% → +12% from 70%).</summary>
        public const decimal RenovationUpliftPerPoint = 0.004m;

        public const decimal LoanAnnualRate = 0.065m;
        public const int LoanTermMonths = 24;
        public const int MaxConcurrentLoans = 3;
        /// <summary>Total debt may not exceed this multiple of net worth.</summary>
        public const decimal CreditLimitMultiplier = 3m;

        public const double MarketEventChancePerTurn = 0.20;
        /// <summary>Listings are topped up after a purchase when fewer than this many are for sale.</summary>
        public const int MinOpenListings = 4;
        public const int MaxListingsPerBatch = 12;

        /// <summary>Gross monthly rent: full yield at 100% condition, half yield at 0%.</summary>
        public static decimal MonthlyRentFor(decimal price, int condition) =>
            Math.Round(price * MonthlyRentYield * (0.5m + 0.5m * condition / 100m), 0);

        public static decimal MonthlyAppreciation(string district) => district switch
        {
            "Financial" => 0.005m,
            "Downtown" => 0.004m,
            "Suburbs" => 0.003m,
            "Industrial" => 0.002m,
            _ => 0.003m
        };

        public static decimal CreditLimit(decimal netWorth) => Math.Max(0m, netWorth) * CreditLimitMultiplier;

        public static decimal MonthlyLoanPayment(decimal principal)
        {
            decimal monthlyRate = LoanAnnualRate / 12m;
            double discountFactor = Math.Pow(1d + (double)monthlyRate, -LoanTermMonths);
            return Math.Round(principal * monthlyRate / (1m - (decimal)discountFactor), 2);
        }
    }
}

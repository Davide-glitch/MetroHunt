namespace MetroHunt.Server.DTOs
{
    /// <summary>Everything the game screen needs about the signed-in player.</summary>
    public class PlayerStateDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public decimal LiquidBalance { get; set; }
        public int TurnsSurvived { get; set; }
        public decimal PortfolioValue { get; set; }
        public decimal TotalDebt { get; set; }
        public decimal NetWorth { get; set; }
        public decimal TargetNetWorth { get; set; }
        public int? GoalReachedAtTurn { get; set; }
        public decimal CreditLimit { get; set; }
        public decimal AvailableCredit { get; set; }
        public int LoanSlotsLeft { get; set; }
        public decimal LoanAnnualRate { get; set; }
        public decimal MonthlyDebtService { get; set; }
        public List<PropertyDto> OwnedProperties { get; set; } = new();
        public List<LoanDto> ActiveLoans { get; set; } = new();
        public List<MarketEventDto> ActiveEvents { get; set; } = new();
    }

    public class PropertyDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal MonthlyRent { get; set; }
        public int Condition { get; set; }
        public bool IsOccupied { get; set; }
        public string RowVersion { get; set; } = string.Empty;
    }

    public class LoanDto
    {
        public int Id { get; set; }
        public decimal Principal { get; set; }
        public decimal InterestRate { get; set; }
        public decimal RemainingBalance { get; set; }
        public decimal MonthlyPayment { get; set; }
    }

    public class MarketEventDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? AffectedDistrict { get; set; }
        public decimal Multiplier { get; set; }
        public int RemainingTurns { get; set; }
    }

    public class PropertyBuyResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int PropertyId { get; set; }
        public decimal NewBalance { get; set; }
        public decimal NewNetWorth { get; set; }
    }

    public class AdvanceTurnResult
    {
        public int TurnNumber { get; set; }
        public decimal GrossRent { get; set; }
        public decimal RentCollected { get; set; }
        public decimal VacancyLoss { get; set; }
        public decimal MaintenancePaid { get; set; }
        public decimal LoanPaymentsPaid { get; set; }
        public int MissedLoanPayments { get; set; }
        public decimal NetCashflow { get; set; }
        public decimal NewBalance { get; set; }
        public decimal NewNetWorth { get; set; }
        public string? NewEventTitle { get; set; }
        public string? NewEventDescription { get; set; }
    }

    public class TakeLoanResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal NewBalance { get; set; }
        public decimal NewDebt { get; set; }
    }

    public class RenovationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int PropertyId { get; set; }
        public int NewCondition { get; set; }
        public decimal NewMonthlyRent { get; set; }
        public decimal NewPrice { get; set; }
        public decimal NewBalance { get; set; }
    }

    public class WorkDealResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal EarnedAmount { get; set; }
        public decimal NewBalance { get; set; }
        public decimal NewNetWorth { get; set; }
        public string DealTitle { get; set; } = string.Empty;
    }

    public class AuditLogDto
    {
        public int Id { get; set; }
        public string ActionType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal PostBalance { get; set; }
        public int TurnNumber { get; set; }
        public DateTime Timestamp { get; set; }
        public string? PropertyTitle { get; set; }
    }
}

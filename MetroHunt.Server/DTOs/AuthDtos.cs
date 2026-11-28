namespace MetroHunt.Server.DTOs
{
    public class InvestorAuthDto
    {
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class SavedInvestorDto
    {
        public string UserName { get; set; } = string.Empty;
        public decimal LiquidBalance { get; set; }
        public int PropertiesCount { get; set; }
        public int TurnsSurvived { get; set; }
    }

    public class AuthResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public decimal LiquidBalance { get; set; }
    }

    public class BuyPropertyRequestDto
    {
        public string? RowVersionBase64 { get; set; }
    }

    public class LoanRequestDto
    {
        public decimal Principal { get; set; }
    }
}

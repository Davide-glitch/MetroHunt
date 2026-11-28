using MetroHunt.Server.Models;

namespace MetroHunt.Tests
{
    public class GameRulesTests
    {
        [Theory]
        [InlineData(100_000, 100, 650)] // full 0.65% yield
        [InlineData(100_000, 0, 325)]   // half yield at 0% condition
        [InlineData(100_000, 80, 585)]
        public void Rent_depends_on_price_and_condition(decimal price, int condition, decimal expectedRent)
        {
            Assert.Equal(expectedRent, GameRules.MonthlyRentFor(price, condition));
        }

        [Fact]
        public void Loan_payment_amortizes_over_24_months_at_6_5_percent()
        {
            Assert.Equal(4_454.63m, GameRules.MonthlyLoanPayment(100_000m));
        }

        [Theory]
        [InlineData(100_000, 300_000)]
        [InlineData(0, 0)]
        [InlineData(-50_000, 0)]
        public void Credit_limit_is_three_times_positive_net_worth(decimal netWorth, decimal expected)
        {
            Assert.Equal(expected, GameRules.CreditLimit(netWorth));
        }

        [Fact]
        public void Better_districts_appreciate_faster()
        {
            Assert.True(GameRules.MonthlyAppreciation("Financial") > GameRules.MonthlyAppreciation("Downtown"));
            Assert.True(GameRules.MonthlyAppreciation("Downtown") > GameRules.MonthlyAppreciation("Suburbs"));
            Assert.True(GameRules.MonthlyAppreciation("Suburbs") > GameRules.MonthlyAppreciation("Industrial"));
        }
    }
}

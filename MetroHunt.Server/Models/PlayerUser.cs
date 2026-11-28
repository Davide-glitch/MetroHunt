using Microsoft.AspNetCore.Identity;

namespace MetroHunt.Server.Models
{
    public class PlayerUser : IdentityUser
    {
        public decimal LiquidBalance { get; set; } = GameRules.StartingCash;
        public int TurnsSurvived { get; set; }

        /// <summary>Net worth this career is aiming for (each player picks their own).</summary>
        public decimal TargetNetWorth { get; set; } = GameRules.DefaultTarget;

        /// <summary>The turn on which the current target was first reached, or null if not yet.</summary>
        public int? GoalReachedAtTurn { get; set; }

        public virtual ICollection<Property> OwnedProperties { get; set; } = new List<Property>();
        public virtual ICollection<Loan> ActiveLoans { get; set; } = new List<Loan>();
    }
}

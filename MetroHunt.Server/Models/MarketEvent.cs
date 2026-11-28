using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MetroHunt.Server.Models
{
    /// <summary>
    /// A macro event in one player's city. While active it moves the value of that
    /// player's holdings in <see cref="AffectedDistrict"/> (or everywhere when null),
    /// spreading <see cref="Multiplier"/> evenly over <see cref="DurationTurns"/>.
    /// </summary>
    public class MarketEvent
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(450)]
        public string? PlayerUserId { get; set; }

        [ForeignKey(nameof(PlayerUserId))]
        public virtual PlayerUser? PlayerUser { get; set; }

        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(60)]
        public string? AffectedDistrict { get; set; }

        [Column(TypeName = "decimal(5,4)")]
        public decimal Multiplier { get; set; } = 1.0000m;

        public int DurationTurns { get; set; }
        public int RemainingTurns { get; set; }
        public bool IsActive { get; set; } = true;
    }
}

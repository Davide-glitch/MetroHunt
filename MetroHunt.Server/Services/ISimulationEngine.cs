using MetroHunt.Server.DTOs;
using MetroHunt.Server.Models;

namespace MetroHunt.Server.Services
{
    /// <summary>
    /// The game rules for one player's career. Every method that takes a player id
    /// only reads or changes that player's data (plus the shared listings they buy).
    /// Methods return null when the player does not exist.
    /// </summary>
    public interface ISimulationEngine
    {
        Task<PlayerStateDto?> GetPlayerStateAsync(string playerId);
        Task<List<PropertyDto>> GetOpenListingsAsync();
        Task<List<Property>> GenerateProceduralPropertiesAsync(int count);
        Task<PropertyBuyResult> BuyPropertyAsync(int propertyId, string playerId, byte[]? clientRowVersion = null);
        Task<AdvanceTurnResult?> AdvanceTurnAsync(string playerId);
        Task<RenovationResult> RenovatePropertyAsync(int propertyId, string playerId);
        Task<WorkDealResult> WorkDealAsync(string playerId, string tier);
        Task<TakeLoanResult> TakeLoanAsync(string playerId, decimal principal);
        Task<PlayerStateDto?> SetTargetAsync(string playerId, decimal target);
        Task<bool> AbandonCareerAsync(string playerId);
        Task<List<AuditLogDto>> GetAuditLogsAsync(string playerId);
    }
}

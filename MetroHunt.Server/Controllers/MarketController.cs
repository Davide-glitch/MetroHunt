using MetroHunt.Server.DTOs;
using MetroHunt.Server.Infrastructure;
using MetroHunt.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MetroHunt.Server.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class MarketController : ControllerBase
    {
        private readonly ISimulationEngine _engine;

        public MarketController(ISimulationEngine engine)
        {
            _engine = engine;
        }

        /// <summary>Listings nobody owns yet, cheapest first.</summary>
        [HttpGet("properties")]
        public async Task<IActionResult> GetListings() => Ok(await _engine.GetOpenListingsAsync());

        [HttpPost("buy/{propertyId:int}")]
        public async Task<IActionResult> BuyProperty(int propertyId, [FromBody] BuyPropertyRequestDto? request)
        {
            byte[]? rowVersion = null;
            if (!string.IsNullOrEmpty(request?.RowVersionBase64))
            {
                try
                {
                    rowVersion = Convert.FromBase64String(request.RowVersionBase64);
                }
                catch (FormatException)
                {
                    return BadRequest(new PropertyBuyResult { Message = "Invalid listing version. Refresh the market." });
                }
            }

            var result = await _engine.BuyPropertyAsync(propertyId, User.GetPlayerId(), rowVersion);
            return result.Success ? Ok(result) : Conflict(result);
        }

        [HttpPost("renovate/{propertyId:int}")]
        public async Task<IActionResult> RenovateProperty(int propertyId)
        {
            var result = await _engine.RenovatePropertyAsync(propertyId, User.GetPlayerId());
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("generate")]
        public async Task<IActionResult> GenerateListings([FromQuery] int count = 6)
        {
            var created = await _engine.GenerateProceduralPropertiesAsync(count);
            return Ok(new { Created = created.Count });
        }

        [HttpPost("loan")]
        public async Task<IActionResult> TakeLoan([FromBody] LoanRequestDto request)
        {
            var result = await _engine.TakeLoanAsync(User.GetPlayerId(), request.Principal);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpGet("audit-logs")]
        public async Task<IActionResult> GetAuditLogs() => Ok(await _engine.GetAuditLogsAsync(User.GetPlayerId()));
    }
}

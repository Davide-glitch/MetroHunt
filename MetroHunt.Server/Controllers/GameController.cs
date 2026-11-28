using MetroHunt.Server.Infrastructure;
using MetroHunt.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MetroHunt.Server.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class GameController : ControllerBase
    {
        private readonly ISimulationEngine _engine;

        public GameController(ISimulationEngine engine)
        {
            _engine = engine;
        }

        /// <summary>The signed-in player's balance, holdings, loans, goal and active events.</summary>
        [HttpGet("state")]
        public async Task<IActionResult> GetState()
        {
            var state = await _engine.GetPlayerStateAsync(User.GetPlayerId());
            return state == null ? NotFound() : Ok(state);
        }

        [HttpPost("advance-turn")]
        public async Task<IActionResult> AdvanceTurn()
        {
            var result = await _engine.AdvanceTurnAsync(User.GetPlayerId());
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost("work")]
        public async Task<IActionResult> WorkDeal([FromQuery] string tier = "quick")
        {
            var result = await _engine.WorkDealAsync(User.GetPlayerId(), tier);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("target")]
        public async Task<IActionResult> SetTarget([FromQuery] decimal target)
        {
            var state = await _engine.SetTargetAsync(User.GetPlayerId(), target);
            return state == null ? NotFound() : Ok(state);
        }

        /// <summary>Gives the player's holdings back to the market and restarts their career at turn 0.</summary>
        [HttpPost("abandon")]
        public async Task<IActionResult> AbandonCareer()
        {
            return await _engine.AbandonCareerAsync(User.GetPlayerId())
                ? Ok(new { Message = "Career restarted. Your holdings went back to the market." })
                : NotFound();
        }
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MetroHunt.Server.Data;
using MetroHunt.Server.DTOs;
using MetroHunt.Server.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace MetroHunt.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private const int MinNameLength = 2;
        private const int MaxNameLength = 32;
        private const int MinPasswordLength = 4;

        private readonly UserManager<PlayerUser> _userManager;
        private readonly SignInManager<PlayerUser> _signInManager;
        private readonly IConfiguration _config;
        private readonly MetroHuntDbContext _context;

        public AuthController(
            UserManager<PlayerUser> userManager,
            SignInManager<PlayerUser> signInManager,
            IConfiguration config,
            MetroHuntDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _config = config;
            _context = context;
        }

        [HttpGet("check-name")]
        public async Task<IActionResult> CheckName([FromQuery] string? name)
        {
            var error = ValidateName(name);
            if (error != null)
            {
                return Ok(new { exists = false, available = false, message = error });
            }

            var exists = await _userManager.FindByNameAsync(name!.Trim()) != null;
            return Ok(new
            {
                exists,
                available = !exists,
                message = exists
                    ? "This name is already in use. Please choose another investor name."
                    : "Investor name is available."
            });
        }

        [HttpGet("saved-investors")]
        public async Task<ActionResult<List<SavedInvestorDto>>> GetSavedInvestors()
        {
            var investors = await _userManager.Users
                .OrderByDescending(u => u.TurnsSurvived)
                .Take(6)
                .Select(u => new SavedInvestorDto
                {
                    UserName = u.UserName ?? "Investor",
                    LiquidBalance = u.LiquidBalance,
                    PropertiesCount = _context.Properties.Count(p => p.OwnerId == u.Id),
                    TurnsSurvived = u.TurnsSurvived
                })
                .ToListAsync();

            return Ok(investors);
        }

        [HttpPost("register-investor")]
        public async Task<ActionResult<AuthResponseDto>> RegisterInvestor([FromBody] InvestorAuthDto dto)
        {
            var nameError = ValidateName(dto.UserName);
            if (nameError != null)
            {
                return BadRequest(Fail(nameError));
            }

            if (string.IsNullOrEmpty(dto.Password) || dto.Password.Length < MinPasswordLength)
            {
                return BadRequest(Fail($"Password must be at least {MinPasswordLength} characters."));
            }

            var cleanName = dto.UserName.Trim();
            if (await _userManager.FindByNameAsync(cleanName) != null)
            {
                return Conflict(Fail("This name is already in use. Please choose another investor name."));
            }

            var user = new PlayerUser { UserName = cleanName };
            var createResult = await _userManager.CreateAsync(user, dto.Password);
            if (!createResult.Succeeded)
            {
                return BadRequest(Fail(string.Join(" ", createResult.Errors.Select(e => e.Description))));
            }

            return Ok(Success(user, $"Welcome, {cleanName}! Your career starts with ${user.LiquidBalance:N0} in cash."));
        }

        [HttpPost("login-investor")]
        public async Task<ActionResult<AuthResponseDto>> LoginInvestor([FromBody] InvestorAuthDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.UserName) || string.IsNullOrEmpty(dto.Password))
            {
                return BadRequest(Fail("Investor name and password are required."));
            }

            var cleanName = dto.UserName.Trim();
            var user = await _userManager.FindByNameAsync(cleanName);
            if (user == null)
            {
                return NotFound(Fail($"No saved career found for '{cleanName}'. Choose 'New Career' to create one."));
            }

            var check = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);
            if (check.IsLockedOut)
            {
                return StatusCode(StatusCodes.Status429TooManyRequests,
                    Fail("Too many wrong passwords. This career is locked for a few minutes."));
            }

            if (!check.Succeeded)
            {
                return Unauthorized(Fail($"Incorrect password for '{cleanName}'."));
            }

            return Ok(Success(user, $"Welcome back, {user.UserName}! Your portfolio is loaded."));
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { Message = "No active authentication session. Please sign in." });
            }

            var player = await _userManager.Users
                .Include(u => u.OwnedProperties)
                .Include(u => u.ActiveLoans)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (player == null) return NotFound();

            decimal portfolioVal = player.OwnedProperties.Sum(p => p.Price);
            decimal debtVal = player.ActiveLoans.Sum(l => l.RemainingBalance);

            return Ok(new
            {
                player.Id,
                player.UserName,
                player.LiquidBalance,
                player.TurnsSurvived,
                PortfolioValue = portfolioVal,
                TotalDebt = debtVal,
                NetWorth = player.LiquidBalance + portfolioVal - debtVal,
                OwnedProperties = player.OwnedProperties.Select(p => new
                {
                    p.Id,
                    p.Title,
                    p.District,
                    p.Type,
                    p.Price,
                    p.MonthlyRent,
                    p.Condition,
                    p.IsOccupied
                }),
                ActiveLoans = player.ActiveLoans.Select(l => new
                {
                    l.Id,
                    l.Principal,
                    l.InterestRate,
                    l.RemainingBalance,
                    l.MonthlyPayment
                })
            });
        }

        private static string? ValidateName(string? name)
        {
            var clean = name?.Trim() ?? string.Empty;
            if (clean.Length == 0) return "Please enter an investor name.";
            if (clean.Length < MinNameLength) return $"Investor name must be at least {MinNameLength} characters.";
            if (clean.Length > MaxNameLength) return $"Investor name must be at most {MaxNameLength} characters.";
            return null;
        }

        private static AuthResponseDto Fail(string message) => new() { Success = false, Message = message };

        private AuthResponseDto Success(PlayerUser user, string message) => new()
        {
            Success = true,
            Message = message,
            Token = GenerateJwtToken(user),
            UserId = user.Id,
            UserName = user.UserName ?? string.Empty,
            LiquidBalance = user.LiquidBalance
        };

        private string GenerateJwtToken(PlayerUser user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName ?? "Investor"),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}

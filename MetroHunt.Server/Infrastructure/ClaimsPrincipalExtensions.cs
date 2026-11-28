using System.Security.Claims;

namespace MetroHunt.Server.Infrastructure
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>
        /// The signed-in player's id. Only call this from [Authorize] endpoints,
        /// where the JWT middleware guarantees the claim is present.
        /// </summary>
        public static string GetPlayerId(this ClaimsPrincipal user) =>
            user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Authenticated request has no player id claim.");
    }
}

using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Application.Abstractions;

namespace AnkiWebParser.Services;

public sealed class HttpCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId
    {
        get
        {
            if (!IsAuthenticated)
                return null;

            var rawId = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? Principal?.FindFirstValue("userId");
            return Guid.TryParse(rawId, out var userId) ? userId : null;
        }
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using PlantPulse.Application.Common.Security;
using PlantPulse.Domain.Exceptions;
using PlantPulse.Infrastructure.Security;

namespace PlantPulse.Api.Services;

/// <summary>Reads the operator identity from the validated JWT.</summary>
public static class CurrentUser
{
    public static Guid RequireUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(TokenService.SubjectClaimType)
                      ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(subject, out var id)
            ? id
            : throw new UnauthorizedException("This endpoint requires an authenticated user.");
    }

    public static string Actor(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(JwtRegisteredClaimNames.Email)
        ?? principal.FindFirstValue(ClaimTypes.Email)
        ?? principal.Identity?.Name
        ?? "operator";

    public static bool IsAdmin(this ClaimsPrincipal principal) => principal.IsInRole(Roles.Admin);
}

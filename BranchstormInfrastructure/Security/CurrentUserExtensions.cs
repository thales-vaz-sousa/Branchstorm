using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace BranchstormDomain.Security;

public static class CurrentUserExtensions
{
    /// <summary>
    /// Código do usuário dono do token já conferido (claim <c>sub</c>).
    /// Quem é o usuário vem sempre daqui, nunca de um campo do JSON, da query ou de um cabeçalho.
    /// </summary>
    public static string GetUserCode(this ClaimsPrincipal user)
    {
        string? code = user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new UnauthenticatedException();
        }

        return code;
    }
}

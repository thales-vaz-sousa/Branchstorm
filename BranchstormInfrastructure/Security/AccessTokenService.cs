using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BranchstormDomain.Security;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public interface IAccessTokenService
{
    /// <summary>Emite o token de sessão do usuário, depois que a identidade já foi provada (ex.: Google).</summary>
    AccessToken Issue(string userCode, string name, string email);
}

public sealed class AccessTokenService(JwtSettings settings, TimeProvider timeProvider) : IAccessTokenService
{
    private readonly JsonWebTokenHandler handler = new();

    public AccessToken Issue(string userCode, string name, string email)
    {
        if (string.IsNullOrWhiteSpace(userCode))
        {
            throw new ArgumentException("userCode is required to issue a token.", nameof(userCode));
        }

        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        DateTime expires = now.AddMinutes(settings.AccessTokenMinutes);

        // Nada sensível aqui dentro: o conteúdo do JWT é só Base64, qualquer um lê.
        string token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, userCode),
                new Claim(JwtRegisteredClaimNames.Name, name ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Email, email ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            ]),
            SigningCredentials = new SigningCredentials(settings.SigningKey, SecurityAlgorithms.HmacSha256),
        });

        return new AccessToken(token, new DateTimeOffset(expires, TimeSpan.Zero));
    }
}

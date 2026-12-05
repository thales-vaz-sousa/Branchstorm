using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace BranchstormDomain.Security;

/// <summary>
/// Configuração do token de sessão do Branchstorm (JWT HS256 assinado pelo próprio back-end).
/// A chave é o segredo mais importante do sistema: vem de variável de ambiente
/// (<c>Jwt__Secret</c> ou <c>JWT_SECRET</c>), nunca do Git.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    /// <summary>Só para rodar na máquina do desenvolvedor. Recusada fora de Development.</summary>
    public const string DevelopmentSecret = "branchstorm-dev-only-secret-nao-use-em-producao-0123456789";

    public const int MinimumSecretBytes = 32;

    public required string Secret { get; init; }
    public string Issuer { get; init; } = "branchstorm";
    public string Audience { get; init; } = "branchstorm-api";
    public int AccessTokenMinutes { get; init; } = 30;

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Secret));

    public static JwtSettings Load(IConfiguration configuration, IHostEnvironment environment)
    {
        IConfigurationSection section = configuration.GetSection(SectionName);

        string? secret = section["Secret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            secret = configuration["JWT_SECRET"];
        }

        if (string.IsNullOrWhiteSpace(secret))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "Jwt:Secret não configurado. Defina a variável de ambiente Jwt__Secret (ou JWT_SECRET) com 32+ caracteres.");
            }

            secret = DevelopmentSecret;
        }

        if (!environment.IsDevelopment() && secret == DevelopmentSecret)
        {
            throw new InvalidOperationException("A chave de desenvolvimento do JWT não pode ser usada fora de Development.");
        }

        if (Encoding.UTF8.GetByteCount(secret) < MinimumSecretBytes)
        {
            throw new InvalidOperationException($"Jwt:Secret precisa de pelo menos {MinimumSecretBytes} bytes.");
        }

        int minutes = int.TryParse(section["AccessTokenMinutes"], out int parsed) && parsed is > 0 and <= 24 * 60
            ? parsed
            : 30;

        return new JwtSettings
        {
            Secret = secret,
            Issuer = string.IsNullOrWhiteSpace(section["Issuer"]) ? "branchstorm" : section["Issuer"]!,
            Audience = string.IsNullOrWhiteSpace(section["Audience"]) ? "branchstorm-api" : section["Audience"]!,
            AccessTokenMinutes = minutes,
        };
    }
}

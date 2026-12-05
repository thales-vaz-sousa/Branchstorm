using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;
using UserApiClassLibrary.Auth.Entities.Dtos;
using UserApiClassLibrary.User.Entities.Dtos;
using UserApiClassLibrary.User.Entities.Queries;
using UserApiClassLibrary.User.Entities.Results;
using UserApiClassLibrary.User.Repositories;
using UserApiClassLibrary.User.Services;

namespace UserApiClassLibrary.Auth.Services
{
    public class GoogleAuthService(
        IConfiguration configuration,
        IUserRepository userRepository,
        IUserService userService
        ) : IGoogleAuthService
    {
        public const string ClientIdKey = "Google:ClientId";

        public async Task<UserResult> SignInAsync(GoogleLoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Credential))
            {
                throw new GoogleAuthInvalidTokenException("Credential is required.");
            }

            string[] clientIds = (configuration[ClientIdKey] ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (clientIds.Length == 0)
            {
                throw new GoogleAuthNotConfiguredException();
            }

            GoogleJsonWebSignature.Payload payload;

            try
            {
                // Confere assinatura (chaves públicas do Google), emissor, expiração e audience.
                payload = await GoogleJsonWebSignature.ValidateAsync(
                    dto.Credential,
                    new GoogleJsonWebSignature.ValidationSettings { Audience = clientIds });
            }
            catch (InvalidJwtException ex)
            {
                throw new GoogleAuthInvalidTokenException($"Invalid Google token: {ex.Message}");
            }

            if (string.IsNullOrWhiteSpace(payload.Email) || !payload.EmailVerified)
            {
                throw new GoogleAuthInvalidTokenException("Google account e-mail is missing or not verified.");
            }

            string email = payload.Email.Trim().ToLowerInvariant();

            UserResult? existing = (await userRepository.FindAsync(new FindUsersQuery { Email = email }))
                .FirstOrDefault();

            if (existing is not null)
            {
                return existing;
            }

            string name = string.IsNullOrWhiteSpace(payload.Name)
                ? email.Split('@')[0]
                : payload.Name.Trim();

            return await userService.CreateAsync(new UserDto(name, email));
        }
    }
}

using BranchstormDomain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using UserApiClassLibrary.Auth.Entities.Dtos;
using UserApiClassLibrary.Auth.Entities.Results;
using UserApiClassLibrary.Auth.Services;
using UserApiClassLibrary.User.Entities.Results;
using UserApiClassLibrary.User.Services;

namespace UserServiceApi.Controllers
{
    /// <summary>
    /// Fica sob /api/user/auth para passar pela mesma location /user/ do gateway nginx.
    /// Única parte pública da API: provar quem você é e receber o token de sessão.
    /// </summary>
    [ApiController]
    [Route("api/user/auth")]
    public class AuthController(
        IGoogleAuthService googleAuthService,
        IUserService userService,
        IAccessTokenService accessTokenService,
        IWebHostEnvironment environment,
        IConfiguration configuration
        ) : ControllerBase
    {
        public const string AllowDevLoginKey = "Auth:AllowDevLogin";

        [HttpPost("google")]
        [AllowAnonymous]
        [EnableRateLimiting(SecurityExtensions.AuthRateLimitPolicy)]
        public async Task<ActionResult<AuthSessionResult>> Google([FromBody] GoogleLoginDto dto)
        {
            try
            {
                UserResult user = await googleAuthService.SignInAsync(dto);
                return Ok(CreateSession(user));
            }
            catch (GoogleAuthInvalidTokenException)
            {
                // Mensagem fixa: o motivo exato (assinatura, audience, expiração) fica no servidor.
                return Problem("Login com Google inválido ou expirado.", statusCode: StatusCodes.Status401Unauthorized);
            }
            catch (GoogleAuthNotConfiguredException)
            {
                return Problem("Login com Google indisponível no momento.", statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }

        /// <summary>
        /// Login sem senha para a API local (seletor de usuários). Só existe em Development com
        /// Auth:AllowDevLogin=true; em qualquer outro caso responde 404, como se a rota não existisse.
        /// </summary>
        [HttpPost("dev")]
        [AllowAnonymous]
        [EnableRateLimiting(SecurityExtensions.AuthRateLimitPolicy)]
        public async Task<ActionResult<AuthSessionResult>> Dev([FromBody] DevLoginDto dto)
        {
            if (!IsDevLoginEnabled(environment, configuration))
            {
                return NotFound();
            }

            UserResult? user = await userService.FindOneAsync(dto.Code);
            return user is null
                ? Problem("Usuário não encontrado.", statusCode: StatusCodes.Status401Unauthorized)
                : Ok(CreateSession(user));
        }

        /// <summary>Quem sou eu: vem do "sub" do token, nunca de um campo do JSON.</summary>
        [HttpGet("me")]
        public async Task<ActionResult<UserResult>> Me()
        {
            UserResult? user = await userService.FindOneAsync(User.GetUserCode());
            return user is null ? Unauthorized() : Ok(user);
        }

        public static bool IsDevLoginEnabled(IWebHostEnvironment environment, IConfiguration configuration)
        {
            return environment.IsDevelopment() && configuration.GetValue<bool>(AllowDevLoginKey);
        }

        private AuthSessionResult CreateSession(UserResult user)
        {
            AccessToken token = accessTokenService.Issue(user.Code, user.Name, user.Email);

            return new AuthSessionResult
            {
                User = user,
                AccessToken = token.Token,
                ExpiresAt = token.ExpiresAt,
            };
        }
    }
}

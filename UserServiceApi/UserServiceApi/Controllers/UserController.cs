using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserApiClassLibrary.User.Entities.Dtos;
using UserApiClassLibrary.User.Entities.Queries;
using UserApiClassLibrary.User.Entities.Results;
using UserApiClassLibrary.User.Services;

namespace UserServiceApi.Controllers
{
    /// <summary>Todas as rotas exigem token (política padrão). Ver AuthController para o login.</summary>
    [ApiController]
    [Route("api/[controller]")]
    public class UserController(
        IUserService userService,
        IWebHostEnvironment environment,
        IConfiguration configuration
        ): ControllerBase
    {
        private readonly IUserService userService = userService;

        /// <summary>
        /// Cadastro manual de usuário. Em produção a conta nasce no login com Google; aqui só
        /// quem já tem token cadastra (ex.: convidar alguém para a equipe). Sem token, só na
        /// API local com login de desenvolvimento ligado (tela de seleção de usuários).
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<UserResult>> CreateUser([FromBody] UserDto userDto)
        {
            bool authenticated = User.Identity?.IsAuthenticated == true;

            if (!authenticated && !AuthController.IsDevLoginEnabled(environment, configuration))
            {
                return Problem("Token ausente, inválido ou expirado.", statusCode: StatusCodes.Status401Unauthorized);
            }

            return Ok(await userService.CreateAsync(userDto));
        }

        /// <summary>Busca de usuários. Sem token, só na API local com login de desenvolvimento.</summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<UserResult>>> Find([FromQuery] FindUsersQuery query)
        {
            if (User.Identity?.IsAuthenticated != true && !AuthController.IsDevLoginEnabled(environment, configuration))
            {
                return Problem("Token ausente, inválido ou expirado.", statusCode: StatusCodes.Status401Unauthorized);
            }

            return Ok(await userService.FindAsync(query));
        }

        [HttpGet("{code}")]
        public async Task<ActionResult<UserResult>> FindOne(string code)
        {
            UserResult? user = await userService.FindOneAsync(code);
            return user is null ? NotFound() : Ok(user);
        }
    }
}

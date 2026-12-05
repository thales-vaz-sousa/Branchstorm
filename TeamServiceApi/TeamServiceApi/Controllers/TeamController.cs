using BranchstormDomain.Security;
using Microsoft.AspNetCore.Mvc;
using TeamApiClassLibrary.Team.Entities.Dtos;
using TeamApiClassLibrary.Team.Entities.Results;
using TeamApiClassLibrary.Team.Services;

namespace TeamServiceApi.Controllers
{
    /// <summary>Todas as rotas exigem token (política padrão). O usuário vem do token.</summary>
    [ApiController]
    [Route("api/[controller]")]
    public class TeamController(
        ITeamService teamService
        ) : ControllerBase
    {
        private readonly ITeamService teamService = teamService;

        [HttpPost]
        public async Task<ActionResult<TeamResult>> CreateTeam([FromBody] TeamDto teamDto)
        {
            return Ok(await teamService.CreateAsync(teamDto, User.GetUserCode()));
        }

        /// <summary>
        /// Equipes do usuário do token. O parâmetro userCode continua aceito por compatibilidade,
        /// mas só pode ser o próprio usuário: listar as equipes de outra pessoa responde 403.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TeamResult>>> FindTeamsByUser([FromQuery] string? userCode)
        {
            string currentUserCode = User.GetUserCode();

            if (!string.IsNullOrWhiteSpace(userCode) && userCode != currentUserCode)
            {
                return Problem("Só é possível listar as próprias equipes.", statusCode: StatusCodes.Status403Forbidden);
            }

            return Ok(await teamService.FindByUserAsync(currentUserCode));
        }

        [HttpGet("{code}")]
        public async Task<ActionResult<TeamResult>> FindTeam([FromRoute] string code)
        {
            return Ok(await teamService.FindOneAsync(code, User.GetUserCode()));
        }

        [HttpPatch("{code}")]
        public async Task<ActionResult<TeamResult>> UpdateTeamMembers([FromRoute] string code, [FromBody] TeamDto teamDto)
        {
            return Ok(await teamService.UpdateMembersAsync(code, teamDto, User.GetUserCode()));
        }
    }
}

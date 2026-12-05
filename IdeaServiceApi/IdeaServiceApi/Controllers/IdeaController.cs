using BranchstormDomain.Security;
using IdeaApiClassLibrary.Link.Entities.Dtos;
using IdeaApiClassLibrary.Link.Entities.Results;
using IdeaApiClassLibrary.Link.Services;
using Microsoft.AspNetCore.Mvc;

namespace IdeaServiceApi.Controllers
{
    /// <summary>
    /// Todas as rotas exigem token (política padrão). Quem pode ler/escrever é decidido pela
    /// raiz da árvore (autor ou equipe); nó de outra equipe responde 404.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class IdeaController(
        ILinkService linkService
        ) : ControllerBase
    {
        private readonly ILinkService linkService = linkService;

        [HttpPost]
        public async Task<ActionResult<LinkResult>> CreateLink([FromBody] LinkDto linkDto)
        {
            return Ok(await linkService.CreateAsync(linkDto, User.GetUserCode()));
        }

        /// <summary>O que o usuário do token pode fazer em cada nó (só os que ele pode ler).</summary>
        [HttpGet("access")]
        public async Task<ActionResult<IEnumerable<LinkAccess>>> FindAccess([FromQuery] string[]? codes)
        {
            return Ok(await linkService.FindAccessAsync(codes ?? [], User.GetUserCode()));
        }

        [HttpGet("{code}")]
        public async Task<ActionResult<LinkResult>> FindLink([FromRoute] string code)
        {
            return Ok(await linkService.FindOneAsync(code, User.GetUserCode()));
        }

        [HttpGet("tree/{code}")]
        public async Task<ActionResult<IEnumerable<LinkResult>>> FindTree([FromRoute] string code)
        {
            IEnumerable<LinkResult> tree = await linkService.FindTreeAsync(code, User.GetUserCode());
            return tree.Any() ? Ok(tree) : NotFound();
        }

        [HttpPut("select/{code}")]
        public async Task<ActionResult<LinkResult>> SelectLink([FromRoute] string code, [FromBody] LinkValidationDto? body)
        {
            LinkResult? link = await linkService.SelectAsync(code, body?.Reason, User.GetUserCode());
            return link is null ? NotFound() : Ok(link);
        }

        [HttpPut("validation/{code}")]
        public async Task<ActionResult<LinkResult>> UpdateValidation([FromRoute] string code, [FromBody] LinkValidationDto validationDto)
        {
            LinkResult? link = await linkService.UpdateValidationAsync(code, validationDto, User.GetUserCode());
            return link is null ? NotFound() : Ok(link);
        }
    }
}

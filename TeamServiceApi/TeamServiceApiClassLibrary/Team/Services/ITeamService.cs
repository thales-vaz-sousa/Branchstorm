using TeamApiClassLibrary.Team.Entities.Dtos;
using TeamApiClassLibrary.Team.Entities.Results;

namespace TeamApiClassLibrary.Team.Services
{
    /// <summary>
    /// Toda operação recebe o código do usuário do token (<c>currentUserCode</c>) e confere
    /// a permissão dele na equipe. Nunca confiar em um userCode vindo do cliente.
    /// </summary>
    public interface ITeamService
    {
        Task<TeamResult> CreateAsync(TeamDto teamDto, string currentUserCode);
        Task<TeamResult> FindOneAsync(string code, string currentUserCode);
        Task<IEnumerable<TeamResult>> FindByUserAsync(string currentUserCode);
        Task<TeamResult> UpdateMembersAsync(string code, TeamDto teamDto, string currentUserCode);
    }
}

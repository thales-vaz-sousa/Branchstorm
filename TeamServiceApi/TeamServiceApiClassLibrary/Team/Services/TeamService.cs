using BranchstormDomain.Domain;
using BranchstormDomain.Security;
using BranchstormDomain.Util;
using TeamApiClassLibrary.Team.Entities.Dtos;
using TeamApiClassLibrary.Team.Entities.Results;
using TeamApiClassLibrary.Team.Repositories;

namespace TeamApiClassLibrary.Team.Services
{
    public class TeamService(
        ITeamRepository teamRepository
        ) : ITeamService
    {
        public const int MaxMembers = 100;

        private static readonly TeamMemberRole[] ManagerRoles = [TeamMemberRole.Admin, TeamMemberRole.Owner];

        public async Task<TeamResult> CreateAsync(TeamDto teamDto, string currentUserCode)
        {
            teamDto.ValidateDomain();

            List<TeamMember> members = NormalizeMembers(teamDto.Members);

            // Quem cria é dono: se não veio na lista, entra como Owner; se veio com papel menor, vira Owner.
            TeamMember? self = members.FirstOrDefault(m => m.UserCode == currentUserCode);
            if (self is null)
            {
                members.Insert(0, new TeamMember { UserCode = currentUserCode, Role = TeamMemberRole.Owner });
            }
            else if (!ManagerRoles.Contains(self.Role))
            {
                self.Role = TeamMemberRole.Owner;
            }

            TeamDto toCreate = new()
            {
                Name = teamDto.Name.Trim(),
                Description = teamDto.Description?.Trim(),
                Members = members,
            };

            toCreate.Code = DeterministicGuid.Generate(toCreate).ToString();

            return await teamRepository.CreateAsync(toCreate);
        }

        public async Task<TeamResult> FindOneAsync(string code, string currentUserCode)
        {
            TeamResult team = await FindVisibleAsync(code, currentUserCode);
            return team;
        }

        public Task<IEnumerable<TeamResult>> FindByUserAsync(string currentUserCode)
        {
            if (string.IsNullOrWhiteSpace(currentUserCode))
            {
                throw new ArgumentException("UserCode cannot be null or empty.", nameof(currentUserCode));
            }

            return teamRepository.FindByUserAsync(currentUserCode);
        }

        public async Task<TeamResult> UpdateMembersAsync(string code, TeamDto teamDto, string currentUserCode)
        {
            TeamResult team = await FindVisibleAsync(code, currentUserCode);

            TeamMemberRole role = team.Members.First(m => m.UserCode == currentUserCode).Role;
            if (!ManagerRoles.Contains(role))
            {
                throw new ForbiddenAccessException("Só administradores e donos da equipe alteram os membros.");
            }

            teamDto.ValidateDomain();

            List<TeamMember> members = NormalizeMembers(teamDto.Members);

            // A equipe nunca fica sem ninguém para administrá-la.
            if (!members.Any(m => ManagerRoles.Contains(m.Role)))
            {
                throw new ArgumentException("A equipe precisa de pelo menos um administrador ou dono.");
            }

            return await teamRepository.UpdateMembersAsync(team.Code, new TeamDto
            {
                Name = team.Name,
                Description = team.Description,
                Members = members,
            });
        }

        /// <summary>
        /// Equipe que o usuário pode ver (é membro). Para quem não é membro responde 404, e não 403,
        /// para não confirmar que a equipe existe (IDOR, nº 1 do OWASP Top 10).
        /// </summary>
        private async Task<TeamResult> FindVisibleAsync(string code, string currentUserCode)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("Code cannot be null or empty.", nameof(code));
            }

            TeamResult? team = await teamRepository.FindOneAsync(code);

            if (team is null || !(team.Members ?? []).Any(m => m.UserCode == currentUserCode))
            {
                throw new ResourceNotFoundException("Equipe não encontrada.");
            }

            return team;
        }

        private static List<TeamMember> NormalizeMembers(IEnumerable<TeamMember>? members)
        {
            List<TeamMember> result = [];

            foreach (TeamMember member in members ?? [])
            {
                if (member is null || string.IsNullOrWhiteSpace(member.UserCode))
                {
                    throw new ArgumentException("UserCode é obrigatório em todos os membros.");
                }

                string userCode = member.UserCode.Trim();
                if (userCode.Length > 64)
                {
                    throw new ArgumentException("UserCode inválido.");
                }

                if (!Enum.IsDefined(member.Role))
                {
                    throw new ArgumentException($"Papel inválido para o membro '{userCode}'.");
                }

                if (result.Any(m => m.UserCode == userCode))
                {
                    throw new ArgumentException($"Membro '{userCode}' repetido.");
                }

                result.Add(new TeamMember { UserCode = userCode, Role = member.Role });
            }

            if (result.Count > MaxMembers)
            {
                throw new ArgumentException($"Máximo de {MaxMembers} membros por equipe.");
            }

            return result;
        }
    }
}

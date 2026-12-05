using BranchstormDomain.Security;
using IdeaApiClassLibrary.Link.Entities.Results;
using IdeaApiClassLibrary.Link.Repositories;

namespace IdeaApiClassLibrary.Link.Security
{
    /// <summary>
    /// Decide o que o usuário do token pode fazer num nó, olhando a raiz da árvore:
    /// - autor da raiz: lê e escreve;
    /// - membro da equipe da raiz: Admin, Owner e Collaborator leem e escrevem; Evaluator só lê (e comenta);
    /// - qualquer outro: nada (a API responde 404, sem confirmar que o nó existe).
    /// </summary>
    public interface ILinkAuthorizer
    {
        Task<LinkAccess> GetAccessAsync(string code, string userCode, CancellationToken cancellationToken = default);
        Task<LinkOwnership> EnsureCanReadAsync(string code, string userCode, CancellationToken cancellationToken = default);
        Task<LinkOwnership> EnsureCanWriteAsync(string code, string userCode, CancellationToken cancellationToken = default);
        Task EnsureCanWriteInTeamAsync(string teamCode, string userCode, CancellationToken cancellationToken = default);
    }

    public sealed class LinkAuthorizer(
        ILinkRepository linkRepository,
        ITeamMembershipClient teams
    ) : ILinkAuthorizer
    {
        private static readonly string[] WriterRoles = ["Admin", "Owner", "Collaborator"];
        private static readonly string[] ReaderRoles = ["Admin", "Owner", "Collaborator", "Evaluator"];

        public async Task<LinkAccess> GetAccessAsync(string code, string userCode, CancellationToken cancellationToken = default)
        {
            LinkOwnership? root = await linkRepository.FindRootAsync(code);
            if (root is null)
            {
                return new LinkAccess(code, false, false);
            }

            (bool canRead, bool canWrite) = await ResolveAsync(root, userCode, cancellationToken);
            return new LinkAccess(code, canRead, canWrite);
        }

        public async Task<LinkOwnership> EnsureCanReadAsync(string code, string userCode, CancellationToken cancellationToken = default)
        {
            LinkOwnership root = await FindRootOrThrowAsync(code);
            (bool canRead, _) = await ResolveAsync(root, userCode, cancellationToken);

            if (!canRead)
            {
                throw new ResourceNotFoundException("Nó não encontrado.");
            }

            return root;
        }

        public async Task<LinkOwnership> EnsureCanWriteAsync(string code, string userCode, CancellationToken cancellationToken = default)
        {
            LinkOwnership root = await FindRootOrThrowAsync(code);
            (bool canRead, bool canWrite) = await ResolveAsync(root, userCode, cancellationToken);

            if (!canRead)
            {
                throw new ResourceNotFoundException("Nó não encontrado.");
            }

            if (!canWrite)
            {
                throw new ForbiddenAccessException("Avaliadores só podem ler e comentar.");
            }

            return root;
        }

        public async Task EnsureCanWriteInTeamAsync(string teamCode, string userCode, CancellationToken cancellationToken = default)
        {
            string? role = await teams.GetRoleAsync(teamCode, userCode, cancellationToken);

            if (role is null)
            {
                throw new ResourceNotFoundException("Equipe não encontrada.");
            }

            if (!WriterRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
            {
                throw new ForbiddenAccessException("Avaliadores não criam problemas na equipe.");
            }
        }

        private async Task<LinkOwnership> FindRootOrThrowAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("Code cannot be null or empty.", nameof(code));
            }

            return await linkRepository.FindRootAsync(code)
                ?? throw new ResourceNotFoundException("Nó não encontrado.");
        }

        private async Task<(bool CanRead, bool CanWrite)> ResolveAsync(LinkOwnership root, string userCode, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(root.AutorCode) && root.AutorCode == userCode)
            {
                return (true, true);
            }

            if (string.IsNullOrWhiteSpace(root.TeamCode))
            {
                return (false, false);
            }

            string? role = await teams.GetRoleAsync(root.TeamCode, userCode, cancellationToken);
            if (role is null)
            {
                return (false, false);
            }

            return (ReaderRoles.Contains(role, StringComparer.OrdinalIgnoreCase),
                    WriterRoles.Contains(role, StringComparer.OrdinalIgnoreCase));
        }
    }
}

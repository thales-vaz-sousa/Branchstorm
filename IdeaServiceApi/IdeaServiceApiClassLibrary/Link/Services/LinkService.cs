using BranchstormDomain.Domain;
using BranchstormDomain.Security;
using BranchstormDomain.Util;
using IdeaApiClassLibrary.Link.Entities;
using IdeaApiClassLibrary.Link.Entities.Dtos;
using IdeaApiClassLibrary.Link.Entities.Results;
using IdeaApiClassLibrary.Link.Repositories;
using IdeaApiClassLibrary.Link.Security;

namespace IdeaApiClassLibrary.Link.Services
{
    public class LinkService(
        ILinkRepository linkRepository,
        ILinkAuthorizer authorizer
        ) : ILinkService
    {
        public const int MaxAccessCodes = 100;

        public async Task<LinkResult> CreateAsync(LinkDto linkDto, string currentUserCode)
        {
            linkDto.ValidateDomain();

            if (linkDto.Type == LinkType.Problem && !string.IsNullOrWhiteSpace(linkDto.FatherCode))
            {
                throw new ArgumentException("A problem link cannot have a father.", nameof(linkDto));
            }

            if (linkDto.Type != LinkType.Problem && string.IsNullOrWhiteSpace(linkDto.FatherCode))
            {
                throw new ArgumentException("A solution or version link must have a father.", nameof(linkDto));
            }

            // Autor é sempre quem está no token, nunca o que veio no JSON.
            linkDto.AutorCode = currentUserCode;

            if (linkDto.Type == LinkType.Problem)
            {
                // Problema numa equipe: só quem escreve na equipe (não avaliadores).
                if (!string.IsNullOrWhiteSpace(linkDto.TeamCode))
                {
                    await authorizer.EnsureCanWriteInTeamAsync(linkDto.TeamCode, currentUserCode);
                }
            }
            else
            {
                // Filho: precisa poder escrever na árvore do pai e herda a equipe da raiz.
                LinkOwnership root = await authorizer.EnsureCanWriteAsync(linkDto.FatherCode!, currentUserCode);
                linkDto.TeamCode = root.TeamCode;
            }

            linkDto.Code = DeterministicGuid.Generate(linkDto).ToString();

            return await linkRepository.CreateAsync(linkDto);
        }

        public async Task<LinkResult> FindOneAsync(string code, string currentUserCode)
        {
            await authorizer.EnsureCanReadAsync(code, currentUserCode);

            return await linkRepository.FindOneAsync(code)
                ?? throw new ResourceNotFoundException("Nó não encontrado.");
        }

        public async Task<IEnumerable<LinkResult>> FindTreeAsync(string code, string currentUserCode)
        {
            await authorizer.EnsureCanReadAsync(code, currentUserCode);

            return await linkRepository.FindTreeAsync(code);
        }

        public async Task<LinkResult?> SelectAsync(string code, string? reason, string currentUserCode)
        {
            if (reason is { Length: > 2000 })
            {
                throw new ArgumentException("Reason must have at most 2000 characters.", nameof(reason));
            }

            await authorizer.EnsureCanWriteAsync(code, currentUserCode);

            return await linkRepository.SelectAsync(code, reason);
        }

        public async Task<LinkResult?> UpdateValidationAsync(string code, LinkValidationDto validationDto, string currentUserCode)
        {
            validationDto.ValidateDomain();

            await authorizer.EnsureCanWriteAsync(code, currentUserCode);

            return await linkRepository.UpdateValidationAsync(code, validationDto.Validation, validationDto.Reason);
        }

        /// <summary>
        /// Usado por Hipóteses e Feedback (com o token do usuário repassado): devolve só os nós
        /// que o usuário pode ler, com a indicação de escrita.
        /// </summary>
        public async Task<IReadOnlyList<LinkAccess>> FindAccessAsync(IEnumerable<string> codes, string currentUserCode)
        {
            List<string> distinct = (codes ?? [])
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct()
                .ToList();

            if (distinct.Count == 0)
            {
                throw new ArgumentException("codes query parameter is required.", nameof(codes));
            }

            if (distinct.Count > MaxAccessCodes)
            {
                throw new ArgumentException($"Maximum {MaxAccessCodes} codes allowed at once.", nameof(codes));
            }

            List<LinkAccess> result = [];
            foreach (string code in distinct)
            {
                LinkAccess access = await authorizer.GetAccessAsync(code, currentUserCode);
                if (access.CanRead)
                {
                    result.Add(access);
                }
            }

            return result;
        }
    }
}

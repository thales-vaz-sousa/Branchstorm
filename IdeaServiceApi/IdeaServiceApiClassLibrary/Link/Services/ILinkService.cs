using BranchstormDomain.Security;
using IdeaApiClassLibrary.Link.Entities.Dtos;
using IdeaApiClassLibrary.Link.Entities.Results;

namespace IdeaApiClassLibrary.Link.Services
{
    /// <summary>Toda operação recebe o usuário do token e confere a permissão na árvore.</summary>
    public interface ILinkService
    {
        Task<LinkResult> CreateAsync(LinkDto linkDto, string currentUserCode);
        Task<LinkResult> FindOneAsync(string code, string currentUserCode);
        Task<IEnumerable<LinkResult>> FindTreeAsync(string code, string currentUserCode);
        Task<LinkResult?> SelectAsync(string code, string? reason, string currentUserCode);
        Task<LinkResult?> UpdateValidationAsync(string code, LinkValidationDto validationDto, string currentUserCode);
        Task<IReadOnlyList<LinkAccess>> FindAccessAsync(IEnumerable<string> codes, string currentUserCode);
    }
}

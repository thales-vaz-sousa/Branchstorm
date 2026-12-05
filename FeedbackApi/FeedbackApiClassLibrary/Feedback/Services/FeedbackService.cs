using BranchstormDomain.Domain;
using BranchstormDomain.Security;
using BranchstormDomain.Util;
using FeedbackApiClassLibrary.Feedback.Entities.Dtos;
using FeedbackApiClassLibrary.Feedback.Entities.Queries;
using FeedbackApiClassLibrary.Feedback.Entities.Results;
using FeedbackApiClassLibrary.Feedback.Repositories;

namespace FeedbackApiClassLibrary.Feedback.Services;

public class FeedbackService(
    IFeedbackRepository feedbackRepository,
    ILinkAccessClient linkAccess
) : IFeedbackService
{
    public async Task<FeedbackResult> CreateAsync(FeedbackDto feedbackDto, string currentUserCode)
    {
        // Autor vem do token: ninguém comenta em nome de outra pessoa.
        feedbackDto.AutorCode = currentUserCode;

        feedbackDto.ValidateDomain();

        // Qualquer membro que lê a árvore comenta (inclusive avaliadores).
        if (await linkAccess.GetAsync(feedbackDto.LinkCode) is null)
        {
            throw new ResourceNotFoundException("Nó não encontrado.");
        }

        feedbackDto.Code = DeterministicGuid.Generate(feedbackDto).ToString();

        return await feedbackRepository.CreateAsync(feedbackDto);
    }

    public async Task<IEnumerable<FeedbackResult>> FindAsync(FindFeedbacksQuery query)
    {
        query.ValidateDomain();

        // Só os nós que o usuário pode ler; os outros somem da resposta.
        HashSet<string> readable = (await linkAccess.GetManyAsync(query.LinkCodes ?? []))
            .Select(a => a.Code)
            .ToHashSet();

        if (readable.Count == 0)
        {
            return [];
        }

        return await feedbackRepository.FindAsync(query with
        {
            LinkCodes = (query.LinkCodes ?? []).Where(readable.Contains).Distinct().ToArray(),
        });
    }

    public async Task<FeedbackResult?> FindOneAsync(FindFeedbackQuery query)
    {
        query.ValidateDomain();

        if (await linkAccess.GetAsync(query.LinkCode) is null)
        {
            return null;
        }

        return await feedbackRepository.FindOneAsync(query);
    }
}

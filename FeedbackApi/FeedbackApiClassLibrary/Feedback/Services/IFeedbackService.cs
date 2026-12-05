using FeedbackApiClassLibrary.Feedback.Entities.Dtos;
using FeedbackApiClassLibrary.Feedback.Entities.Queries;
using FeedbackApiClassLibrary.Feedback.Entities.Results;

namespace FeedbackApiClassLibrary.Feedback.Services;

public interface IFeedbackService
{
    /// <summary>O autor é o usuário do token (<paramref name="currentUserCode"/>), nunca o do JSON.</summary>
    Task<FeedbackResult> CreateAsync(FeedbackDto feedbackDto, string currentUserCode);
    Task<IEnumerable<FeedbackResult>> FindAsync(FindFeedbacksQuery query);
    Task<FeedbackResult?> FindOneAsync(FindFeedbackQuery query);
}

using Cbrain.DTOs.Common;
using Cbrain.DTOs.Frontend.Requests;
using Cbrain.DTOs.Requests;

namespace Cbrain.Application.Interfaces
{
    public interface IChatService
    {
        Task<ChatSessionDto> CreateSessionAsync(
            int organizationId,
            Guid? knowledgeBaseId,
            Guid? projectId,
            string userId,
            string? title,
            CancellationToken cancellationToken = default);


        Task<ChatMessageDto> AddUserMessageAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            string content,
            CancellationToken cancellationToken = default);

        Task<ChatMessageDto> AddAssistantMessageAsync(
            Guid sessionId,
            int organizationId,
            string content,
            CancellationToken cancellationToken = default);

        Task<ChatMessageDto> SubmitMessageFeedbackAsync(
            Guid messageId,
            Guid sessionId,
            int organizationId,
            string userId,
            SubmitChatMessageFeedbackRequest request,
            CancellationToken cancellationToken = default);

        Task<ChatMessageDto> DeleteMessageFeedbackAsync(
            Guid messageId,
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default);

        Task<ChatSessionWithMessagesDto> GetSessionWithMessagesAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            int? lastNMessages = null,
            CancellationToken cancellationToken = default);

        Task<PagedResult<ChatSessionSummaryDto>> GetSessionsAsync(
            int organizationId,
            int pageNumber = 1,
            int pageSize = 20,
            string? search = null,
            Guid? knowledgeBaseId = null,
            string? modelProvider = null,
            CancellationToken cancellationToken = default);


        Task<IReadOnlyList<ChatSessionSummaryDto>> GetSessionsForUserAsync(
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default);

        Task SoftDeleteSessionAsync(
            Guid sessionId,
            int organizationId,
            string requestedByUserId,
            CancellationToken cancellationToken = default);

        Task<ChatMessageDto> AddFileAttachmentMessageAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            List<Guid> fileIds,
            string? comment,
            CancellationToken cancellationToken = default);

        Task StreamMessage(
            SendMessageRequest request,
            int organizationId,
            string userId,
            Func<string, Task> onChunk,
            CancellationToken cancellationToken = default);

        Task StreamRagMessage(
            SendMessageRagRequest request,
            int organizationId,
            string userId,
            Func<string, Task> onChunk,
            CancellationToken cancellationToken = default);

        Task StreamReviewerMessage(
            SendMessageReviewerRequest request,
            int organizationId,
            string userId,
            Func<string, Task> onChunk,
            CancellationToken cancellationToken = default);

        Task<PagedResult<ChatSessionSummaryDto>> GetSessionsForUserPagedAsync(
            int organizationId,
            string userId,
            int pageNumber,
            int pageSize,
            string? search,
            Guid? knowledgeBaseId,
            string? modelProvider,
            CancellationToken cancellationToken = default);

        Task<ChatConversationDto> GetFullConversationAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default);

        Task SaveConversationAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<PromptSuggestionDto>> AnalyzePromptAsync(
            int organizationId,
            string userId,
            AnalyzePromptRequest request,
            CancellationToken cancellationToken = default);

        Task<(byte[] Content, string FileName, string ContentType)> DownloadSessionAsDocxAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default);

        Task<PagedResult<ChatConversationSummaryDto>> SearchConversationsAsync(
            string query,
            int organizationId,
            string userId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);
        Task<string> RefineQueryAsync(
            RefineQueryRequest request,
            CancellationToken cancellationToken = default);

    }
}

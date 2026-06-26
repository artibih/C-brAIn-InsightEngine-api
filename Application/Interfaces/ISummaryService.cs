namespace Cbrain.Application.Interfaces
{
    public interface ISummaryService
    {
        /// <summary>
        /// For a given session, checks how many unsummarized messages exist.
        /// If there are at least N (from config), calls the summarizer,
        /// updates ChatSessionSummary and marks messages as summarized.
        /// Also updates the user's global summary.
        /// </summary>
        Task UpdateSessionSummaryIfNeededAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Rebuilds or updates the global UserSummary from all session summaries.
        /// </summary>
        Task UpdateUserSummaryAsync(
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default);
    }
}

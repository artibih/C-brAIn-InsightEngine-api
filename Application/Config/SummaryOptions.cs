namespace Cbrain.Application.Config
{
    public sealed class SummaryOptions
    {
        /// <summary>
        /// How many new messages must accumulate before we call the
        /// summarization backend for a session.
        /// </summary>
        public int MessagesPerBatch { get; set; } = 50;
    }
}

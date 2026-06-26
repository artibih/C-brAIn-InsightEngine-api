using System.ComponentModel.DataAnnotations;

namespace Cbrain.DTOs.Requests
{
    public sealed class SubmitChatMessageFeedbackRequest
    {
        [Range(0, 5, ErrorMessage = "Rating must be between 0 and 5.")]
        public int? Rating { get; set; }

        [MaxLength(2000, ErrorMessage = "Comment must not exceed 2000 characters.")]
        public string? FeedbackComment { get; set; }
    }
}

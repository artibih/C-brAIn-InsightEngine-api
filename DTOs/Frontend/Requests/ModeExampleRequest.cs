namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class ModeExampleRequest
    {
        public Guid FileId { get; set; }              
        public string ExampleType { get; set; } = ""; // "good" | "bad"
        public string? Description { get; set; }
    }

}

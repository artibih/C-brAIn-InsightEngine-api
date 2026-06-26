namespace Cbrain.Application.Config
{
    public sealed class AzureStorageOptions
    {
        public string ConnectionString { get; set; } = default!;
        public string ContainerName { get; set; } = default!;

        public string? ArtifactsUrl { get; set; }
        public string? ArtifactContainer { get; set; }
        public string? ArtifactsConnectionString { get; set; }
    }
}

namespace Cbrain.Config
{
    public sealed class FileStorageOptions
    {
        public string RootPath { get; set; } = default!;
        public long MaxFileSizeBytes { get; set; } = 20 * 1024 * 1024;
        public int MaxFilesPerUpload { get; set; } = 5;
    }
}

namespace ClipSlim.Models;

public sealed class AppSettings
{
    public bool IsEnabled { get; set; } = true;

    public ImageCompressionOptions CompressionOptions { get; set; } = new();
}

namespace ClipSlim.Models;

public sealed class ImageCompressionOptions
{
    public int MaxWidth { get; set; } = 1920;

    public int MaxHeight { get; set; } = 1080;

    public double JpegQuality { get; set; } = 0.82;
}

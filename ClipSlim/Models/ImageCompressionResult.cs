namespace ClipSlim.Models;

public sealed record ImageCompressionResult(
    bool WasCompressed,
    uint OriginalWidth,
    uint OriginalHeight,
    uint OutputWidth,
    uint OutputHeight,
    ulong OriginalBytes,
    ulong OutputBytes);

using System;
using System.Threading.Tasks;
using ClipSlim.Models;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace ClipSlim.Services;

public sealed class ClipboardImageCompressor
{
    public async Task<(IRandomAccessStream Stream, ImageCompressionResult Result)> CompressAsync(
        IRandomAccessStream sourceStream,
        ImageCompressionOptions options)
    {
        var decoder = await BitmapDecoder.CreateAsync(sourceStream);
        var targetSize = CalculateTargetSize(decoder.PixelWidth, decoder.PixelHeight, options);

        var transform = new BitmapTransform
        {
            ScaledWidth = targetSize.Width,
            ScaledHeight = targetSize.Height,
            InterpolationMode = BitmapInterpolationMode.Fant
        };

        var pixelData = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Ignore,
            transform,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.ColorManageToSRgb);

        var outputStream = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, outputStream);
        encoder.SetPixelData(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Ignore,
            targetSize.Width,
            targetSize.Height,
            decoder.DpiX,
            decoder.DpiY,
            pixelData.DetachPixelData());

        await encoder.BitmapProperties.SetPropertiesAsync(new BitmapPropertySet
        {
            ["ImageQuality"] = new BitmapTypedValue(ClampQuality(options.JpegQuality), Windows.Foundation.PropertyType.Single)
        });

        await encoder.FlushAsync();
        outputStream.Seek(0);

        return (outputStream, new ImageCompressionResult(
            WasCompressed: outputStream.Size < sourceStream.Size,
            OriginalWidth: decoder.PixelWidth,
            OriginalHeight: decoder.PixelHeight,
            OutputWidth: targetSize.Width,
            OutputHeight: targetSize.Height,
            OriginalBytes: sourceStream.Size,
            OutputBytes: outputStream.Size));
    }

    private static (uint Width, uint Height) CalculateTargetSize(uint sourceWidth, uint sourceHeight, ImageCompressionOptions options)
    {
        var maxWidth = Math.Max(1, options.MaxWidth);
        var maxHeight = Math.Max(1, options.MaxHeight);
        var widthRatio = maxWidth / (double)sourceWidth;
        var heightRatio = maxHeight / (double)sourceHeight;
        var ratio = Math.Min(1, Math.Min(widthRatio, heightRatio));

        return (
            Math.Max(1, (uint)Math.Round(sourceWidth * ratio)),
            Math.Max(1, (uint)Math.Round(sourceHeight * ratio)));
    }

    private static float ClampQuality(double quality)
    {
        return (float)Math.Clamp(quality, 0.1, 1.0);
    }
}

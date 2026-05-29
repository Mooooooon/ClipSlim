using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using ClipSlim.Models;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Streams;

namespace ClipSlim.Services;

public sealed class ClipboardImageSlimmer
{
    private const int ClipboardRetryCount = 5;
    private const string ProcessedClipboardFormat = "ClipSlim.ProcessedImage";
    private static readonly TimeSpan ClipboardRetryDelay = TimeSpan.FromMilliseconds(120);

    private readonly ClipboardImageCompressor _compressor;
    private bool _ignoreNextClipboardChange;
    private bool _isHandlingClipboardChange;

    public ClipboardImageSlimmer(ClipboardImageCompressor compressor)
    {
        _compressor = compressor;
    }

    public event EventHandler<ImageCompressionResult>? ImageProcessed;

    public event EventHandler<Exception>? ProcessingFailed;

    public bool IsEnabled { get; set; } = true;

    public ImageCompressionOptions Options { get; } = new();

    public async Task ProcessClipboardAsync()
    {
        if (_ignoreNextClipboardChange)
        {
            _ignoreNextClipboardChange = false;
            return;
        }

        if (!IsEnabled || _isHandlingClipboardChange)
        {
            return;
        }

        _isHandlingClipboardChange = true;

        try
        {
            var content = await RetryClipboardOperationAsync(() => Task.FromResult(Clipboard.GetContent()));
            if (!content.Contains(StandardDataFormats.Bitmap))
            {
                return;
            }

            if (content.Contains(ProcessedClipboardFormat))
            {
                return;
            }

            var bitmapReference = await RetryClipboardOperationAsync(() => content.GetBitmapAsync().AsTask());
            var sourceStream = await RetryClipboardOperationAsync(() => bitmapReference.OpenReadAsync().AsTask());
            var memoryStream = new InMemoryRandomAccessStream();
            await RandomAccessStream.CopyAsync(sourceStream, memoryStream);
            memoryStream.Seek(0);

            var (compressedStream, result) = await _compressor.CompressAsync(memoryStream, Options);
            if (result.OutputBytes >= result.OriginalBytes)
            {
                NotifyImageProcessed(result);
                return;
            }

            var package = new DataPackage();
            compressedStream.Seek(0);
            package.SetBitmap(RandomAccessStreamReference.CreateFromStream(compressedStream));
            package.SetData(ProcessedClipboardFormat, "true");
            _ignoreNextClipboardChange = true;
            await RetryClipboardOperationAsync(() =>
            {
                Clipboard.SetContent(package);
                Clipboard.Flush();
                return Task.CompletedTask;
            });

            NotifyImageProcessed(result);
        }
        catch (Exception exception)
        {
            NotifyProcessingFailed(exception);
        }
        finally
        {
            _isHandlingClipboardChange = false;
        }
    }

    private void NotifyImageProcessed(ImageCompressionResult result)
    {
        try
        {
            ImageProcessed?.Invoke(this, result);
        }
        catch (Exception exception)
        {
            NotifyProcessingFailed(exception);
        }
    }

    private void NotifyProcessingFailed(Exception exception)
    {
        try
        {
            ProcessingFailed?.Invoke(this, exception);
        }
        catch
        {
            // UI subscribers should not be able to terminate clipboard monitoring.
        }
    }

    private static async Task RetryClipboardOperationAsync(Func<Task> operation)
    {
        await RetryClipboardOperationAsync(async () =>
        {
            await operation();
            return true;
        });
    }

    private static async Task<T> RetryClipboardOperationAsync<T>(Func<Task<T>> operation)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (COMException) when (attempt < ClipboardRetryCount)
            {
                await Task.Delay(ClipboardRetryDelay);
            }
        }
    }
}

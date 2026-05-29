using System;
using System.Runtime.InteropServices;
using ClipSlim.Models;
using ClipSlim.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using WinRT.Interop;

namespace ClipSlim
{
    public sealed partial class MainWindow : Window
    {
        private readonly ClipboardImageSlimmer _clipboardImageSlimmer;
        private readonly ClipboardWindowMessageListener _clipboardListener;
        private readonly AppSettingsStore _settingsStore;

        public MainWindow()
        {
            InitializeComponent();

            _settingsStore = new AppSettingsStore();
            var settings = _settingsStore.Load();
            ApplySettingsToControls(settings);

            _clipboardImageSlimmer = new ClipboardImageSlimmer(new ClipboardImageCompressor());
            ApplySettingsToSlimmer(settings);
            _clipboardImageSlimmer.ImageProcessed += OnImageProcessed;
            _clipboardImageSlimmer.ProcessingFailed += OnProcessingFailed;

            var windowHandle = WindowNative.GetWindowHandle(this);
            _clipboardListener = new ClipboardWindowMessageListener(windowHandle);
            _clipboardListener.ClipboardChanged += OnClipboardChanged;
            _clipboardListener.Start();
            Closed += OnClosed;
        }

        private void OnEnabledChanged(object sender, RoutedEventArgs e)
        {
            if (_clipboardImageSlimmer is null)
            {
                return;
            }

            _clipboardImageSlimmer.IsEnabled = EnabledToggle.IsOn;
            StatusText.Text = EnabledToggle.IsOn ? "正在监听剪贴板图片" : "已暂停";
            SaveSettings();
        }

        private void OnNumberBoxSettingsChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            UpdateCompressionOptions();
        }

        private void OnQualityChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            UpdateCompressionOptions();
        }

        private void UpdateCompressionOptions()
        {
            if (_clipboardImageSlimmer is null)
            {
                return;
            }

            _clipboardImageSlimmer.Options.MaxWidth = (int)MaxWidthBox.Value;
            _clipboardImageSlimmer.Options.MaxHeight = (int)MaxHeightBox.Value;
            _clipboardImageSlimmer.Options.JpegQuality = QualitySlider.Value / 100;
            QualityValueText.Text = $"{QualitySlider.Value:0}%";
            SaveSettings();
        }

        private void ApplySettingsToControls(AppSettings settings)
        {
            MaxWidthBox.Value = settings.CompressionOptions.MaxWidth;
            MaxHeightBox.Value = settings.CompressionOptions.MaxHeight;
            QualitySlider.Value = settings.CompressionOptions.JpegQuality * 100;
            QualityValueText.Text = $"{QualitySlider.Value:0}%";
            EnabledToggle.IsOn = settings.IsEnabled;
            StatusText.Text = settings.IsEnabled ? "正在监听剪贴板图片" : "已暂停";
        }

        private void ApplySettingsToSlimmer(AppSettings settings)
        {
            _clipboardImageSlimmer.IsEnabled = settings.IsEnabled;
            _clipboardImageSlimmer.Options.MaxWidth = settings.CompressionOptions.MaxWidth;
            _clipboardImageSlimmer.Options.MaxHeight = settings.CompressionOptions.MaxHeight;
            _clipboardImageSlimmer.Options.JpegQuality = settings.CompressionOptions.JpegQuality;
        }

        private void SaveSettings()
        {
            _settingsStore.Save(new AppSettings
            {
                IsEnabled = EnabledToggle.IsOn,
                CompressionOptions = new ImageCompressionOptions
                {
                    MaxWidth = (int)MaxWidthBox.Value,
                    MaxHeight = (int)MaxHeightBox.Value,
                    JpegQuality = QualitySlider.Value / 100
                }
            });
        }

        private void OnImageProcessed(object? sender, ImageCompressionResult result)
        {
            if (!DispatcherQueue.HasThreadAccess)
            {
                DispatcherQueue.TryEnqueue(() => OnImageProcessed(sender, result));
                return;
            }

            var savedBytes = result.OriginalBytes > result.OutputBytes
                ? result.OriginalBytes - result.OutputBytes
                : 0;

            StatusText.Text = result.WasCompressed
                ? "已压缩并写回剪贴板"
                : "压缩结果未变小，已保持原图";
            SizeText.Text = $"{FormatBytes(result.OriginalBytes)} -> {FormatBytes(result.OutputBytes)}";
            DimensionText.Text = $"{result.OriginalWidth} x {result.OriginalHeight} -> {result.OutputWidth} x {result.OutputHeight}";
            SavedText.Text = savedBytes > 0 ? $"节省 {FormatBytes(savedBytes)}" : "未节省空间";
        }

        private void OnProcessingFailed(object? sender, Exception exception)
        {
            if (!DispatcherQueue.HasThreadAccess)
            {
                DispatcherQueue.TryEnqueue(() => OnProcessingFailed(sender, exception));
                return;
            }

            StatusText.Text = "处理失败";
            SizeText.Text = $"{exception.GetType().Name} {FormatHResult(exception)}: {exception.Message}";
            DimensionText.Text = string.Empty;
            SavedText.Text = string.Empty;
        }

        private async void OnClipboardChanged(object? sender, EventArgs e)
        {
            await _clipboardImageSlimmer.ProcessClipboardAsync();
        }

        private void OnClosed(object sender, WindowEventArgs args)
        {
            _clipboardListener.Dispose();
        }

        private static string FormatBytes(ulong bytes)
        {
            string[] units = ["B", "KB", "MB", "GB"];
            var value = (double)bytes;
            var unitIndex = 0;

            while (value >= 1024 && unitIndex < units.Length - 1)
            {
                value /= 1024;
                unitIndex++;
            }

            return $"{value:0.##} {units[unitIndex]}";
        }

        private static string FormatHResult(Exception exception)
        {
            var hresult = exception is COMException comException
                ? comException.HResult
                : exception.HResult;

            return $"0x{hresult:X8}";
        }
    }
}

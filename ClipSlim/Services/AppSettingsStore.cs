using System;
using System.IO;
using System.Text.Json;
using ClipSlim.Models;

namespace ClipSlim.Services;

public sealed class AppSettingsStore
{
    private const int MinimumDimension = 1;
    private const int MaximumDimension = 12000;
    private const double MinimumJpegQuality = 0.1;
    private const double MaximumJpegQuality = 1.0;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _settingsPath;

    public AppSettingsStore()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ClipSlim",
            "settings.json"))
    {
    }

    public AppSettingsStore(string settingsPath)
    {
        _settingsPath = settingsPath;
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsPath))
            {
                return new AppSettings();
            }

            var json = File.ReadAllText(_settingsPath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);

            return Normalize(settings);
        }
        catch (Exception exception)
        {
            CrashLogService.Write(exception);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            var directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(Normalize(settings), JsonOptions);
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception exception)
        {
            CrashLogService.Write(exception);
        }
    }

    private static AppSettings Normalize(AppSettings? settings)
    {
        settings ??= new AppSettings();
        settings.CompressionOptions ??= new ImageCompressionOptions();

        settings.CompressionOptions.MaxWidth = Math.Clamp(
            settings.CompressionOptions.MaxWidth,
            MinimumDimension,
            MaximumDimension);
        settings.CompressionOptions.MaxHeight = Math.Clamp(
            settings.CompressionOptions.MaxHeight,
            MinimumDimension,
            MaximumDimension);
        settings.CompressionOptions.JpegQuality = Math.Clamp(
            settings.CompressionOptions.JpegQuality,
            MinimumJpegQuality,
            MaximumJpegQuality);

        return settings;
    }
}

using System;
using System.IO;
using System.Runtime.InteropServices;

namespace ClipSlim.Services;

public static class CrashLogService
{
    private static readonly string LogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ClipSlim",
        "Logs");

    public static void Write(Exception exception)
    {
        Directory.CreateDirectory(LogDirectory);

        var logPath = Path.Combine(LogDirectory, "crash.log");
        var hresult = exception is COMException comException
            ? $"0x{comException.HResult:X8}"
            : $"0x{exception.HResult:X8}";

        File.AppendAllText(
            logPath,
            $"""
            [{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}]
            Type: {exception.GetType().FullName}
            HRESULT: {hresult}
            Message: {exception.Message}
            Stack:
            {exception}

            """);
    }
}

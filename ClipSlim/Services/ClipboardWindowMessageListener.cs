using System;
using System.Runtime.InteropServices;

namespace ClipSlim.Services;

public sealed class ClipboardWindowMessageListener : IDisposable
{
    private const int WmClipboardUpdate = 0x031D;
    private const int WmDestroy = 0x0002;
    private const nuint SubclassId = 1;

    private readonly IntPtr _windowHandle;
    private readonly SubclassProcedure _subclassProcedure;
    private bool _isListening;

    public ClipboardWindowMessageListener(IntPtr windowHandle)
    {
        _windowHandle = windowHandle;
        _subclassProcedure = OnWindowMessage;
    }

    public event EventHandler? ClipboardChanged;

    public void Start()
    {
        if (_isListening)
        {
            return;
        }

        if (!SetWindowSubclass(_windowHandle, _subclassProcedure, SubclassId, UIntPtr.Zero))
        {
            throw new InvalidOperationException("无法注册窗口消息监听器。");
        }

        if (!AddClipboardFormatListener(_windowHandle))
        {
            RemoveWindowSubclass(_windowHandle, _subclassProcedure, SubclassId);
            throw new InvalidOperationException("无法注册剪贴板监听器。");
        }

        _isListening = true;
    }

    public void Stop()
    {
        if (!_isListening)
        {
            return;
        }

        RemoveClipboardFormatListener(_windowHandle);
        RemoveWindowSubclass(_windowHandle, _subclassProcedure, SubclassId);
        _isListening = false;
    }

    public void Dispose()
    {
        Stop();
    }

    private IntPtr OnWindowMessage(IntPtr hwnd, uint message, UIntPtr wParam, IntPtr lParam, UIntPtr subclassId, UIntPtr referenceData)
    {
        if (message == WmClipboardUpdate)
        {
            ClipboardChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (message == WmDestroy)
        {
            Stop();
        }

        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    private delegate IntPtr SubclassProcedure(
        IntPtr hwnd,
        uint message,
        UIntPtr wParam,
        IntPtr lParam,
        UIntPtr subclassId,
        UIntPtr referenceData);

    [DllImport("comctl32.dll", SetLastError = true)]
    private static extern bool SetWindowSubclass(
        IntPtr hwnd,
        SubclassProcedure subclassProcedure,
        nuint subclassId,
        UIntPtr referenceData);

    [DllImport("comctl32.dll", SetLastError = true)]
    private static extern bool RemoveWindowSubclass(
        IntPtr hwnd,
        SubclassProcedure subclassProcedure,
        nuint subclassId);

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(
        IntPtr hwnd,
        uint message,
        UIntPtr wParam,
        IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
}

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using KeyPulse.Core.Engine;
using KeyPulse.Core.Models;

namespace KeyPulse.Windows;

public sealed class InputHookService : IDisposable
{
    private readonly Channel<RawInputEvent> _channel = Channel.CreateUnbounded<RawInputEvent>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });

    private readonly CancellationTokenSource _cts = new();
    private Thread? _hookThread;
    private uint _hookThreadId;
    private IntPtr _keyboardHookId = IntPtr.Zero;
    private IntPtr _mouseHookId = IntPtr.Zero;

    // Keep delegates rooted to prevent GC collection while native hooks are active
    private HookProc? _keyboardProc;
    private HookProc? _mouseProc;
    private Task? _consumerTask;
    private bool _disposed;

    public event Action<RawInputEvent>? InputReceived;
    public bool AutoPauseOnPasswordApps { get; set; } = true;

    private volatile HashSet<string> _privateApps = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Process names (e.g. "KeePassXC.exe") whose keystrokes are never forwarded.</summary>
    public void SetPrivateApps(IEnumerable<string> processNames)
    {
        _privateApps = new HashSet<string>(
            processNames.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()),
            StringComparer.OrdinalIgnoreCase);
    }

    public void Start()
    {
        if (_hookThread is not null) return;

        _consumerTask = Task.Run(ConsumeLoopAsync);
        _hookThread = new Thread(HookThreadEntry)
        {
            IsBackground = true,
            Name = "KeyPulse.Win32InputHooks",
            Priority = ThreadPriority.Highest
        };
        _hookThread.SetApartmentState(ApartmentState.STA);
        _hookThread.Start();
    }

    private async Task ConsumeLoopAsync()
    {
        try
        {
            await foreach (var ev in _channel.Reader.ReadAllAsync(_cts.Token))
            {
                InputReceived?.Invoke(ev);
            }
        }
        catch (OperationCanceledException)
        {
            // normal shutdown
        }
    }

    private void HookThreadEntry()
    {
        _hookThreadId = GetCurrentThreadId();
        _keyboardProc = KeyboardHookCallback;
        _mouseProc = MouseHookCallback;

        var hMod = GetModuleHandle(Process.GetCurrentProcess().MainModule?.ModuleName);
        _keyboardHookId = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, hMod, 0);
        _mouseHookId = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);

        while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        if (_keyboardHookId != IntPtr.Zero) UnhookWindowsHookEx(_keyboardHookId);
        if (_mouseHookId != IntPtr.Zero) UnhookWindowsHookEx(_mouseHookId);
        _keyboardHookId = IntPtr.Zero;
        _mouseHookId = IntPtr.Zero;
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var msg = wParam.ToInt32();
            if (msg is WM_KEYDOWN or WM_SYSKEYDOWN or WM_KEYUP or WM_SYSKEYUP)
            {
                var hookStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                var isDown = msg is WM_KEYDOWN or WM_SYSKEYDOWN;
                var isExtended = (hookStruct.flags & LLKHF_EXTENDED) != 0;
                var keyCode = KeyMapRegistry.FromWindowsVirtualKey((int)hookStruct.vkCode, isExtended);

                if (keyCode != KeyCode.Unknown)
                {
                    var procName = isDown ? DisplayMonitorService.GetForegroundProcessName() : string.Empty;
                    if (!AutoPauseOnPasswordApps || !isDown || !IsPrivateInput(procName))
                    {
                        _channel.Writer.TryWrite(new RawInputEvent(
                            isDown ? InputEventKind.KeyDown : InputEventKind.KeyUp,
                            keyCode,
                            ActiveProcessName: procName));
                    }
                }
            }
        }
        return CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var msg = wParam.ToInt32();
            var m = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

            switch (msg)
            {
                case WM_MOUSEMOVE:
                    _channel.Writer.TryWrite(new RawInputEvent(InputEventKind.MouseMove, MouseX: m.pt.x, MouseY: m.pt.y));
                    break;
                case WM_LBUTTONDOWN:
                    EmitMouseButton(InputEventKind.MouseButtonDown, KeyCode.MouseLeft, m.pt.x, m.pt.y);
                    break;
                case WM_LBUTTONUP:
                    EmitMouseButton(InputEventKind.MouseButtonUp, KeyCode.MouseLeft, m.pt.x, m.pt.y);
                    break;
                case WM_RBUTTONDOWN:
                    EmitMouseButton(InputEventKind.MouseButtonDown, KeyCode.MouseRight, m.pt.x, m.pt.y);
                    break;
                case WM_RBUTTONUP:
                    EmitMouseButton(InputEventKind.MouseButtonUp, KeyCode.MouseRight, m.pt.x, m.pt.y);
                    break;
                case WM_MBUTTONDOWN:
                    EmitMouseButton(InputEventKind.MouseButtonDown, KeyCode.MouseMiddle, m.pt.x, m.pt.y);
                    break;
                case WM_MBUTTONUP:
                    EmitMouseButton(InputEventKind.MouseButtonUp, KeyCode.MouseMiddle, m.pt.x, m.pt.y);
                    break;
                case WM_XBUTTONDOWN:
                    EmitMouseButton(InputEventKind.MouseButtonDown, GetXButton(m.mouseData), m.pt.x, m.pt.y);
                    break;
                case WM_XBUTTONUP:
                    EmitMouseButton(InputEventKind.MouseButtonUp, GetXButton(m.mouseData), m.pt.x, m.pt.y);
                    break;
                case WM_MOUSEWHEEL:
                {
                    var wheelDelta = (short)((m.mouseData >> 16) & 0xFFFF);
                    _channel.Writer.TryWrite(new RawInputEvent(
                        InputEventKind.MouseWheel,
                        MouseX: m.pt.x,
                        MouseY: m.pt.y,
                        WheelDelta: wheelDelta,
                        ActiveProcessName: DisplayMonitorService.GetForegroundProcessName()));
                    break;
                }
            }
        }

        return CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
    }

    private void EmitMouseButton(InputEventKind kind, KeyCode button, int x, int y)
    {
        var proc = kind == InputEventKind.MouseButtonDown ? DisplayMonitorService.GetForegroundProcessName() : string.Empty;
        _channel.Writer.TryWrite(new RawInputEvent(kind, button, x, y, ActiveProcessName: proc));
    }

    private static KeyCode GetXButton(uint mouseData)
    {
        var xbtn = (mouseData >> 16) & 0xFFFF;
        return xbtn == 1 ? KeyCode.MouseBack : KeyCode.MouseForward;
    }

    /// <summary>
    /// True when the key being typed should stay private: a Windows credential, UAC or lock
    /// prompt, an app on the user's private list (password managers by default), or any classic
    /// Windows password box that has keyboard focus.
    /// </summary>
    private bool IsPrivateInput(string processName)
    {
        if (!string.IsNullOrWhiteSpace(processName))
        {
            if (processName.Equals("CredentialUIBroker.exe", StringComparison.OrdinalIgnoreCase)
                || processName.Equals("Consent.exe", StringComparison.OrdinalIgnoreCase)
                || processName.Equals("LockApp.exe", StringComparison.OrdinalIgnoreCase)
                || processName.Equals("LogonUI.exe", StringComparison.OrdinalIgnoreCase)
                || _privateApps.Contains(processName))
            {
                return true;
            }
        }

        return IsFocusedControlPasswordBox();
    }

    /// <summary>
    /// Checks the focused control of the foreground window for the Win32 ES_PASSWORD style.
    /// Two cheap system calls, so it is safe inside the low-level hook.
    /// </summary>
    private static bool IsFocusedControlPasswordBox()
    {
        try
        {
            var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
            if (!GetGUIThreadInfo(0, ref info) || info.hwndFocus == IntPtr.Zero) return false;
            var style = GetWindowLongPtr(info.hwndFocus, GWL_STYLE).ToInt64();
            return (style & ES_PASSWORD) != 0 && IsEditControl(info.hwndFocus);
        }
        catch
        {
            return false;
        }
    }

    private static bool IsEditControl(IntPtr hwnd)
    {
        var sb = new System.Text.StringBuilder(64);
        if (GetClassName(hwnd, sb, sb.Capacity) == 0) return false;
        var cls = sb.ToString();
        // "Edit", plus the many toolkits that subclass it ("WindowsForms10.EDIT...", "TEdit", ...).
        return cls.Contains("edit", StringComparison.OrdinalIgnoreCase);
    }

    private const int GWL_STYLE = -16;
    private const long ES_PASSWORD = 0x0020;

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        public int cbSize;
        public uint flags;
        public IntPtr hwndActive;
        public IntPtr hwndFocus;
        public IntPtr hwndCapture;
        public IntPtr hwndMenuOwner;
        public IntPtr hwndMoveSize;
        public IntPtr hwndCaret;
        public RECT rcCaret;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder className, int maxCount);

    public static void MakeWindowClickThroughOverlay(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        var exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        exStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));
    }

    public static void PositionWindowPhysicalPixels(IntPtr hwnd, int x, int y, int width, int height)
    {
        if (hwnd == IntPtr.Zero) return;
        SetWindowPos(hwnd, HWND_TOPMOST, x, y, width, height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }

    public static void MoveWindowPhysicalPixels(IntPtr hwnd, int x, int y)
    {
        if (hwnd == IntPtr.Zero) return;
        SetWindowPos(hwnd, HWND_TOPMOST, x, y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
    }

    /// <summary>
    /// Where the pointer really is, in physical screen pixels. The low-level hook's coordinates are
    /// taken before pointer acceleration and screen-edge clamping, so they drift from the visible
    /// cursor; anything drawn around the pointer must use this instead.
    /// </summary>
    public static bool TryGetCursorPosition(out int x, out int y)
    {
        if (GetCursorPos(out var p))
        {
            x = p.x;
            y = p.y;
            return true;
        }
        x = y = 0;
        return false;
    }

    /// <summary>Centres a window on a physical-pixel point using the window's real on-screen size.</summary>
    public static void CenterWindowOnPhysicalPoint(IntPtr hwnd, int x, int y)
    {
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var r)) return;
        var w = r.right - r.left;
        var h = r.bottom - r.top;
        SetWindowPos(hwnd, HWND_TOPMOST, x - w / 2, y - h / 2, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT p);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out RECT r);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left, top, right, bottom; }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cts.Cancel();
        _channel.Writer.TryComplete();

        if (_hookThreadId != 0)
        {
            PostThreadMessage(_hookThreadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        }

        _hookThread?.Join(800);
        _cts.Dispose();
    }

    private const int WH_KEYBOARD_LL = 13;
    private const int WH_MOUSE_LL = 14;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;
    private const int WM_MOUSEMOVE = 0x0200;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONDOWN = 0x0204;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int WM_MBUTTONUP = 0x0208;
    private const int WM_MOUSEWHEEL = 0x020A;
    private const int WM_XBUTTONDOWN = 0x020B;
    private const int WM_XBUTTONUP = 0x020C;
    private const uint WM_QUIT = 0x0012;
    private const uint LLKHF_EXTENDED = 0x01;

    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_TRANSPARENT = 0x00000020L;
    private const long WS_EX_TOOLWINDOW = 0x00000080L;
    private const long WS_EX_TOPMOST = 0x00000008L;
    private const long WS_EX_NOACTIVATE = 0x08000000L;

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int x, y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage([In] ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage([In] ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint idThread, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
}

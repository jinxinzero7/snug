using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Snug.Platform;

/// <summary>
/// Глобальное сочетание через <c>RegisterHotKey</c>.
///
/// Windows доставляет нажатие сообщением в окно, поэтому здесь заводится
/// собственное невидимое окно: перехватывать клавиатуру целиком (низкоуровневым
/// хуком) приложению для заметок незачем, да и выглядит это как клавиатурный шпион.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsHotkeys : IHotkeys
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 1;

    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;

    /// <summary>Зажатая клавиша не должна сыпать повторами.</summary>
    private const uint ModNoRepeat = 0x4000;

    /// <summary>
    /// Ctrl+Shift+N — «note». Голый Ctrl+Shift переключает раскладку, но
    /// переключение срабатывает только когда между нажатием и отпусканием
    /// модификаторов ничего не нажали, поэтому с буквой оно не мешает.
    /// Ctrl+Alt отпадает: на многих раскладках это AltGr, и такое сочетание
    /// печатается вместо того, чтобы вызывать шторку.
    /// </summary>
    private const uint VkN = 0x4E;

    /// <summary>Окно только для сообщений: без экрана, без панели задач.</summary>
    private static readonly IntPtr MessageOnly = new(-3);

    private const string ClassName = "SnugHotkeyWindow";

    // Делегат держим полем: Windows хранит на него голый указатель,
    // и сборщик мусора о такой ссылке не знает.
    private readonly WndProc _proc;

    private IntPtr _window;
    private ushort _class;
    private Action? _pressed;
    private bool _taken;

    public WindowsHotkeys() => _proc = OnMessage;

    public string Combination => "Ctrl+Shift+N";

    public bool Register(Action pressed)
    {
        _pressed = pressed;

        var instance = GetModuleHandle(null);

        var description = new WndClassEx
        {
            cbSize = (uint)Marshal.SizeOf<WndClassEx>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_proc),
            hInstance = instance,
            lpszClassName = ClassName
        };

        _class = RegisterClassEx(ref description);
        if (_class == 0)
            return false;

        _window = CreateWindowEx(0, ClassName, null, 0, 0, 0, 0, 0, MessageOnly, IntPtr.Zero, instance, IntPtr.Zero);
        if (_window == IntPtr.Zero)
            return false;

        _taken = RegisterHotKey(_window, HotkeyId, ModControl | ModShift | ModNoRepeat, VkN);
        return _taken;
    }

    private IntPtr OnMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam)
    {
        // Сообщение приходит в том же потоке, что и вся остальная разметка,
        // поэтому окно можно показывать прямо отсюда.
        if (message == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            _pressed?.Invoke();
            return IntPtr.Zero;
        }

        return DefWindowProc(window, message, wParam, lParam);
    }

    public void Dispose()
    {
        if (_taken)
        {
            UnregisterHotKey(_window, HotkeyId);
            _taken = false;
        }

        if (_window != IntPtr.Zero)
        {
            DestroyWindow(_window);
            _window = IntPtr.Zero;
        }

        if (_class != 0)
        {
            UnregisterClass(ClassName, GetModuleHandle(null));
            _class = 0;
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr WndProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WndClassEx
    {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        [MarshalAs(UnmanagedType.LPWStr)] public string? lpszMenuName;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpszClassName;
        public IntPtr hIconSm;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassEx(ref WndClassEx description);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool UnregisterClass(string className, IntPtr instance);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(
        uint exStyle, string className, string? windowName, uint style,
        int x, int y, int width, int height,
        IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr DefWindowProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyWindow(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? name);
}

using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace DirectorySnapshot.App.Services;

public class GlobalHotkeyService : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int MOD_CONTROL = 0x0002;
    private const int MOD_ALT = 0x0001;
    private const int MOD_SHIFT = 0x0004;

    private readonly Dictionary<int, Action> _hotkeyActions = new();
    private readonly Dictionary<int, (ModifierKeys modifiers, Key key)> _hotkeyRegistrations = new();
    private readonly Dictionary<int, string> _hotkeyDescriptions = new();
    private HwndSource? _source;
    private IntPtr _windowHandle;
    private bool _hotkeysEnabled = true;

    public Dictionary<string, bool> HotkeyStatus { get; } = new();

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public void Initialize(Window window)
    {
        var helper = new WindowInteropHelper(window);
        _windowHandle = helper.Handle;

        if (_windowHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Cannot get window handle");
        }

        _source = HwndSource.FromHwnd(_windowHandle);
        _source?.AddHook(WndProc);
    }

    public bool RegisterHotkey(int id, ModifierKeys modifiers, Key key, Action action, string description = "")
    {
        uint mod = 0;
        if (modifiers.HasFlag(ModifierKeys.Control)) mod |= MOD_CONTROL;
        if (modifiers.HasFlag(ModifierKeys.Alt)) mod |= MOD_ALT;
        if (modifiers.HasFlag(ModifierKeys.Shift)) mod |= MOD_SHIFT;

        var vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        var hotkeyString = FormatHotkeyString(modifiers, key);

        bool success = RegisterHotKey(_windowHandle, id, mod, vk);

        if (success)
        {
            _hotkeyActions[id] = action;
            _hotkeyRegistrations[id] = (modifiers, key);
            _hotkeyDescriptions[id] = description;
            HotkeyStatus[hotkeyString] = true;
        }
        else
        {
            HotkeyStatus[hotkeyString] = false;
            System.Diagnostics.Debug.WriteLine($"[HOTKEY] 注册失败: {hotkeyString} - {description}");
        }

        return success;
    }

    private static string FormatHotkeyString(ModifierKeys modifiers, Key key)
    {
        var parts = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        parts.Add(key.ToString());
        return string.Join("+", parts);
    }

    public void UnregisterHotkey(int id)
    {
        if (_hotkeyRegistrations.TryGetValue(id, out var registration))
        {
            var hotkeyString = FormatHotkeyString(registration.modifiers, registration.key);
            HotkeyStatus.Remove(hotkeyString);
        }

        UnregisterHotKey(_windowHandle, id);
        _hotkeyActions.Remove(id);
        _hotkeyRegistrations.Remove(id);
        _hotkeyDescriptions.Remove(id);
    }

    /// <summary>
    /// 测试热键是否可以注册（不实际注册）
    /// </summary>
    public bool TestHotkey(ModifierKeys modifiers, Key key)
    {
        uint mod = 0;
        if (modifiers.HasFlag(ModifierKeys.Control)) mod |= MOD_CONTROL;
        if (modifiers.HasFlag(ModifierKeys.Alt)) mod |= MOD_ALT;
        if (modifiers.HasFlag(ModifierKeys.Shift)) mod |= MOD_SHIFT;

        var vk = (uint)KeyInterop.VirtualKeyFromKey(key);

        // 使用临时ID测试
        int testId = 9999;
        bool success = RegisterHotKey(_windowHandle, testId, mod, vk);

        if (success)
        {
            // 立即取消注册
            UnregisterHotKey(_windowHandle, testId);
        }

        return success;
    }

    /// <summary>
    /// 获取所有注册失败的热键
    /// </summary>
    public List<(string hotkey, string description)> GetFailedHotkeys()
    {
        var failed = new List<(string, string)>();

        foreach (var (id, (modifiers, key)) in _hotkeyRegistrations)
        {
            var hotkeyString = FormatHotkeyString(modifiers, key);
            if (HotkeyStatus.TryGetValue(hotkeyString, out bool status) && !status)
            {
                var description = _hotkeyDescriptions.TryGetValue(id, out var desc) ? desc : "";
                failed.Add((hotkeyString, description));
            }
        }

        return failed;
    }

    public void DisableAllHotkeys()
    {
        _hotkeysEnabled = false;
        foreach (var id in _hotkeyActions.Keys.ToList())
        {
            UnregisterHotKey(_windowHandle, id);
        }
    }

    public void EnableAllHotkeys()
    {
        _hotkeysEnabled = true;
        foreach (var (id, (modifiers, key)) in _hotkeyRegistrations)
        {
            uint mod = 0;
            if (modifiers.HasFlag(ModifierKeys.Control)) mod |= MOD_CONTROL;
            if (modifiers.HasFlag(ModifierKeys.Alt)) mod |= MOD_ALT;
            if (modifiers.HasFlag(ModifierKeys.Shift)) mod |= MOD_SHIFT;

            var vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            RegisterHotKey(_windowHandle, id, mod, vk);
        }
    }

    public static (ModifierKeys modifiers, Key key)? ParseHotkeyString(string hotkeyString)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(hotkeyString))
                return null;

            var parts = hotkeyString.Split('+');
            if (parts.Length == 0)
                return null;

            ModifierKeys modifiers = ModifierKeys.None;
            Key key = Key.None;

            foreach (var part in parts)
            {
                var trimmedPart = part.Trim();
                switch (trimmedPart.ToLower())
                {
                    case "ctrl":
                    case "control":
                        modifiers |= ModifierKeys.Control;
                        break;
                    case "alt":
                        modifiers |= ModifierKeys.Alt;
                        break;
                    case "shift":
                        modifiers |= ModifierKeys.Shift;
                        break;
                    default:
                        // 尝试解析为按键
                        if (Enum.TryParse<Key>(trimmedPart, true, out Key parsedKey))
                        {
                            key = parsedKey;
                        }
                        break;
                }
            }

            return key != Key.None ? (modifiers, key) : null;
        }
        catch
        {
            return null;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            var id = wParam.ToInt32();

            // 获取热键描述信息
            var description = _hotkeyDescriptions.TryGetValue(id, out var desc) ? desc : "未知";
            var registration = _hotkeyRegistrations.TryGetValue(id, out var reg) ?
                FormatHotkeyString(reg.modifiers, reg.key) : "未知";

            DiagnosticLogger.Log($"收到热键消息 - ID: {id}, 热键: {registration}, 描述: {description}");

            if (_hotkeyActions.TryGetValue(id, out var action))
            {
                DiagnosticLogger.Log($"执行热键动作 - {description}");
                action.Invoke();
                handled = true;
            }
            else
            {
                DiagnosticLogger.Log($"未找到热键动作 - ID: {id}");
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (var id in _hotkeyActions.Keys.ToList())
        {
            UnregisterHotkey(id);
        }

        _source?.RemoveHook(WndProc);
        _source?.Dispose();
    }
}
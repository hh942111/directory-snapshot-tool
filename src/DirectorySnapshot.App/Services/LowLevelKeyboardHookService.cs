using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace DirectorySnapshot.App.Services;

/// <summary>
/// 低级键盘钩子服务 - 支持游戏模式
/// 使用 SetWindowsHookEx(WH_KEYBOARD_LL) 实现系统级键盘拦截
/// </summary>
public class LowLevelKeyboardHookService : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    private LowLevelKeyboardProc? _proc;
    private IntPtr _hookId = IntPtr.Zero;

    // 热键定义：(Modifiers, Key) -> Action
    private readonly Dictionary<(ModifierKeys modifiers, Key key), (Action action, string description)> _hotkeys = new();

    // 当前按下的修饰键状态
    private ModifierKeys _currentModifiers = ModifierKeys.None;

    // 热键状态记录
    public Dictionary<string, bool> HotkeyStatus { get; } = new();

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    public void Initialize()
    {
        if (_hookId != IntPtr.Zero)
        {
            Debug.WriteLine("[KEYBOARD HOOK] Already initialized");
            return;
        }

        _proc = HookCallback;
        using (var curProcess = Process.GetCurrentProcess())
        using (var curModule = curProcess.MainModule)
        {
            if (curModule != null)
            {
                _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);

                if (_hookId == IntPtr.Zero)
                {
                    Debug.WriteLine("[KEYBOARD HOOK] Failed to set hook");
                }
                else
                {
                    Debug.WriteLine("[KEYBOARD HOOK] Hook installed successfully");
                }
            }
        }
    }

    public bool RegisterHotkey(ModifierKeys modifiers, Key key, Action action, string description = "")
    {
        var hotkeyKey = (modifiers, key);
        var hotkeyString = FormatHotkeyString(modifiers, key);

        if (_hotkeys.ContainsKey(hotkeyKey))
        {
            Debug.WriteLine($"[KEYBOARD HOOK] Hotkey already registered: {hotkeyString}");
            return false;
        }

        _hotkeys[hotkeyKey] = (action, description);
        HotkeyStatus[hotkeyString] = true;
        Debug.WriteLine($"[KEYBOARD HOOK] Registered: {hotkeyString} - {description}");
        return true;
    }

    public void UnregisterHotkey(ModifierKeys modifiers, Key key)
    {
        var hotkeyKey = (modifiers, key);
        var hotkeyString = FormatHotkeyString(modifiers, key);

        if (_hotkeys.Remove(hotkeyKey))
        {
            HotkeyStatus.Remove(hotkeyString);
            Debug.WriteLine($"[KEYBOARD HOOK] Unregistered: {hotkeyString}");
        }
    }

    public void ClearAllHotkeys()
    {
        _hotkeys.Clear();
        HotkeyStatus.Clear();
        Debug.WriteLine("[KEYBOARD HOOK] All hotkeys cleared");
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
        {
            var hookStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            var key = KeyInterop.KeyFromVirtualKey((int)hookStruct.vkCode);

            // 更新修饰键状态
            UpdateModifiers();

            // 检查是否有匹配的热键
            var hotkeyKey = (_currentModifiers, key);
            if (_hotkeys.TryGetValue(hotkeyKey, out var hotkeyInfo))
            {
                var hotkeyString = FormatHotkeyString(_currentModifiers, key);
                Debug.WriteLine($"[KEYBOARD HOOK] Triggered: {hotkeyString}");

                // 在UI线程执行操作
                try
                {
                    hotkeyInfo.action.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[KEYBOARD HOOK] Error executing hotkey: {ex.Message}");
                }

                // 拦截此热键，不传递给其他应用
                return (IntPtr)1;
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private void UpdateModifiers()
    {
        _currentModifiers = ModifierKeys.None;

        // VK_CONTROL = 0x11, VK_MENU = 0x12, VK_SHIFT = 0x10
        if ((GetKeyState(0x11) & 0x8000) != 0) // Ctrl
            _currentModifiers |= ModifierKeys.Control;
        if ((GetKeyState(0x12) & 0x8000) != 0) // Alt
            _currentModifiers |= ModifierKeys.Alt;
        if ((GetKeyState(0x10) & 0x8000) != 0) // Shift
            _currentModifiers |= ModifierKeys.Shift;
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

    public void Dispose()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
            Debug.WriteLine("[KEYBOARD HOOK] Hook uninstalled");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace DirectorySnapshot.App.Services;

/// <summary>
/// 键盘重映射服务 - 使用低级键盘钩子实现按键映射
/// 可以将任意按键映射到其他按键，绕过游戏内部键位限制
/// </summary>
public class KeyboardRemapService : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    private const int KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const int KEYEVENTF_KEYUP = 0x0002;

    // 低级键盘钩子标志：按键是通过软件注入的（模拟的）
    private const uint LLKHF_INJECTED = 0x00000010;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    private LowLevelKeyboardProc? _proc;
    private IntPtr _hookId = IntPtr.Zero;
    private bool _enabled = false;

    // 键位映射表：源键 -> 目标键
    private readonly Dictionary<Key, Key> _keyMappings = new();

    // 跟踪当前按下的物理按键（用于处理按住不放的情况）
    private readonly HashSet<Key> _pressedPhysicalKeys = new();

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
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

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
    private struct INPUT
    {
        public uint type;
        public INPUTUNION u;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUTUNION
    {
        [FieldOffset(0)]
        public MOUSEINPUT mi;
        [FieldOffset(0)]
        public KEYBDINPUT ki;
        [FieldOffset(0)]
        public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    private const uint INPUT_KEYBOARD = 1;

    /// <summary>
    /// 初始化键盘钩子
    /// </summary>
    public void Initialize()
    {
        if (_hookId != IntPtr.Zero)
        {
            Debug.WriteLine("[KEY REMAP] Already initialized");
            return;
        }

        _proc = HookCallback;
        using (var curProcess = System.Diagnostics.Process.GetCurrentProcess())
        using (var curModule = curProcess.MainModule)
        {
            if (curModule != null)
            {
                _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);

                if (_hookId == IntPtr.Zero)
                {
                    Debug.WriteLine("[KEY REMAP] Failed to set hook");
                    DiagnosticLogger.Log("键盘重映射钩子安装失败");
                }
                else
                {
                    Debug.WriteLine("[KEY REMAP] Hook installed successfully");
                    DiagnosticLogger.Log("键盘重映射钩子安装成功");
                }
            }
        }
    }

    /// <summary>
    /// 启用键位映射
    /// </summary>
    public void Enable()
    {
        _enabled = true;
        DiagnosticLogger.Log("键盘重映射已启用");
    }

    /// <summary>
    /// 禁用键位映射
    /// </summary>
    public void Disable()
    {
        _enabled = false;
        _pressedPhysicalKeys.Clear();
        DiagnosticLogger.Log("键盘重映射已禁用");
    }

    /// <summary>
    /// 添加键位映射
    /// </summary>
    /// <param name="sourceKey">源按键</param>
    /// <param name="targetKey">目标按键</param>
    public void AddMapping(Key sourceKey, Key targetKey)
    {
        _keyMappings[sourceKey] = targetKey;
        DiagnosticLogger.Log($"添加键位映射: {sourceKey} -> {targetKey}");
    }

    /// <summary>
    /// 移除键位映射
    /// </summary>
    public void RemoveMapping(Key sourceKey)
    {
        if (_keyMappings.Remove(sourceKey))
        {
            DiagnosticLogger.Log($"移除键位映射: {sourceKey}");
        }
    }

    /// <summary>
    /// 清除所有映射
    /// </summary>
    public void ClearMappings()
    {
        _keyMappings.Clear();
        _pressedPhysicalKeys.Clear();
        DiagnosticLogger.Log("清除所有键位映射");
    }

    /// <summary>
    /// 获取所有映射
    /// </summary>
    public IReadOnlyDictionary<Key, Key> GetMappings() => _keyMappings;

    /// <summary>
    /// 是否已启用
    /// </summary>
    public bool IsEnabled => _enabled;

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && _enabled)
        {
            var hookStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);

            // 忽略模拟的按键（防止循环映射）
            if ((hookStruct.flags & LLKHF_INJECTED) != 0)
            {
                // 这是模拟的按键，不处理，直接传递
                return CallNextHookEx(_hookId, nCode, wParam, lParam);
            }

            var sourceKey = KeyInterop.KeyFromVirtualKey((int)hookStruct.vkCode);

            bool isKeyDown = wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN;
            bool isKeyUp = wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP;

            // 检查是否需要重映射此按键
            if (_keyMappings.TryGetValue(sourceKey, out Key targetKey))
            {
                if (isKeyDown)
                {
                    // 按下事件
                    if (!_pressedPhysicalKeys.Contains(sourceKey))
                    {
                        _pressedPhysicalKeys.Add(sourceKey);
                        SimulateKeyPress(targetKey, true);
                        Debug.WriteLine($"[KEY REMAP] Remapped: {sourceKey} -> {targetKey} (DOWN)");
                    }
                }
                else if (isKeyUp)
                {
                    // 释放事件
                    if (_pressedPhysicalKeys.Contains(sourceKey))
                    {
                        _pressedPhysicalKeys.Remove(sourceKey);
                        SimulateKeyPress(targetKey, false);
                        Debug.WriteLine($"[KEY REMAP] Remapped: {sourceKey} -> {targetKey} (UP)");
                    }
                }

                // 拦截原始按键，不让它继续传播
                return (IntPtr)1;
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    /// <summary>
    /// 模拟按键按下或释放 - 使用 scancode 更接近硬件层面
    /// </summary>
    private void SimulateKeyPress(Key key, bool isDown)
    {
        try
        {
            byte virtualKey = (byte)KeyInterop.VirtualKeyFromKey(key);

            // 将虚拟键码转换为扫描码（更底层，更不容易被游戏检测）
            uint scanCode = MapVirtualKey(virtualKey, 0);

            uint flags = isDown ? 0U : KEYEVENTF_KEYUP;

            // 某些按键（如方向键、Home、End等）需要扩展键标志
            if (IsExtendedKey(key))
            {
                flags |= KEYEVENTF_EXTENDEDKEY;
            }

            // 使用 keybd_event，传入扫描码
            keybd_event(virtualKey, (byte)scanCode, flags, UIntPtr.Zero);

            Debug.WriteLine($"[KEY REMAP] Simulated: {key} (VK={virtualKey}, SC={scanCode}, Down={isDown})");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[KEY REMAP] Error simulating key press: {ex.Message}");
        }
    }

    /// <summary>
    /// 判断是否为扩展键
    /// </summary>
    private bool IsExtendedKey(Key key)
    {
        return key switch
        {
            Key.Up or Key.Down or Key.Left or Key.Right or
            Key.Home or Key.End or Key.PageUp or Key.PageDown or
            Key.Insert or Key.Delete or
            Key.RightAlt or Key.RightCtrl or
            Key.Apps or Key.NumLock => true,
            _ => false
        };
    }

    public void Dispose()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
            _pressedPhysicalKeys.Clear();
            Debug.WriteLine("[KEY REMAP] Hook uninstalled");
            DiagnosticLogger.Log("键盘重映射钩子已卸载");
        }
    }
}

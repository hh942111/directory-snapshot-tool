using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// 输入模拟器 - 使用 SendInput API 实现更底层的键盘和鼠标模拟，可以控制游戏
    /// </summary>
    public class InputSimulator
    {
        private bool _isInputBlocked = false;

        /// <summary>
        /// 鼠标移动后到点击之间的延迟（毫秒）
        /// 默认 100ms，性能较好的电脑可以降低，游戏响应慢的可以提高到 150-200ms
        /// </summary>
        public static int MouseMoveToClickDelay { get; set; } = 100;

        /// <summary>
        /// 鼠标按下和释放之间的延迟（毫秒）
        /// 默认 50ms，一般不需要调整
        /// </summary>
        public static int MouseDownToUpDelay { get; set; } = 50;

        #region Windows API

        [DllImport("user32.dll")]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        private static extern short VkKeyScan(char ch);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        private static extern bool BlockInput(bool fBlockIt);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        // 系统指标常量
        private const int SM_CXSCREEN = 0; // 主屏幕宽度
        private const int SM_CYSCREEN = 1; // 主屏幕高度

        // SendInput 结构体
        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        // 输入类型
        private const uint INPUT_MOUSE = 0;
        private const uint INPUT_KEYBOARD = 1;

        // 鼠标事件标志
        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;

        // 键盘事件标志
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        #endregion

        #region 鼠标操作

        /// <summary>
        /// 解析坐标字符串，支持：
        /// 1. 百分比（如 "50%"）
        /// 2. 小数比例（如 "0.5"，范围 0.0-1.0，最多两位小数）
        /// 3. 像素值（如 "960"）
        /// </summary>
        private int ParseCoordinate(string coord, bool isX)
        {
            coord = coord.Trim();

            if (coord.EndsWith("%"))
            {
                // 百分比坐标（50% 格式）
                var percentStr = coord.Substring(0, coord.Length - 1);
                if (double.TryParse(percentStr, out double percent))
                {
                    var screenSize = isX ? GetSystemMetrics(SM_CXSCREEN) : GetSystemMetrics(SM_CYSCREEN);
                    return (int)(screenSize * percent / 100.0);
                }
                throw new ArgumentException($"无效的百分比坐标: {coord}");
            }
            else if (double.TryParse(coord, out double value))
            {
                if (value < 1.0)
                {
                    // 小数比例坐标（0.0 到 1.0）
                    if (value < 0.0)
                    {
                        throw new ArgumentException($"小数比例坐标必须在 0.0 到 1.0 之间: {coord}");
                    }

                    var screenSize = isX ? GetSystemMetrics(SM_CXSCREEN) : GetSystemMetrics(SM_CYSCREEN);
                    return (int)(screenSize * value);
                }
                else
                {
                    // 像素坐标（>= 1）
                    return (int)value;
                }
            }
            else
            {
                throw new ArgumentException($"无效的坐标值: {coord}");
            }
        }

        /// <summary>
        /// 移动鼠标到指定坐标
        /// </summary>
        public void MoveMouse(int x, int y)
        {
            SetCursorPos(x, y);
        }

        /// <summary>
        /// 移动鼠标到指定坐标（支持百分比）
        /// </summary>
        public void MoveMouse(string x, string y)
        {
            var absX = ParseCoordinate(x, true);
            var absY = ParseCoordinate(y, false);
            SetCursorPos(absX, absY);
        }

        /// <summary>
        /// 鼠标左键点击
        /// </summary>
        /// <param name="x">X坐标</param>
        /// <param name="y">Y坐标</param>
        /// <param name="customDelay">自定义延迟（毫秒），null 则使用默认值</param>
        public void LeftClick(int x, int y, int? customDelay = null)
        {
            int delay = customDelay ?? MouseMoveToClickDelay;

            // 限制延迟范围在 100-500ms
            if (delay < 100) delay = 100;
            if (delay > 500) delay = 500;

            LogService.Debug($"[InputSimulator] 左键点击: ({x}, {y}), 移动延迟={delay}ms{(customDelay.HasValue ? " (自定义)" : " (默认)")}");

            SetCursorPos(x, y);
            Thread.Sleep(delay); // 等待游戏识别鼠标位置

            // 按下左键
            var inputDown = new INPUT
            {
                type = INPUT_MOUSE,
                u = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dx = 0,
                        dy = 0,
                        mouseData = 0,
                        dwFlags = MOUSEEVENTF_LEFTDOWN,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            // 释放左键
            var inputUp = new INPUT
            {
                type = INPUT_MOUSE,
                u = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dx = 0,
                        dy = 0,
                        mouseData = 0,
                        dwFlags = MOUSEEVENTF_LEFTUP,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            SendInput(1, new[] { inputDown }, Marshal.SizeOf(typeof(INPUT)));
            Thread.Sleep(MouseDownToUpDelay); // 按下和释放之间的延迟
            SendInput(1, new[] { inputUp }, Marshal.SizeOf(typeof(INPUT)));
        }

        /// <summary>
        /// 鼠标右键点击
        /// </summary>
        /// <param name="x">X坐标</param>
        /// <param name="y">Y坐标</param>
        /// <param name="customDelay">自定义延迟（毫秒），null 则使用默认值</param>
        public void RightClick(int x, int y, int? customDelay = null)
        {
            int delay = customDelay ?? MouseMoveToClickDelay;

            // 限制延迟范围在 100-500ms
            if (delay < 100) delay = 100;
            if (delay > 500) delay = 500;

            LogService.Debug($"[InputSimulator] 右键点击: ({x}, {y}), 移动延迟={delay}ms{(customDelay.HasValue ? " (自定义)" : " (默认)")}");

            SetCursorPos(x, y);
            Thread.Sleep(delay); // 等待游戏识别鼠标位置

            var inputDown = new INPUT
            {
                type = INPUT_MOUSE,
                u = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dwFlags = MOUSEEVENTF_RIGHTDOWN,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            var inputUp = new INPUT
            {
                type = INPUT_MOUSE,
                u = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dwFlags = MOUSEEVENTF_RIGHTUP,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            SendInput(1, new[] { inputDown }, Marshal.SizeOf(typeof(INPUT)));
            Thread.Sleep(MouseDownToUpDelay); // 按下和释放之间的延迟
            SendInput(1, new[] { inputUp }, Marshal.SizeOf(typeof(INPUT)));
        }

        /// <summary>
        /// 鼠标中键点击
        /// </summary>
        /// <param name="x">X坐标</param>
        /// <param name="y">Y坐标</param>
        /// <param name="customDelay">自定义延迟（毫秒），null 则使用默认值</param>
        public void MiddleClick(int x, int y, int? customDelay = null)
        {
            int delay = customDelay ?? MouseMoveToClickDelay;

            // 限制延迟范围在 100-500ms
            if (delay < 100) delay = 100;
            if (delay > 500) delay = 500;

            LogService.Debug($"[InputSimulator] 中键点击: ({x}, {y}), 移动延迟={delay}ms{(customDelay.HasValue ? " (自定义)" : " (默认)")}");

            SetCursorPos(x, y);
            Thread.Sleep(delay); // 等待游戏识别鼠标位置

            var inputDown = new INPUT
            {
                type = INPUT_MOUSE,
                u = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dwFlags = MOUSEEVENTF_MIDDLEDOWN,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            var inputUp = new INPUT
            {
                type = INPUT_MOUSE,
                u = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dwFlags = MOUSEEVENTF_MIDDLEUP,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            SendInput(1, new[] { inputDown }, Marshal.SizeOf(typeof(INPUT)));
            Thread.Sleep(MouseDownToUpDelay); // 按下和释放之间的延迟
            SendInput(1, new[] { inputUp }, Marshal.SizeOf(typeof(INPUT)));
        }

        /// <summary>
        /// 鼠标左键点击（支持百分比坐标）
        /// </summary>
        public void LeftClick(string x, string y, int? customDelay = null)
        {
            var absX = ParseCoordinate(x, true);
            var absY = ParseCoordinate(y, false);
            LeftClick(absX, absY, customDelay);
        }

        /// <summary>
        /// 鼠标右键点击（支持百分比坐标）
        /// </summary>
        public void RightClick(string x, string y, int? customDelay = null)
        {
            var absX = ParseCoordinate(x, true);
            var absY = ParseCoordinate(y, false);
            RightClick(absX, absY, customDelay);
        }

        /// <summary>
        /// 鼠标中键点击（支持百分比坐标）
        /// </summary>
        public void MiddleClick(string x, string y, int? customDelay = null)
        {
            var absX = ParseCoordinate(x, true);
            var absY = ParseCoordinate(y, false);
            MiddleClick(absX, absY, customDelay);
        }

        #endregion

        #region 键盘操作

        /// <summary>
        /// 按下并释放按键（虚拟键码模式）
        /// 适合游戏场景中的按键操作
        /// </summary>
        public void PressKey(byte virtualKeyCode)
        {
            // 将虚拟键码转换为扫描码
            uint scanCode = MapVirtualKey(virtualKeyCode, 0); // MAPVK_VK_TO_VSC = 0

            LogService.Info($"[InputSimulator] 准备发送按键 (VK模式): VK={virtualKeyCode} (0x{virtualKeyCode:X2}), ScanCode={scanCode} (0x{scanCode:X2})");

            // 判断是否为扩展键（方向键、Home、End等）
            bool isExtendedKey = IsExtendedKey(virtualKeyCode);
            uint extendedFlag = isExtendedKey ? KEYEVENTF_EXTENDEDKEY : 0;

            // 使用虚拟键码+扫描码模式（适合游戏场景）
            var inputDown = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = virtualKeyCode,
                        wScan = (ushort)scanCode,
                        dwFlags = extendedFlag,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            var inputUp = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = virtualKeyCode,
                        wScan = (ushort)scanCode,
                        dwFlags = KEYEVENTF_KEYUP | extendedFlag,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            uint resultDown = SendInput(1, new[] { inputDown }, Marshal.SizeOf(typeof(INPUT)));
            if (resultDown == 1)
            {
                LogService.Info($"[InputSimulator] 按键按下成功 (VK模式): VK={virtualKeyCode}");
            }
            else
            {
                LogService.Error($"[InputSimulator] 按键按下失败 (VK模式): VK={virtualKeyCode}, 返回={resultDown}");
            }

            Thread.Sleep(50); // 按键持续时间50ms

            uint resultUp = SendInput(1, new[] { inputUp }, Marshal.SizeOf(typeof(INPUT)));
            if (resultUp == 1)
            {
                LogService.Info($"[InputSimulator] 按键释放成功 (VK模式): VK={virtualKeyCode}");
            }
            else
            {
                LogService.Error($"[InputSimulator] 按键释放失败 (VK模式): VK={virtualKeyCode}, 返回={resultUp}");
            }
        }

        /// <summary>
        /// 按下并释放按键（双重发送模式）
        /// 适合"按任意键继续"等特殊场景
        /// 先发送VK+扫描码模式，再发送纯扫描码模式，确保最大兼容性
        /// </summary>
        public void PressKeyScanCodeOnly(byte virtualKeyCode)
        {
            // 将虚拟键码转换为扫描码（硬件扫描码）
            uint scanCode = MapVirtualKey(virtualKeyCode, 0); // MAPVK_VK_TO_VSC = 0

            LogService.Info($"[InputSimulator] 准备发送按键 (双重发送模式): VK={virtualKeyCode} (0x{virtualKeyCode:X2}), ScanCode={scanCode} (0x{scanCode:X2})");

            // 判断是否为扩展键（方向键、Home、End等）
            bool isExtendedKey = IsExtendedKey(virtualKeyCode);
            uint extendedFlag = isExtendedKey ? KEYEVENTF_EXTENDEDKEY : 0;

            // 第一遍：VK+扫描码模式（兼容模式）
            var inputDown1 = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = virtualKeyCode,
                        wScan = (ushort)scanCode,
                        dwFlags = extendedFlag,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            var inputUp1 = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = virtualKeyCode,
                        wScan = (ushort)scanCode,
                        dwFlags = KEYEVENTF_KEYUP | extendedFlag,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            uint resultDown1 = SendInput(1, new[] { inputDown1 }, Marshal.SizeOf(typeof(INPUT)));
            if (resultDown1 == 1)
            {
                LogService.Info($"[InputSimulator] 按键按下成功 (兼容模式): VK={virtualKeyCode}");
            }

            Thread.Sleep(50); // 按键持续时间50ms

            uint resultUp1 = SendInput(1, new[] { inputUp1 }, Marshal.SizeOf(typeof(INPUT)));
            if (resultUp1 == 1)
            {
                LogService.Info($"[InputSimulator] 按键释放成功 (兼容模式): VK={virtualKeyCode}");
            }

            // 两种模式之间间隔50ms
            Thread.Sleep(50);

            // 第二遍：纯扫描码模式（wVk=0，仅使用扫描码）
            var inputDown2 = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = 0, // 不使用虚拟键码
                        wScan = (ushort)scanCode,
                        dwFlags = extendedFlag,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            var inputUp2 = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = 0,
                        wScan = (ushort)scanCode,
                        dwFlags = KEYEVENTF_KEYUP | extendedFlag,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            uint resultDown2 = SendInput(1, new[] { inputDown2 }, Marshal.SizeOf(typeof(INPUT)));
            if (resultDown2 == 1)
            {
                LogService.Info($"[InputSimulator] 按键按下成功 (纯扫描码模式): ScanCode={scanCode}");
            }

            Thread.Sleep(50); // 按键持续时间50ms

            uint resultUp2 = SendInput(1, new[] { inputUp2 }, Marshal.SizeOf(typeof(INPUT)));
            if (resultUp2 == 1)
            {
                LogService.Info($"[InputSimulator] 按键释放成功 (纯扫描码模式): ScanCode={scanCode}");
            }
        }

        /// <summary>
        /// 按下按键（不释放）
        /// </summary>
        public void KeyDown(byte virtualKeyCode)
        {
            bool isExtendedKey = IsExtendedKey(virtualKeyCode);
            uint extendedFlag = isExtendedKey ? KEYEVENTF_EXTENDEDKEY : 0;

            var input = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = virtualKeyCode,
                        wScan = 0,
                        dwFlags = extendedFlag, // 按下（扩展键需要标志）
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        /// <summary>
        /// 释放按键
        /// </summary>
        public void KeyUp(byte virtualKeyCode)
        {
            bool isExtendedKey = IsExtendedKey(virtualKeyCode);
            uint extendedFlag = isExtendedKey ? KEYEVENTF_EXTENDEDKEY : 0;

            var input = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = virtualKeyCode,
                        wScan = 0,
                        dwFlags = KEYEVENTF_KEYUP | extendedFlag, // 释放（扩展键需要标志）
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        /// <summary>
        /// 输入文本
        /// </summary>
        public void TypeText(string text)
        {
            foreach (char c in text)
            {
                short vk = VkKeyScan(c);
                byte virtualKey = (byte)(vk & 0xFF);
                byte shiftState = (byte)(vk >> 8);

                // 如果需要 Shift 键
                if ((shiftState & 1) != 0)
                {
                    KeyDown(0x10); // VK_SHIFT
                }

                PressKey(virtualKey);

                if ((shiftState & 1) != 0)
                {
                    KeyUp(0x10);
                }

                Thread.Sleep(10); // 字符间延迟
            }
        }

        /// <summary>
        /// 判断是否为扩展键（需要 KEYEVENTF_EXTENDEDKEY 标志）
        /// </summary>
        private bool IsExtendedKey(byte virtualKeyCode)
        {
            // 扩展键列表：方向键、Home、End、Insert、Delete、PageUp、PageDown
            // 以及一些其他特殊键
            return virtualKeyCode switch
            {
                0x21 => true, // VK_PRIOR (PageUp)
                0x22 => true, // VK_NEXT (PageDown)
                0x23 => true, // VK_END
                0x24 => true, // VK_HOME
                0x25 => true, // VK_LEFT
                0x26 => true, // VK_UP
                0x27 => true, // VK_RIGHT
                0x28 => true, // VK_DOWN
                0x2D => true, // VK_INSERT
                0x2E => true, // VK_DELETE
                0x5B => true, // VK_LWIN
                0x5C => true, // VK_RWIN
                0x5D => true, // VK_APPS
                _ => false
            };
        }

        #endregion

        #region 虚拟键码映射

        /// <summary>
        /// 将按键名称转换为虚拟键码
        /// </summary>
        public static byte GetVirtualKeyCode(string keyName)
        {
            var key = keyName.ToUpper();

            // 常用按键映射
            return key switch
            {
                // 字母键
                "A" => 0x41, "B" => 0x42, "C" => 0x43, "D" => 0x44,
                "E" => 0x45, "F" => 0x46, "G" => 0x47, "H" => 0x48,
                "I" => 0x49, "J" => 0x4A, "K" => 0x4B, "L" => 0x4C,
                "M" => 0x4D, "N" => 0x4E, "O" => 0x4F, "P" => 0x50,
                "Q" => 0x51, "R" => 0x52, "S" => 0x53, "T" => 0x54,
                "U" => 0x55, "V" => 0x56, "W" => 0x57, "X" => 0x58,
                "Y" => 0x59, "Z" => 0x5A,

                // 数字键
                "0" => 0x30, "1" => 0x31, "2" => 0x32, "3" => 0x33,
                "4" => 0x34, "5" => 0x35, "6" => 0x36, "7" => 0x37,
                "8" => 0x38, "9" => 0x39,

                // 功能键
                "F1" => 0x70, "F2" => 0x71, "F3" => 0x72, "F4" => 0x73,
                "F5" => 0x74, "F6" => 0x75, "F7" => 0x76, "F8" => 0x77,
                "F9" => 0x78, "F10" => 0x79, "F11" => 0x7A, "F12" => 0x7B,

                // 特殊键
                "ENTER" => 0x0D, "ESC" => 0x1B, "ESCAPE" => 0x1B,
                "SPACE" => 0x20, "TAB" => 0x09, "BACKSPACE" => 0x08,
                "DELETE" => 0x2E, "INSERT" => 0x2D,
                "HOME" => 0x24, "END" => 0x23,
                "PAGEUP" => 0x21, "PAGEDOWN" => 0x22,
                "UP" => 0x26, "DOWN" => 0x28, "LEFT" => 0x25, "RIGHT" => 0x27,

                // 修饰键
                "SHIFT" => 0x10, "CTRL" => 0x11, "CONTROL" => 0x11,
                "ALT" => 0x12, "WIN" => 0x5B, "WINDOWS" => 0x5B,

                // 小键盘
                "NUMPAD0" => 0x60, "NUMPAD1" => 0x61, "NUMPAD2" => 0x62,
                "NUMPAD3" => 0x63, "NUMPAD4" => 0x64, "NUMPAD5" => 0x65,
                "NUMPAD6" => 0x66, "NUMPAD7" => 0x67, "NUMPAD8" => 0x68,
                "NUMPAD9" => 0x69,

                _ => throw new ArgumentException($"未知的按键: {keyName}")
            };
        }

        #endregion

        #region 输入阻止/恢复

        /// <summary>
        /// 阻止用户的键盘和鼠标输入
        /// 注意：需要管理员权限才能使用，如果失败会静默记录日志但不中断脚本
        /// </summary>
        public void BlockUserInput()
        {
            if (!_isInputBlocked)
            {
                bool result = BlockInput(true);
                if (result)
                {
                    _isInputBlocked = true;
                    LogService.Info("[InputSimulator] 用户输入已阻止");
                }
                else
                {
                    // BlockInput 失败（通常是因为没有管理员权限）
                    // 静默失败，不抛出异常，不中断脚本执行
                    LogService.Warning("[InputSimulator] 阻止用户输入失败，可能需要管理员权限。脚本将继续执行。");
                }
            }
        }

        /// <summary>
        /// 恢复用户的键盘和鼠标输入
        /// 静默处理，不会抛出异常或报错
        /// </summary>
        public void UnblockUserInput()
        {
            if (_isInputBlocked)
            {
                try
                {
                    bool result = BlockInput(false);
                    if (result)
                    {
                        LogService.Info("[InputSimulator] 用户输入已恢复");
                    }
                    else
                    {
                        LogService.Warning("[InputSimulator] 恢复用户输入失败，但将继续处理");
                    }
                }
                catch (Exception ex)
                {
                    // 静默捕获任何异常，确保不会中断脚本
                    LogService.Error("[InputSimulator] 恢复用户输入时发生异常", ex);
                }
                finally
                {
                    // 无论成功与否，都重置状态标志
                    _isInputBlocked = false;
                }
            }
        }

        /// <summary>
        /// 获取当前输入是否被阻止
        /// </summary>
        public bool IsInputBlocked => _isInputBlocked;

        #endregion
    }
}

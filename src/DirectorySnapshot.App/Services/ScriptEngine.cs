using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// 脚本执行引擎 - 解析并执行自动化脚本
    /// </summary>
    public class ScriptEngine
    {
        private readonly InputSimulator _inputSimulator;
        private bool _isCancelled = false;

        // Windows API for window activation
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        public ScriptEngine()
        {
            _inputSimulator = new InputSimulator();
        }

        /// <summary>
        /// 执行脚本
        /// </summary>
        /// <param name="script">脚本内容</param>
        /// <param name="progressCallback">进度回调 (当前行号, 总行数, 当前命令)</param>
        /// <returns>执行结果</returns>
        public async Task<ScriptExecutionResult> ExecuteAsync(string script, Action<int, int, string>? progressCallback = null)
        {
            _isCancelled = false;
            var result = new ScriptExecutionResult { Success = true };

            // 记录脚本开始执行
            LogService.Info("[ScriptEngine] ========== 脚本开始执行 ==========");

            try
            {
                var lines = ParseScript(script);
                var totalLines = lines.Count;

                LogService.Info($"[ScriptEngine] 脚本共 {totalLines} 行命令");

                for (int i = 0; i < lines.Count; i++)
                {
                    if (_isCancelled)
                    {
                        result.Success = false;
                        result.ErrorMessage = "脚本执行已取消";
                        LogService.Warning("[ScriptEngine] 脚本执行已被用户取消");
                        break;
                    }

                    var line = lines[i];
                    progressCallback?.Invoke(i + 1, totalLines, line.OriginalText);

                    try
                    {
                        await ExecuteCommandAsync(line);
                    }
                    catch (Exception ex)
                    {
                        result.Success = false;
                        result.ErrorMessage = $"第 {i + 1} 行执行失败: {ex.Message}";
                        result.ErrorLine = i + 1;
                        LogService.Error($"[ScriptEngine] 第 {i + 1} 行执行失败: {line.OriginalText}", ex);
                        break;
                    }
                }

                // 记录执行结果
                if (result.Success)
                {
                    LogService.Info("[ScriptEngine] 脚本执行成功完成");
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = $"脚本解析失败: {ex.Message}";
                LogService.Error("[ScriptEngine] 脚本解析失败", ex);
            }
            finally
            {
                // 确保无论如何都释放输入阻止（防止用户被锁定）
                _inputSimulator.UnblockUserInput();

                LogService.Info("[ScriptEngine] ========== 脚本执行结束 ==========");
            }

            return result;
        }

        /// <summary>
        /// 取消脚本执行
        /// </summary>
        public void Cancel()
        {
            _isCancelled = true;
        }

        /// <summary>
        /// 解析脚本为命令列表
        /// </summary>
        private List<ScriptCommand> ParseScript(string script)
        {
            var commands = new List<ScriptCommand>();
            var lines = script.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                var trimmed = line.Trim();

                // 跳过空行和注释
                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith("#"))
                    continue;

                var parts = trimmed.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0)
                    continue;

                var command = new ScriptCommand
                {
                    OriginalText = trimmed,
                    Action = parts[0].ToUpper(),
                    Arguments = parts.Skip(1).ToArray()
                };

                commands.Add(command);
            }

            return commands;
        }

        /// <summary>
        /// 执行单个命令
        /// </summary>
        private async Task ExecuteCommandAsync(ScriptCommand command)
        {
            switch (command.Action)
            {
                case "WAIT":
                case "SLEEP":
                    if (command.Arguments.Length < 1)
                        throw new ArgumentException("WAIT 命令需要指定等待时间（毫秒）");
                    var ms = int.Parse(command.Arguments[0]);
                    await Task.Delay(ms);
                    break;

                case "PRESS":
                    if (command.Arguments.Length < 1)
                        throw new ArgumentException("PRESS 命令需要指定按键名称");
                    var keyCode = InputSimulator.GetVirtualKeyCode(command.Arguments[0]);
                    _inputSimulator.PressKey(keyCode);
                    break;

                case "PRESS_SCAN":
                    // 纯扫描码模式，适合"按任意键继续"等特殊场景
                    if (command.Arguments.Length < 1)
                        throw new ArgumentException("PRESS_SCAN 命令需要指定按键名称");
                    var keyCodeScan = InputSimulator.GetVirtualKeyCode(command.Arguments[0]);
                    _inputSimulator.PressKeyScanCodeOnly(keyCodeScan);
                    break;

                case "KEYDOWN":
                    if (command.Arguments.Length < 1)
                        throw new ArgumentException("KEYDOWN 命令需要指定按键名称");
                    var keyDownCode = InputSimulator.GetVirtualKeyCode(command.Arguments[0]);
                    _inputSimulator.KeyDown(keyDownCode);
                    break;

                case "KEYUP":
                    if (command.Arguments.Length < 1)
                        throw new ArgumentException("KEYUP 命令需要指定按键名称");
                    var keyUpCode = InputSimulator.GetVirtualKeyCode(command.Arguments[0]);
                    _inputSimulator.KeyUp(keyUpCode);
                    break;

                case "CLICK":
                case "LCLICK":
                    if (command.Arguments.Length < 2)
                        throw new ArgumentException("CLICK 命令需要指定 X Y 坐标（支持百分比，如：50% 50%）");
                    // 解析可选的延迟参数
                    int? leftDelay = command.Arguments.Length >= 3 ? ParseDelayParameter(command.Arguments[2]) : null;
                    _inputSimulator.LeftClick(command.Arguments[0], command.Arguments[1], leftDelay);
                    break;

                case "RCLICK":
                    if (command.Arguments.Length < 2)
                        throw new ArgumentException("RCLICK 命令需要指定 X Y 坐标（支持百分比，如：50% 50%）");
                    int? rightDelay = command.Arguments.Length >= 3 ? ParseDelayParameter(command.Arguments[2]) : null;
                    _inputSimulator.RightClick(command.Arguments[0], command.Arguments[1], rightDelay);
                    break;

                case "MCLICK":
                    if (command.Arguments.Length < 2)
                        throw new ArgumentException("MCLICK 命令需要指定 X Y 坐标（支持百分比，如：50% 50%）");
                    int? middleDelay = command.Arguments.Length >= 3 ? ParseDelayParameter(command.Arguments[2]) : null;
                    _inputSimulator.MiddleClick(command.Arguments[0], command.Arguments[1], middleDelay);
                    break;

                case "MOVE":
                    if (command.Arguments.Length < 2)
                        throw new ArgumentException("MOVE 命令需要指定 X Y 坐标（支持百分比，如：50% 50%）");
                    _inputSimulator.MoveMouse(command.Arguments[0], command.Arguments[1]);
                    break;

                case "TEXT":
                case "TYPE":
                    if (command.Arguments.Length < 1)
                        throw new ArgumentException("TEXT 命令需要指定要输入的文本");
                    var text = string.Join(" ", command.Arguments);
                    _inputSimulator.TypeText(text);
                    break;

                case "BLOCK":
                    // 阻止用户键鼠输入
                    _inputSimulator.BlockUserInput();
                    break;

                case "UNBLOCK":
                    // 恢复用户键鼠输入
                    _inputSimulator.UnblockUserInput();
                    break;

                case "ACTIVATE_WINDOW":
                    // 根据窗口标题激活窗口
                    if (command.Arguments.Length < 1)
                        throw new ArgumentException("ACTIVATE_WINDOW 命令需要指定窗口标题");
                    // 将所有参数合并为一个字符串（支持带空格的窗口标题）
                    var windowTitle = string.Join(" ", command.Arguments);
                    ActivateWindowByTitle(windowTitle);
                    break;

                case "ACTIVATE_PROCESS":
                    // 根据进程名激活窗口
                    if (command.Arguments.Length < 1)
                        throw new ArgumentException("ACTIVATE_PROCESS 命令需要指定进程名");
                    // 将所有参数合并为一个字符串（支持带空格的进程名）
                    var processName = string.Join(" ", command.Arguments);
                    ActivateWindowByProcess(processName);
                    break;

                case "LOG_ACTIVE_WINDOW":
                    // 记录当前激活窗口的信息到日志
                    LogActiveWindowInfo();
                    break;

                case "LIST_WINDOWS":
                    // 列出所有窗口标题到日志
                    ListAllWindows();
                    break;

                default:
                    throw new ArgumentException($"未知命令: {command.Action}");
            }
        }

        /// <summary>
        /// 验证脚本语法
        /// </summary>
        public ScriptValidationResult ValidateScript(string script)
        {
            var result = new ScriptValidationResult { IsValid = true };

            try
            {
                var lines = ParseScript(script);

                for (int i = 0; i < lines.Count; i++)
                {
                    var line = lines[i];

                    // 验证命令是否有效
                    var validCommands = new[] { "WAIT", "SLEEP", "PRESS", "PRESS_SCAN", "KEYDOWN", "KEYUP",
                                               "CLICK", "LCLICK", "RCLICK", "MCLICK", "MOVE", "TEXT", "TYPE",
                                               "BLOCK", "UNBLOCK", "ACTIVATE_WINDOW", "ACTIVATE_PROCESS",
                                               "LOG_ACTIVE_WINDOW", "LIST_WINDOWS" };

                    if (!validCommands.Contains(line.Action))
                    {
                        result.IsValid = false;
                        result.Errors.Add($"第 {i + 1} 行: 未知命令 '{line.Action}'");
                        continue;
                    }

                    // 验证参数
                    try
                    {
                        switch (line.Action)
                        {
                            case "WAIT":
                            case "SLEEP":
                                if (line.Arguments.Length < 1 || !int.TryParse(line.Arguments[0], out _))
                                    result.Errors.Add($"第 {i + 1} 行: {line.Action} 需要一个整数参数（毫秒）");
                                break;

                            case "PRESS":
                            case "PRESS_SCAN":
                            case "KEYDOWN":
                            case "KEYUP":
                                if (line.Arguments.Length < 1)
                                    result.Errors.Add($"第 {i + 1} 行: {line.Action} 需要指定按键名称");
                                else
                                {
                                    try
                                    {
                                        InputSimulator.GetVirtualKeyCode(line.Arguments[0]);
                                    }
                                    catch
                                    {
                                        result.Errors.Add($"第 {i + 1} 行: 未知的按键 '{line.Arguments[0]}'");
                                    }
                                }
                                break;

                            case "CLICK":
                            case "LCLICK":
                            case "RCLICK":
                            case "MCLICK":
                                if (line.Arguments.Length < 2)
                                    result.Errors.Add($"第 {i + 1} 行: {line.Action} 需要 X Y 坐标参数");
                                else
                                {
                                    // 验证 X Y 坐标
                                    var xArg = line.Arguments[0].Trim();
                                    var yArg = line.Arguments[1].Trim();

                                    bool xValid = ValidateCoordinate(xArg);
                                    bool yValid = ValidateCoordinate(yArg);

                                    if (!xValid || !yValid)
                                        result.Errors.Add($"第 {i + 1} 行: {line.Action} 的坐标格式无效（支持：像素 960、百分比 50%、小数比例 0.5）");

                                    // 验证可选的第三个参数（延迟）
                                    if (line.Arguments.Length >= 3)
                                    {
                                        if (!ValidateDelayParameter(line.Arguments[2].Trim()))
                                        {
                                            result.Errors.Add($"第 {i + 1} 行: {line.Action} 的延迟参数格式错误。正确格式：L<数字>（100-500），例如 L150");
                                        }
                                    }
                                }
                                break;

                            case "MOVE":
                                if (line.Arguments.Length < 2)
                                    result.Errors.Add($"第 {i + 1} 行: MOVE 需要 X Y 坐标参数");
                                else
                                {
                                    // 验证 X Y 坐标
                                    var xArg = line.Arguments[0].Trim();
                                    var yArg = line.Arguments[1].Trim();

                                    bool xValid = ValidateCoordinate(xArg);
                                    bool yValid = ValidateCoordinate(yArg);

                                    if (!xValid || !yValid)
                                        result.Errors.Add($"第 {i + 1} 行: MOVE 的坐标格式无效（支持：像素 960、百分比 50%、小数比例 0.5）");
                                }
                                break;

                            case "TEXT":
                            case "TYPE":
                                if (line.Arguments.Length < 1)
                                    result.Errors.Add($"第 {i + 1} 行: {line.Action} 需要指定要输入的文本");
                                break;

                            case "BLOCK":
                            case "UNBLOCK":
                                // 这两个命令不需要参数
                                break;

                            case "ACTIVATE_WINDOW":
                            case "ACTIVATE_PROCESS":
                                if (line.Arguments.Length < 1)
                                    result.Errors.Add($"第 {i + 1} 行: {line.Action} 需要指定窗口标题或进程名");
                                break;

                            case "LOG_ACTIVE_WINDOW":
                            case "LIST_WINDOWS":
                                // 这两个命令不需要参数
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add($"第 {i + 1} 行: {ex.Message}");
                    }
                }

                if (result.Errors.Count > 0)
                    result.IsValid = false;
            }
            catch (Exception ex)
            {
                result.IsValid = false;
                result.Errors.Add($"脚本解析错误: {ex.Message}");
            }

            return result;
        }

        /// <summary>
        /// 验证坐标字符串格式
        /// </summary>
        private bool ValidateCoordinate(string coord)
        {
            coord = coord.Trim();

            // 百分比格式（如 50%）
            if (coord.EndsWith("%"))
            {
                var percentStr = coord.Substring(0, coord.Length - 1);
                return double.TryParse(percentStr, out _);
            }

            // 尝试解析为数字
            if (double.TryParse(coord, out double value))
            {
                // 小数比例格式（0.0 到 1.0）
                if (value < 1.0)
                {
                    return value >= 0.0;
                }
                // 像素格式（>= 1）
                return true;
            }

            return false;
        }

        /// <summary>
        /// 验证延迟参数格式
        /// </summary>
        private bool ValidateDelayParameter(string delayArg)
        {
            if (string.IsNullOrWhiteSpace(delayArg))
                return false;

            delayArg = delayArg.Trim().ToUpper();

            // 必须以 L 开头
            if (!delayArg.StartsWith("L"))
                return false;

            // L 后面必须是数字
            string numberPart = delayArg.Substring(1);
            if (!int.TryParse(numberPart, out int delay))
                return false;

            // 必须是正数（范围限制在实际执行时处理）
            return delay > 0;
        }

        /// <summary>
        /// 解析延迟参数（格式：L{数字}，如 L150）
        /// </summary>
        private int? ParseDelayParameter(string delayArg)
        {
            if (string.IsNullOrWhiteSpace(delayArg))
                return null;

            delayArg = delayArg.Trim().ToUpper();

            // 检查格式：必须以 L 开头
            if (!delayArg.StartsWith("L"))
            {
                throw new ArgumentException($"延迟参数格式错误：{delayArg}。正确格式：L<数字>，例如 L150");
            }

            // 解析数字部分
            string numberPart = delayArg.Substring(1);
            if (!int.TryParse(numberPart, out int delay))
            {
                throw new ArgumentException($"延迟参数格式错误：{delayArg}。L 后面必须是数字，例如 L150");
            }

            // 范围限制在 100-500ms（在 InputSimulator 中也会限制，这里只是提前验证）
            if (delay < 100 || delay > 500)
            {
                LogService.Warning($"[ScriptEngine] 延迟参数 {delay}ms 超出推荐范围(100-500ms)，将自动调整");
            }

            return delay;
        }

        /// <summary>
        /// 根据窗口标题激活窗口
        /// </summary>
        private void ActivateWindowByTitle(string titlePattern)
        {
            IntPtr hwnd = FindWindow(null, titlePattern);
            if (hwnd != IntPtr.Zero && IsWindowVisible(hwnd))
            {
                SetForegroundWindow(hwnd);
                LogService.Info($"[ScriptEngine] 已激活窗口: {titlePattern}");
            }
            else
            {
                // 如果找不到精确匹配，尝试部分匹配
                var foundWindow = FindWindowByPartialTitle(titlePattern);
                if (foundWindow != IntPtr.Zero)
                {
                    SetForegroundWindow(foundWindow);
                    LogService.Info($"[ScriptEngine] 已激活窗口 (部分匹配): {titlePattern}");
                }
                else
                {
                    LogService.Warning($"[ScriptEngine] 未找到窗口: {titlePattern}");
                    throw new ArgumentException($"未找到窗口: {titlePattern}");
                }
            }
        }

        /// <summary>
        /// 根据进程名激活窗口
        /// </summary>
        private void ActivateWindowByProcess(string processName)
        {
            // 移除.exe后缀（如果有）
            if (processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                processName = processName.Substring(0, processName.Length - 4);
            }

            var processes = Process.GetProcessesByName(processName);
            if (processes.Length > 0)
            {
                var process = processes[0]; // 使用第一个匹配的进程
                if (process.MainWindowHandle != IntPtr.Zero)
                {
                    SetForegroundWindow(process.MainWindowHandle);
                    LogService.Info($"[ScriptEngine] 已激活进程窗口: {processName}");
                }
                else
                {
                    LogService.Warning($"[ScriptEngine] 进程 {processName} 没有主窗口");
                    throw new ArgumentException($"进程 {processName} 没有主窗口");
                }
            }
            else
            {
                LogService.Warning($"[ScriptEngine] 未找到进程: {processName}");
                throw new ArgumentException($"未找到进程: {processName}");
            }
        }

        /// <summary>
        /// 通过部分标题查找窗口
        /// </summary>
        private IntPtr FindWindowByPartialTitle(string titlePattern)
        {
            IntPtr foundWindow = IntPtr.Zero;

            // 枚举所有顶层窗口
            Process[] processes = Process.GetProcesses();
            foreach (var process in processes)
            {
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        var title = new System.Text.StringBuilder(256);
                        GetWindowText(process.MainWindowHandle, title, 256);
                        var windowTitle = title.ToString();

                        if (windowTitle.Contains(titlePattern, StringComparison.OrdinalIgnoreCase))
                        {
                            foundWindow = process.MainWindowHandle;
                            break;
                        }
                    }
                }
                catch
                {
                    // 忽略无法访问的进程
                }
            }

            return foundWindow;
        }

        /// <summary>
        /// 记录当前激活窗口的信息
        /// </summary>
        private void LogActiveWindowInfo()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd != IntPtr.Zero)
            {
                var title = new System.Text.StringBuilder(256);
                GetWindowText(hwnd, title, 256);
                var windowTitle = title.ToString();

                // 找到对应的进程
                try
                {
                    var processes = Process.GetProcesses();
                    foreach (var process in processes)
                    {
                        if (process.MainWindowHandle == hwnd)
                        {
                            LogService.Info($"[ScriptEngine] 当前激活窗口: 标题=\"{windowTitle}\", 进程=\"{process.ProcessName}\"");
                            return;
                        }
                    }
                }
                catch { }

                LogService.Info($"[ScriptEngine] 当前激活窗口: 标题=\"{windowTitle}\"");
            }
            else
            {
                LogService.Warning("[ScriptEngine] 未找到激活的窗口");
            }
        }

        /// <summary>
        /// 列出所有可见窗口
        /// </summary>
        private void ListAllWindows()
        {
            LogService.Info("[ScriptEngine] ========== 开始列出所有窗口 ==========");

            var processes = Process.GetProcesses();
            int count = 0;

            foreach (var process in processes)
            {
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        var title = new System.Text.StringBuilder(256);
                        GetWindowText(process.MainWindowHandle, title, 256);
                        var windowTitle = title.ToString();

                        if (!string.IsNullOrWhiteSpace(windowTitle))
                        {
                            count++;
                            LogService.Info($"[ScriptEngine] [{count}] 进程: {process.ProcessName}, 窗口标题: \"{windowTitle}\"");
                        }
                    }
                }
                catch
                {
                    // 忽略无法访问的进程
                }
            }

            LogService.Info($"[ScriptEngine] ========== 共找到 {count} 个窗口 ==========");
        }
    }

    /// <summary>
    /// 脚本命令
    /// </summary>
    public class ScriptCommand
    {
        public string OriginalText { get; set; } = "";
        public string Action { get; set; } = "";
        public string[] Arguments { get; set; } = Array.Empty<string>();
    }

    /// <summary>
    /// 脚本执行结果
    /// </summary>
    public class ScriptExecutionResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; } = "";
        public int ErrorLine { get; set; }
    }

    /// <summary>
    /// 脚本验证结果
    /// </summary>
    public class ScriptValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }
}

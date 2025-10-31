using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using DirectorySnapshot.App.Models;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// 扩展点管理服务 - 负责扩展点的注册、绑定管理和执行
    /// </summary>
    public class ExtensionPointManager
    {
        private static ExtensionPointManager? _instance;
        private static readonly object _lock = new object();

        private readonly Dictionary<string, ExtensionPoint> _extensionPoints = new Dictionary<string, ExtensionPoint>();
        private readonly ScriptBindingConfig _bindingConfig = new ScriptBindingConfig();
        private readonly ExtensionPointPropertiesConfig _propertiesConfig = new ExtensionPointPropertiesConfig();
        private readonly string _configFilePath;
        private readonly string _propertiesConfigFilePath;

        private ExtensionPointManager()
        {
            var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var configDirectory = Path.Combine(appDirectory, "scripts");
            _configFilePath = Path.Combine(configDirectory, "bindings.json");
            _propertiesConfigFilePath = Path.Combine(configDirectory, "extension_point_properties.json");

            // 确保配置目录存在
            if (!Directory.Exists(configDirectory))
            {
                Directory.CreateDirectory(configDirectory);
            }

            LoadBindings();
            LoadPropertiesConfig();
        }

        /// <summary>
        /// 获取单例实例
        /// </summary>
        public static ExtensionPointManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new ExtensionPointManager();
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// 注册扩展点
        /// </summary>
        /// <param name="id">扩展点唯一标识</param>
        /// <param name="name">扩展点显示名称</param>
        /// <param name="description">扩展点描述</param>
        /// <param name="module">所属功能模块</param>
        /// <param name="executionMode">执行模式（默认：同步）</param>
        /// <param name="errorHandling">错误处理策略（默认：出错停止）</param>
        public void RegisterExtensionPoint(string id, string name, string description = "", string module = "",
            ExtensionPointExecutionMode executionMode = ExtensionPointExecutionMode.Synchronous,
            ExtensionPointErrorHandling errorHandling = ExtensionPointErrorHandling.StopOnError)
        {
            lock (_lock)
            {
                if (!_extensionPoints.ContainsKey(id))
                {
                    // 从配置中加载属性，如果有的话
                    if (_propertiesConfig.Properties.TryGetValue(id, out var savedProps))
                    {
                        executionMode = savedProps.ExecutionMode;
                        errorHandling = savedProps.ErrorHandling;
                    }
                    else
                    {
                        // 首次注册，保存默认属性
                        _propertiesConfig.Properties[id] = new ExtensionPointProperties
                        {
                            ExecutionMode = executionMode,
                            ErrorHandling = errorHandling
                        };
                        SavePropertiesConfig();
                    }

                    var extensionPoint = new ExtensionPoint(id, name, description, module, executionMode, errorHandling);
                    _extensionPoints[id] = extensionPoint;

                    var modeText = executionMode == ExtensionPointExecutionMode.Synchronous ? "同步" : "异步";
                    var errorText = errorHandling == ExtensionPointErrorHandling.StopOnError ? "出错停止" : "出错继续";
                    LogService.Info($"[ExtensionPointManager] 注册扩展点: {id} - {name} [{modeText}, {errorText}]");

                    // 如果绑定配置中没有此扩展点，添加一个未绑定的条目
                    if (!_bindingConfig.Bindings.ContainsKey(id))
                    {
                        _bindingConfig.Bindings[id] = null;
                    }
                }
            }
        }

        /// <summary>
        /// 获取所有注册的扩展点
        /// </summary>
        public List<ExtensionPoint> GetAllExtensionPoints()
        {
            lock (_lock)
            {
                return _extensionPoints.Values.OrderBy(ep => ep.Module).ThenBy(ep => ep.Name).ToList();
            }
        }

        /// <summary>
        /// 获取扩展点绑定的脚本名
        /// </summary>
        public string? GetBoundScript(string extensionPointId)
        {
            lock (_lock)
            {
                if (_bindingConfig.Bindings.TryGetValue(extensionPointId, out var scriptName))
                {
                    return scriptName;
                }
                return null;
            }
        }

        /// <summary>
        /// 绑定脚本到扩展点
        /// </summary>
        /// <param name="extensionPointId">扩展点ID</param>
        /// <param name="scriptName">脚本名称（null或空字符串表示解除绑定）</param>
        public void BindScript(string extensionPointId, string? scriptName)
        {
            lock (_lock)
            {
                if (!_extensionPoints.ContainsKey(extensionPointId))
                {
                    LogService.Warning($"[ExtensionPointManager] 扩展点不存在: {extensionPointId}");
                    return;
                }

                // 更新绑定
                _bindingConfig.Bindings[extensionPointId] = string.IsNullOrWhiteSpace(scriptName) ? null : scriptName;
                SaveBindings();

                // 更新脚本的绑定状态
                UpdateAllScriptsBindingStatus();

                if (string.IsNullOrWhiteSpace(scriptName))
                {
                    LogService.Info($"[ExtensionPointManager] 解除绑定: {extensionPointId}");
                }
                else
                {
                    LogService.Info($"[ExtensionPointManager] 绑定脚本: {extensionPointId} -> {scriptName}");
                }
            }
        }

        /// <summary>
        /// 批量更新绑定关系
        /// </summary>
        public void UpdateBindings(Dictionary<string, string?> newBindings)
        {
            lock (_lock)
            {
                foreach (var kvp in newBindings)
                {
                    if (_extensionPoints.ContainsKey(kvp.Key))
                    {
                        _bindingConfig.Bindings[kvp.Key] = kvp.Value;
                    }
                }

                SaveBindings();
                UpdateAllScriptsBindingStatus();
                LogService.Info($"[ExtensionPointManager] 批量更新绑定关系完成");
            }
        }

        /// <summary>
        /// 更新扩展点属性
        /// </summary>
        public void UpdateExtensionPointProperties(string extensionPointId, ExtensionPointExecutionMode executionMode, ExtensionPointErrorHandling errorHandling)
        {
            lock (_lock)
            {
                if (!_extensionPoints.ContainsKey(extensionPointId))
                {
                    LogService.Warning($"[ExtensionPointManager] 扩展点不存在: {extensionPointId}");
                    return;
                }

                // 更新内存中的扩展点对象
                var ep = _extensionPoints[extensionPointId];
                ep.ExecutionMode = executionMode;
                ep.ErrorHandling = errorHandling;

                // 更新配置
                _propertiesConfig.Properties[extensionPointId] = new ExtensionPointProperties
                {
                    ExecutionMode = executionMode,
                    ErrorHandling = errorHandling
                };

                SavePropertiesConfig();

                var modeText = executionMode == ExtensionPointExecutionMode.Synchronous ? "同步" : "异步";
                var errorText = errorHandling == ExtensionPointErrorHandling.StopOnError ? "出错停止" : "出错继续";
                LogService.Info($"[ExtensionPointManager] 更新扩展点属性: {extensionPointId} [{modeText}, {errorText}]");
            }
        }

        /// <summary>
        /// 执行扩展点绑定的脚本
        /// </summary>
        /// <param name="extensionPointId">扩展点ID</param>
        /// <returns>执行结果。如果未绑定脚本，直接返回成功；如果是异步执行，立即返回成功</returns>
        public async Task<ScriptExecutionResult> ExecuteExtensionPointAsync(string extensionPointId)
        {
            ExtensionPoint? extensionPoint = null;
            string? scriptName = null;

            lock (_lock)
            {
                // 检查扩展点是否存在
                if (!_extensionPoints.TryGetValue(extensionPointId, out extensionPoint))
                {
                    LogService.Warning($"[ExtensionPointManager] 扩展点不存在: {extensionPointId}");
                    return new ScriptExecutionResult
                    {
                        Success = false,
                        ErrorMessage = $"扩展点不存在: {extensionPointId}"
                    };
                }

                // 检查是否绑定了脚本
                if (!_bindingConfig.Bindings.TryGetValue(extensionPointId, out scriptName) ||
                    string.IsNullOrWhiteSpace(scriptName))
                {
                    // 未绑定脚本，直接返回成功（即使是同步+出错停止，也不报错）
                    LogService.Debug($"[ExtensionPointManager] 扩展点未绑定脚本，跳过: {extensionPointId}");
                    return new ScriptExecutionResult { Success = true };
                }
            }

            // 获取脚本内容
            var script = ScriptManager.Instance.GetScript(scriptName);
            if (script == null)
            {
                var errorMsg = $"绑定的脚本不存在: {scriptName}";
                LogService.Warning($"[ExtensionPointManager] {errorMsg}");

                // 如果是同步执行且出错停止，返回失败
                if (extensionPoint.ExecutionMode == ExtensionPointExecutionMode.Synchronous &&
                    extensionPoint.ErrorHandling == ExtensionPointErrorHandling.StopOnError)
                {
                    return new ScriptExecutionResult
                    {
                        Success = false,
                        ErrorMessage = errorMsg
                    };
                }

                // 否则记录错误但返回成功
                return new ScriptExecutionResult { Success = true };
            }

            var modeText = extensionPoint.ExecutionMode == ExtensionPointExecutionMode.Synchronous ? "同步" : "异步";
            LogService.Info($"[ExtensionPointManager] 执行扩展点脚本 [{modeText}]: {extensionPointId} -> {scriptName}");

            // 异步执行：启动后立即返回成功
            if (extensionPoint.ExecutionMode == ExtensionPointExecutionMode.Asynchronous)
            {
                // 启动异步任务，不等待完成
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var engine = new ScriptEngine();
                        var result = await engine.ExecuteAsync(script.Content);

                        if (result.Success)
                        {
                            LogService.Info($"[ExtensionPointManager] 异步脚本执行成功: {extensionPointId} -> {scriptName}");
                        }
                        else
                        {
                            LogService.Error($"[ExtensionPointManager] 异步脚本执行失败: {extensionPointId} -> {scriptName}, 错误: {result.ErrorMessage}");
                        }
                    }
                    catch (Exception ex)
                    {
                        LogService.Error($"[ExtensionPointManager] 异步脚本执行异常: {extensionPointId} -> {scriptName}", ex);
                    }
                });

                // 立即返回成功
                return new ScriptExecutionResult { Success = true };
            }

            // 同步执行：等待完成
            try
            {
                var engine = new ScriptEngine();
                var result = await engine.ExecuteAsync(script.Content);

                if (result.Success)
                {
                    LogService.Info($"[ExtensionPointManager] 同步脚本执行成功: {extensionPointId} -> {scriptName}");
                    return result;
                }
                else
                {
                    LogService.Error($"[ExtensionPointManager] 同步脚本执行失败: {extensionPointId} -> {scriptName}, 错误: {result.ErrorMessage}");

                    // 根据错误处理策略决定返回结果
                    if (extensionPoint.ErrorHandling == ExtensionPointErrorHandling.StopOnError)
                    {
                        // 出错停止：返回失败，由调用方决定是否停止流程
                        return result;
                    }
                    else
                    {
                        // 出错继续：记录错误但返回成功
                        LogService.Warning($"[ExtensionPointManager] 脚本执行失败但继续流程: {extensionPointId} -> {scriptName}");
                        return new ScriptExecutionResult { Success = true };
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.Error($"[ExtensionPointManager] 同步脚本执行异常: {extensionPointId} -> {scriptName}", ex);

                // 根据错误处理策略决定返回结果
                if (extensionPoint.ErrorHandling == ExtensionPointErrorHandling.StopOnError)
                {
                    return new ScriptExecutionResult
                    {
                        Success = false,
                        ErrorMessage = $"脚本执行异常: {ex.Message}"
                    };
                }
                else
                {
                    // 出错继续
                    return new ScriptExecutionResult { Success = true };
                }
            }
        }

        /// <summary>
        /// 更新所有脚本的绑定状态
        /// </summary>
        private void UpdateAllScriptsBindingStatus()
        {
            var scriptManager = ScriptManager.Instance;
            var allScripts = scriptManager.GetAllScripts();

            // 获取所有被绑定的脚本名
            var boundScripts = new HashSet<string>(_bindingConfig.Bindings.Values
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!));

            // 更新每个脚本的绑定状态
            foreach (var script in allScripts)
            {
                bool isBound = boundScripts.Contains(script.Name);
                scriptManager.UpdateScriptBindingStatus(script.Name, isBound);
            }
        }

        /// <summary>
        /// 保存绑定配置到文件
        /// </summary>
        private void SaveBindings()
        {
            try
            {
                var json = JsonSerializer.Serialize(_bindingConfig, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                File.WriteAllText(_configFilePath, json);
                LogService.Debug($"[ExtensionPointManager] 保存绑定配置成功");
            }
            catch (Exception ex)
            {
                LogService.Error($"[ExtensionPointManager] 保存绑定配置失败", ex);
            }
        }

        /// <summary>
        /// 从文件加载绑定配置
        /// </summary>
        private void LoadBindings()
        {
            try
            {
                if (File.Exists(_configFilePath))
                {
                    var json = File.ReadAllText(_configFilePath);
                    var config = JsonSerializer.Deserialize<ScriptBindingConfig>(json);
                    if (config != null && config.Bindings != null)
                    {
                        foreach (var kvp in config.Bindings)
                        {
                            _bindingConfig.Bindings[kvp.Key] = kvp.Value;
                        }
                    }
                    LogService.Info($"[ExtensionPointManager] 加载绑定配置成功");
                }
            }
            catch (Exception ex)
            {
                LogService.Error($"[ExtensionPointManager] 加载绑定配置失败", ex);
            }
        }

        /// <summary>
        /// 保存扩展点属性配置到文件
        /// </summary>
        private void SavePropertiesConfig()
        {
            try
            {
                var json = JsonSerializer.Serialize(_propertiesConfig, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                File.WriteAllText(_propertiesConfigFilePath, json);
                LogService.Debug($"[ExtensionPointManager] 保存扩展点属性配置成功");
            }
            catch (Exception ex)
            {
                LogService.Error($"[ExtensionPointManager] 保存扩展点属性配置失败", ex);
            }
        }

        /// <summary>
        /// 从文件加载扩展点属性配置
        /// </summary>
        private void LoadPropertiesConfig()
        {
            try
            {
                if (File.Exists(_propertiesConfigFilePath))
                {
                    var json = File.ReadAllText(_propertiesConfigFilePath);
                    var config = JsonSerializer.Deserialize<ExtensionPointPropertiesConfig>(json);
                    if (config != null && config.Properties != null)
                    {
                        foreach (var kvp in config.Properties)
                        {
                            _propertiesConfig.Properties[kvp.Key] = kvp.Value;
                        }
                    }
                    LogService.Info($"[ExtensionPointManager] 加载扩展点属性配置成功");
                }
            }
            catch (Exception ex)
            {
                LogService.Error($"[ExtensionPointManager] 加载扩展点属性配置失败", ex);
            }
        }
    }

    /// <summary>
    /// 扩展点属性配置
    /// </summary>
    public class ExtensionPointProperties
    {
        public ExtensionPointExecutionMode ExecutionMode { get; set; } = ExtensionPointExecutionMode.Synchronous;
        public ExtensionPointErrorHandling ErrorHandling { get; set; } = ExtensionPointErrorHandling.StopOnError;
    }

    /// <summary>
    /// 扩展点属性配置集合
    /// </summary>
    public class ExtensionPointPropertiesConfig
    {
        public Dictionary<string, ExtensionPointProperties> Properties { get; set; } = new Dictionary<string, ExtensionPointProperties>();
    }
}

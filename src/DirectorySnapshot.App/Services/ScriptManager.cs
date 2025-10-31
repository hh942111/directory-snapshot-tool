using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DirectorySnapshot.App.Models;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// 脚本管理服务 - 负责管理内部脚本的增删改查和持久化
    /// </summary>
    public class ScriptManager
    {
        private static ScriptManager? _instance;
        private static readonly object _lock = new object();

        private readonly string _scriptsDirectory;
        private readonly string _metadataFilePath;
        private readonly Dictionary<string, ScriptInfo> _scripts = new Dictionary<string, ScriptInfo>();

        public const int MaxScriptsCount = 10;

        private ScriptManager()
        {
            _scriptsDirectory = PathManager.ScriptsDirectory;
            _metadataFilePath = Path.Combine(_scriptsDirectory, "scripts_metadata.json");

            LoadScripts();
        }

        /// <summary>
        /// 获取单例实例
        /// </summary>
        public static ScriptManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new ScriptManager();
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// 获取所有脚本列表
        /// </summary>
        public List<ScriptInfo> GetAllScripts()
        {
            lock (_lock)
            {
                return _scripts.Values.OrderBy(s => s.CreatedTime).ToList();
            }
        }

        /// <summary>
        /// 根据名称获取脚本
        /// </summary>
        public ScriptInfo? GetScript(string name)
        {
            lock (_lock)
            {
                return _scripts.TryGetValue(name, out var script) ? script : null;
            }
        }

        /// <summary>
        /// 检查脚本名是否存在
        /// </summary>
        public bool ScriptExists(string name)
        {
            lock (_lock)
            {
                return _scripts.ContainsKey(name);
            }
        }

        /// <summary>
        /// 创建新脚本
        /// </summary>
        /// <param name="name">脚本名（只允许英文）</param>
        /// <param name="initialContent">初始内容</param>
        /// <returns>成功返回true，失败返回false</returns>
        public bool CreateScript(string name, string initialContent = "")
        {
            lock (_lock)
            {
                // 验证名称
                if (string.IsNullOrWhiteSpace(name))
                {
                    LogService.Warning($"[ScriptManager] 脚本名不能为空");
                    return false;
                }

                // 检查是否只包含英文字母、数字、下划线
                if (!IsValidScriptName(name))
                {
                    LogService.Warning($"[ScriptManager] 脚本名只能包含英文字母、数字和下划线: {name}");
                    return false;
                }

                // 检查数量限制
                if (_scripts.Count >= MaxScriptsCount)
                {
                    LogService.Warning($"[ScriptManager] 已达到最大脚本数量限制: {MaxScriptsCount}");
                    return false;
                }

                // 检查重名
                if (_scripts.ContainsKey(name))
                {
                    LogService.Warning($"[ScriptManager] 脚本名已存在: {name}");
                    return false;
                }

                var script = new ScriptInfo
                {
                    Name = name,
                    Content = initialContent,
                    IsBound = false,
                    CreatedTime = DateTime.Now,
                    LastModifiedTime = DateTime.Now
                };

                _scripts[name] = script;
                SaveScript(script);
                SaveMetadata();

                LogService.Info($"[ScriptManager] 创建脚本成功: {name}");
                return true;
            }
        }

        /// <summary>
        /// 更新脚本内容
        /// </summary>
        public bool UpdateScriptContent(string name, string content)
        {
            lock (_lock)
            {
                if (!_scripts.TryGetValue(name, out var script))
                {
                    LogService.Warning($"[ScriptManager] 脚本不存在: {name}");
                    return false;
                }

                script.Content = content;
                script.LastModifiedTime = DateTime.Now;
                SaveScript(script);
                SaveMetadata();

                LogService.Debug($"[ScriptManager] 更新脚本内容: {name}");
                return true;
            }
        }

        /// <summary>
        /// 删除脚本
        /// </summary>
        public bool DeleteScript(string name)
        {
            lock (_lock)
            {
                if (!_scripts.TryGetValue(name, out var script))
                {
                    LogService.Warning($"[ScriptManager] 脚本不存在: {name}");
                    return false;
                }

                // 如果脚本已绑定，需要先解除绑定
                if (script.IsBound)
                {
                    LogService.Warning($"[ScriptManager] 脚本已绑定到流程，无法删除: {name}");
                    return false;
                }

                _scripts.Remove(name);

                // 删除脚本文件
                var scriptFilePath = Path.Combine(_scriptsDirectory, $"{name}.txt");
                if (File.Exists(scriptFilePath))
                {
                    File.Delete(scriptFilePath);
                }

                SaveMetadata();
                LogService.Info($"[ScriptManager] 删除脚本成功: {name}");
                return true;
            }
        }

        /// <summary>
        /// 更新脚本的绑定状态
        /// </summary>
        public void UpdateScriptBindingStatus(string name, bool isBound)
        {
            lock (_lock)
            {
                if (_scripts.TryGetValue(name, out var script))
                {
                    script.IsBound = isBound;
                    SaveMetadata();
                }
            }
        }

        /// <summary>
        /// 验证脚本名是否有效（只允许英文字母、数字、下划线）
        /// </summary>
        private bool IsValidScriptName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            foreach (char c in name)
            {
                if (!char.IsLetterOrDigit(c) && c != '_')
                    return false;
            }

            return true;
        }

        /// <summary>
        /// 保存单个脚本到文件
        /// </summary>
        private void SaveScript(ScriptInfo script)
        {
            try
            {
                var scriptFilePath = Path.Combine(_scriptsDirectory, $"{script.Name}.txt");
                File.WriteAllText(scriptFilePath, script.Content);
            }
            catch (Exception ex)
            {
                LogService.Error($"[ScriptManager] 保存脚本文件失败: {script.Name}", ex);
            }
        }

        /// <summary>
        /// 保存元数据到JSON文件
        /// </summary>
        private void SaveMetadata()
        {
            try
            {
                var metadata = _scripts.Values.Select(s => new
                {
                    s.Name,
                    s.IsBound,
                    s.CreatedTime,
                    s.LastModifiedTime
                }).ToList();

                var json = JsonSerializer.Serialize(metadata, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                File.WriteAllText(_metadataFilePath, json);
                LogService.Debug($"[ScriptManager] 保存元数据成功");
            }
            catch (Exception ex)
            {
                LogService.Error($"[ScriptManager] 保存元数据失败", ex);
            }
        }

        /// <summary>
        /// 从文件加载所有脚本
        /// </summary>
        private void LoadScripts()
        {
            try
            {
                // 加载元数据
                Dictionary<string, ScriptMetadata> metadataDict = new Dictionary<string, ScriptMetadata>();
                if (File.Exists(_metadataFilePath))
                {
                    var json = File.ReadAllText(_metadataFilePath);
                    var metadata = JsonSerializer.Deserialize<List<ScriptMetadata>>(json);
                    if (metadata != null)
                    {
                        foreach (var meta in metadata)
                        {
                            metadataDict[meta.Name] = meta;
                        }
                    }
                }

                // 加载脚本文件
                var scriptFiles = Directory.GetFiles(_scriptsDirectory, "*.txt");
                foreach (var filePath in scriptFiles)
                {
                    var name = Path.GetFileNameWithoutExtension(filePath);
                    if (name == "scripts_metadata") continue; // 跳过元数据文件（虽然是json但以防万一）

                    var content = File.ReadAllText(filePath);

                    ScriptInfo script;
                    if (metadataDict.TryGetValue(name, out var meta))
                    {
                        script = new ScriptInfo
                        {
                            Name = name,
                            Content = content,
                            IsBound = meta.IsBound,
                            CreatedTime = meta.CreatedTime,
                            LastModifiedTime = meta.LastModifiedTime
                        };
                    }
                    else
                    {
                        script = new ScriptInfo
                        {
                            Name = name,
                            Content = content,
                            IsBound = false,
                            CreatedTime = File.GetCreationTime(filePath),
                            LastModifiedTime = File.GetLastWriteTime(filePath)
                        };
                    }

                    _scripts[name] = script;
                }

                LogService.Info($"[ScriptManager] 加载脚本完成，共 {_scripts.Count} 个脚本");
            }
            catch (Exception ex)
            {
                LogService.Error($"[ScriptManager] 加载脚本失败", ex);
            }
        }

        /// <summary>
        /// 脚本元数据（用于JSON序列化）
        /// </summary>
        private class ScriptMetadata
        {
            public string Name { get; set; } = "";
            public bool IsBound { get; set; }
            public DateTime CreatedTime { get; set; }
            public DateTime LastModifiedTime { get; set; }
        }
    }
}

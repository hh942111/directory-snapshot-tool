using System.Collections.Generic;

namespace DirectorySnapshot.App.Models
{
    /// <summary>
    /// 脚本绑定配置
    /// </summary>
    public class ScriptBindingConfig
    {
        /// <summary>
        /// 扩展点ID到脚本名的映射
        /// Key: 扩展点ID
        /// Value: 脚本名称（为null或空表示未绑定）
        /// </summary>
        public Dictionary<string, string?> Bindings { get; set; } = new Dictionary<string, string?>();
    }
}

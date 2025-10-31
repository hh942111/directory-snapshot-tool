using System;

namespace DirectorySnapshot.App.Models
{
    /// <summary>
    /// 脚本信息
    /// </summary>
    public class ScriptInfo
    {
        /// <summary>
        /// 脚本名称（只允许英文，作为唯一标识）
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// 脚本内容
        /// </summary>
        public string Content { get; set; } = "";

        /// <summary>
        /// 是否已绑定到流程扩展点
        /// </summary>
        public bool IsBound { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 最后修改时间
        /// </summary>
        public DateTime LastModifiedTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 验证状态（是否通过验证）
        /// </summary>
        public bool IsValid { get; set; } = true;

        /// <summary>
        /// 验证错误列表
        /// </summary>
        public System.Collections.Generic.List<string> ValidationErrors { get; set; } = new System.Collections.Generic.List<string>();
    }
}

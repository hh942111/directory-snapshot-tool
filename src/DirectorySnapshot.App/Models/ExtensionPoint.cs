namespace DirectorySnapshot.App.Models
{
    /// <summary>
    /// 扩展点执行模式
    /// </summary>
    public enum ExtensionPointExecutionMode
    {
        /// <summary>
        /// 同步执行：必须等待脚本执行完成才能继续后续流程
        /// </summary>
        Synchronous,

        /// <summary>
        /// 异步执行：不阻塞流程的正常执行
        /// </summary>
        Asynchronous
    }

    /// <summary>
    /// 扩展点错误处理策略（仅对同步执行有效）
    /// </summary>
    public enum ExtensionPointErrorHandling
    {
        /// <summary>
        /// 出错即停止流程：记录错误信息并停止流程
        /// </summary>
        StopOnError,

        /// <summary>
        /// 出错继续执行：记录错误但继续执行流程
        /// </summary>
        ContinueOnError
    }

    /// <summary>
    /// 流程扩展点
    /// </summary>
    public class ExtensionPoint
    {
        /// <summary>
        /// 扩展点ID（内部唯一标识）
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// 扩展点显示名称
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// 扩展点描述
        /// </summary>
        public string Description { get; set; } = "";

        /// <summary>
        /// 所属功能模块
        /// </summary>
        public string Module { get; set; } = "";

        /// <summary>
        /// 执行模式：同步或异步（默认：同步）
        /// </summary>
        public ExtensionPointExecutionMode ExecutionMode { get; set; } = ExtensionPointExecutionMode.Synchronous;

        /// <summary>
        /// 错误处理策略：出错停止或继续（默认：出错停止）
        /// 注意：仅对同步执行模式有效
        /// </summary>
        public ExtensionPointErrorHandling ErrorHandling { get; set; } = ExtensionPointErrorHandling.StopOnError;

        public ExtensionPoint(string id, string name, string description = "", string module = "",
            ExtensionPointExecutionMode executionMode = ExtensionPointExecutionMode.Synchronous,
            ExtensionPointErrorHandling errorHandling = ExtensionPointErrorHandling.StopOnError)
        {
            Id = id;
            Name = name;
            Description = description;
            Module = module;
            ExecutionMode = executionMode;
            ErrorHandling = errorHandling;
        }
    }
}

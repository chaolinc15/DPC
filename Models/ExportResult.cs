    /// <summary>
    /// CSV 导出结果 DTO：记录导出操作的成功状态与失败文件数量
    /// </summary>
    public class ExportResult
    {
        /// <summary>导出操作是否成功</summary>
        public bool Success { get; set; }
        /// <summary>导出的失败记录数量</summary>
        public int FailedCount { get; set; }
        /// <summary>失败时的错误信息</summary>
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// 文件信息 DTO：存储文件的基础属性与处理状态，供 UI 层展示
    /// </summary>
    public class FileInfoDto
    {
        /// <summary>文件名（含扩展名）</summary>
        public string FileName { get; set; }
        /// <summary>文件扩展名</summary>
        public string Extension { get; set; }
        /// <summary>格式化后的文件大小字符串（如 "1.5 MB"）</summary>
        public string FormattedSize { get; set; }
        /// <summary>文件处理状态描述</summary>
        public string ProcessStatus { get; set; }
        /// <summary>文件的完整磁盘路径</summary>
        public string FilePath { get; set; }
    }

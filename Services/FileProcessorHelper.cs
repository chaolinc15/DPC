using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;

    /// <summary>
    /// 文件处理帮助类：封装文件操作、日志解析、状态判断等核心业务逻辑（无 UI 依赖）
    /// </summary>
    public class FileProcessorHelper
    {
        /// <summary>
        /// 批量处理文件结果DTO（用于UI回调）
        /// </summary>
        public class FileProcessResultDto
        {
            public string FileNameWithoutExtension { get; set; }
            public string Extension { get; set; }
            public long FileSize { get; set; }
            public string FilePath { get; set; }
            public string ProcessStatus { get; set; }
            public string StartTime { get; set; }
            public string EndTime { get; set; }
        }

        /// <summary>
        /// 删除结果DTO
        /// </summary>
        public class DeleteResult
        {
            public bool Success { get; set; }
            public int DeletedCount { get; set; }
            public string ErrorMessage { get; set; }
        }

        /// <summary>
        /// 打开日志结果DTO
        /// </summary>
        public class OpenLogResult
        {
            public bool Success { get; set; }
            public string ErrorMessage { get; set; }
            public bool IsWarning { get; set; }
        }

        /// <summary>
        /// 失败文件信息（CSV导出用）
        /// </summary>
        private class FailedFileInfo
        {
            public string FileName { get; set; }
            public string FullPath { get; set; }
            public string logfilePath { get; set; }
            public string FileSize { get; set; }
            public string ProcessStatus { get; set; }
            public string ErrorDetails { get; set; }
        }

        #region 核心业务方法

        /// <summary>
        /// 判断路径是否为目录
        /// </summary>
        public bool IsDirectory(string path) => Directory.Exists(path);

        /// <summary>
        /// 判断路径是否为文件
        /// </summary>
        public bool IsFile(string path) => File.Exists(path);

        /// <summary>
        /// 获取目录下所有文件信息（含处理状态）
        /// </summary>
        public List<FileInfoDto> GetFilesInDirectory(string dirPath)
        {
            var fileInfos = new List<FileInfoDto>();
            string[] files = Directory.GetFiles(dirPath);

            foreach (string filePath in files)
            {
                var fileInfo = new FileInfo(filePath);

                fileInfos.Add(new FileInfoDto
                {
                    FileName = fileInfo.Name,
                    Extension = fileInfo.Extension,
                    FormattedSize = FormatFileSizeSimple(fileInfo.Length),
                    ProcessStatus = GetFileProcessStatus(filePath),
                    FilePath = filePath
                });
            }
            return fileInfos;
        }

        /// <summary>
        /// 获取单个文件详情（含处理状态）
        /// </summary>
        public FileInfoDto GetFileDetail(string filePath)
        {
            var fileInfo = new FileInfo(filePath);
            return new FileInfoDto
            {
                FileName = fileInfo.Name,
                Extension = fileInfo.Extension,
                FormattedSize = FormatFileSizeSimple(fileInfo.Length),
                ProcessStatus = GetFileProcessStatus(filePath),
                FilePath = filePath
            };
        }

        /// <summary>
        /// 导出指定路径下所有失败结果到CSV
        /// </summary>
        public ExportResult ExportFailedResults(string rootPath, string savePath)
        {
            try
            {
                var allFilePaths = GetAllFilePaths(rootPath);
                if (allFilePaths.Count == 0)
                {
                    return new ExportResult
                    {
                        Success = true,
                        FailedCount = 0,
                        ErrorMessage = "所选文件夹及子文件夹中未找到任何文件"
                    };
                }

                // 筛选失败文件
                var failedFiles = new List<FailedFileInfo>();
                foreach (string filePath in allFilePaths)
                {
                    try
                    {
                        string processStatus = GetFileProcessStatus(filePath);
                        if (processStatus.Contains("处理失败") || processStatus.Contains("错误") || processStatus.Contains("异常") || processStatus.Contains("失败"))
                        {
                            var fileInfo = new FileInfo(filePath);
                            string projectId = GetFirstAnetStringFromPath(filePath);
                            var project = ConfigHelper.GetProjectById(projectId);
                            string logFolder = project?.LogFolder ?? "";
                            string logfile = Path.Combine(logFolder, fileInfo.Name + ".log");

                            failedFiles.Add(new FailedFileInfo
                            {
                                FileName = fileInfo.Name,
                                FullPath = filePath,
                                logfilePath = string.IsNullOrEmpty(logFolder) ? "日志路径获取失败" : logfile,
                                FileSize = FormatFileSizeSimple(fileInfo.Length),
                                ProcessStatus = processStatus,
                                ErrorDetails = GetErrorDetailsFromLog(filePath)
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        failedFiles.Add(new FailedFileInfo
                        {
                            FileName = Path.GetFileName(filePath),
                            FullPath = filePath,
                            logfilePath = "日志路径获取失败",
                            FileSize = "未知",
                            ProcessStatus = "扫描异常",
                            ErrorDetails = $"处理文件时出错：{ex.Message}"
                        });
                    }
                }

                if (failedFiles.Count == 0)
                {
                    return new ExportResult
                    {
                        Success = true,
                        FailedCount = 0,
                        ErrorMessage = "所选路径下未发现解析失败的文件"
                    };
                }

                // 写入CSV
                using (var writer = new StreamWriter(savePath, false, Encoding.UTF8))
                {
                    writer.WriteLine("文件名,完整路径,日志文件路径,文件大小,处理状态,错误详情");
                    foreach (var file in failedFiles)
                    {
                        writer.WriteLine(
                            $"{EscapeCsvValue(file.FileName)}," +
                            $"{EscapeCsvValue(file.FullPath)}," +
                            $"{EscapeCsvValue(file.logfilePath)}," +
                            $"{EscapeCsvValue(file.FileSize)}," +
                            $"{EscapeCsvValue(file.ProcessStatus)}," +
                            $"{EscapeCsvValue(file.ErrorDetails)}"
                        );
                    }
                }

                return new ExportResult
                {
                    Success = true,
                    FailedCount = failedFiles.Count,
                    ErrorMessage = ""
                };
            }
            catch (Exception ex)
            {
                return new ExportResult
                {
                    Success = false,
                    FailedCount = 0,
                    ErrorMessage = ex.Message
                };
            }
        }

    /// <summary>
    /// 批量处理文件（异步）
    /// </summary>
    public async Task BatchProcessFilesAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        var allFiles = GetAllFilePaths(folderPath);
        var powershell = new MultiRegexFileProcessor();

        foreach (string fileName in allFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                string ID = GetFirstAnetStringFromPath(fileName);
                var project = ConfigHelper.GetProjectById(ID);
                if (project == null) continue;

                string fileNameWithExtension = Path.GetFileName(fileName);
                var matchResults = powershell.MatchSingleFile(project, fileName);
                if (matchResults.Count == 0) continue;

                var logFilePath = GetLogFilePath(project, fileName);
                ClearOrCreateLogFile(logFilePath);
                await powershell.ProcessMatchedFilesAsync(
                    matchResults, ID, project, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"处理文件 {fileName} 时出错: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// 从日志文件获取开始时间和结束时间
    /// </summary>
    public (DateTime? StartTime, DateTime? EndTime) GetLogTimeRange(string logFilePath)
        {
            try
            {
                if (!File.Exists(logFilePath))
                    return (null, null);

                var logLines = File.ReadAllLines(logFilePath);
                if (logLines.Length == 0)
                    return (null, null);

                DateTime? startTime = null;
                DateTime? endTime = null;

                // 查找开始时间（第一条包含"开始处理"的行）
                foreach (string line in logLines)
                {
                    if (line.Contains("开始处理"))
                    {
                        startTime = ParseLogTime(line);
                        if (startTime.HasValue)
                            break;
                    }
                }

                // 查找结束时间（从后往前找最后一条包含时间戳的行）
                for (int i = logLines.Length - 1; i >= 0; i--)
                {
                    var time = ParseLogTime(logLines[i]);
                    if (time.HasValue)
                    {
                        endTime = time;
                        break;
                    }
                }

                return (startTime, endTime);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取日志时间范围失败: {ex.Message}");
                return (null, null);
            }
        }

        /// <summary>
        /// 解析日志行中的时间（格式: [debug] : 2025-11-10 15-47-27 ---- 处理文件结束.）
        /// </summary>
        private DateTime? ParseLogTime(string logLine)
        {
            try
            {
                // 查找时间格式的模式：YYYY-MM-DD HH-MM-SS
                var match = System.Text.RegularExpressions.Regex.Match(logLine, @"(\d{4}-\d{2}-\d{2} \d{2}-\d{2}-\d{2})");
                if (match.Success)
                {
                    string timeString = match.Groups[1].Value;

                    // 直接替换所有 '-' 为 ':'，但保留日期部分
                    // 先将日期和时间分开
                    string[] dateTimeParts = timeString.Split(' ');
                    if (dateTimeParts.Length == 2)
                    {
                        string datePart = dateTimeParts[0]; // "2025-11-11"
                        string timePart = dateTimeParts[1]; // "12-53-15"

                        // 替换时间部分中的 '-' 为 ':'
                        string formattedTime = datePart + " " + timePart.Replace("-", ":");

                        // 现在格式应该是: "2025-11-11 12:53:15"
                        if (DateTime.TryParseExact(formattedTime, "yyyy-MM-dd HH:mm:ss",
                            System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out DateTime result))
                        {
                            return result;
                        }
                    }
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

    /// <summary>
    /// 异步处理选中的文件（支持取消）
    /// </summary>
    public async Task<List<ProcessResult>> ProcessSelectedFilesAsync(
        List<string> filePaths,
        CancellationToken cancellationToken = default)
    {
        var results = new List<ProcessResult>();

        if (filePaths == null || filePaths.Count == 0)
        {
            return results;
        }

        var powershell = new MultiRegexFileProcessor();

        foreach (var filePath in filePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                string projectId = GetFirstAnetStringFromPath(filePath);
                var project = ConfigHelper.GetProjectById(projectId);

                if (project == null)
                {
                    results.Add(new ProcessResult
                    {
                        Success = false,
                        ScriptOutput = $"未找到项目配置: {projectId}"
                    });
                    continue;
                }

                string logFilePath = GetLogFilePath(project, filePath);

                var matchResults = powershell.MatchSingleFile(project, filePath);

                if (matchResults.Count == 0)
                {
                    results.Add(new ProcessResult
                    {
                        Success = false,
                        ScriptOutput = $"未匹配到处理器: {filePath}"
                    });
                    continue;
                }

                ClearOrCreateLogFile(logFilePath);
                var processResults = await powershell.ProcessMatchedFilesAsync(
                    matchResults, projectId, project, cancellationToken).ConfigureAwait(false);

                results.AddRange(processResults);
            }
            catch (OperationCanceledException)
            {
                results.Add(new ProcessResult
                {
                    Success = false,
                    ScriptOutput = $"处理被取消: {filePath}"
                });
                throw;
            }
            catch (Exception ex)
            {
                results.Add(new ProcessResult
                {
                    Success = false,
                    ScriptOutput = $"处理文件 {filePath} 时出错: {ex.Message}"
                });
            }
        }

        return results;
    }

    /// <summary>
    /// 删除文件
    /// </summary>
    public DeleteResult DeleteFiles(List<string> filePaths)
        {
            int deletedCount = 0;
            string errorMsg = "";

            foreach (string filePath in filePaths)
            {
                try
                {
                    if (File.Exists(filePath))
                    {
                        File.Delete(filePath);
                        deletedCount++;
                    }
                }
                catch (Exception ex)
                {
                    errorMsg += $"{Path.GetFileName(filePath)}: {ex.Message}; ";
                }
            }

            return new DeleteResult
            {
                Success = string.IsNullOrEmpty(errorMsg),
                DeletedCount = deletedCount,
                ErrorMessage = errorMsg.TrimEnd(';', ' ')
            };
        }

        /// <summary>
        /// 打开日志文件
        /// </summary>
        public OpenLogResult OpenLogFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                return new OpenLogResult
                {
                    Success = false,
                    ErrorMessage = "文件路径为空",
                    IsWarning = true
                };
            }

            string ID = GetFirstAnetStringFromPath(filePath);
            if (string.IsNullOrEmpty(ID))
            {
                return new OpenLogResult
                {
                    Success = false,
                    ErrorMessage = "未找到匹配的项目ID",
                    IsWarning = true
                };
            }

            var project = ConfigHelper.GetProjectById(ID);
            if (project == null)
            {
                return new OpenLogResult
                {
                    Success = false,
                    ErrorMessage = $"未找到ID为【{ID}】的项目配置",
                    IsWarning = true
                };
            }

            var logFilePath = GetLogFilePath(project, filePath);

            if (!File.Exists(logFilePath))
            {
                return new OpenLogResult
                {
                    Success = false,
                    ErrorMessage = $"Log文件不存在: {logFilePath}",
                    IsWarning = true
                };
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = logFilePath,
                    UseShellExecute = true
                });
                return new OpenLogResult { Success = true };
            }
            catch (Exception ex)
            {
                return new OpenLogResult
                {
                    Success = false,
                    ErrorMessage = $"无法打开log文件: {ex.Message}",
                    IsWarning = false
                };
            }
        }
        #endregion
        #region 辅助方法
        /// <summary>
        /// 递归获取所有文件路径
        /// </summary>
        public List<string> GetAllFilePaths(string folderPath)
        {
            var filePaths = new List<string>();
            if (!Directory.Exists(folderPath))
            {
                Console.WriteLine($"文件夹不存在: {folderPath}");
                return filePaths;
            }

            try
            {
                var files = Directory.GetFiles(folderPath);
                filePaths.AddRange(files);
                Console.WriteLine($"当前文件夹 {folderPath} 中找到 {files.Length} 个文件");

                var subDirectories = Directory.GetDirectories(folderPath);
                foreach (var subDir in subDirectories)
                {
                    try
                    {
                        filePaths.AddRange(GetAllFilePaths(subDir));
                    }
                    catch (UnauthorizedAccessException)
                    {
                        Console.WriteLine($"无法访问子文件夹: {subDir}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"访问子文件夹 {subDir} 时出错: {ex.Message}");
                    }
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"没有权限访问文件夹 {folderPath}: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"访问文件夹 {folderPath} 时出错: {ex.Message}");
            }

            return filePaths;
        }

        /// <summary>
        /// 获取文件处理状态
        /// </summary>
        public string GetFileProcessStatus(string filePath)
        {
            try
            {
                string ID = GetFirstAnetStringFromPath(filePath);
                if (string.IsNullOrEmpty(ID))
                    return "无匹配项目ID";

                var project = ConfigHelper.GetProjectById(ID);
                if (project == null)
                    return "项目配置不存在";

                string logFilePath = GetLogFilePath(project, filePath);

                return GetProcessResultStatus(logFilePath);
            }
            catch (Exception ex)
            {
                return $"状态获取失败: {ex.Message}";
            }
        }

        /// <summary>
        /// 根据日志文件内容解析处理状态（成功/失败/超时/处理中等 12 种状态）
        /// </summary>
        public string GetProcessResultStatus(string logFilePath)
        {
            try
            {
                if (!File.Exists(logFilePath))
                    return "无日志文件";

                string[] logLines = File.ReadAllLines(logFilePath);
                if (logLines.Length == 0)
                    return "空日志文件";

                // 初始化状态标记
                bool hasProcessEnd = false;
                bool hasOutputFiles = false;
                bool hasFatalError = false;
                bool hasNonFatalError = false;
                bool hasGatewayError = false;
                bool hasPathExtractionError = false;
                bool hasTimeoutError = false;  // 新增：超时错误标记

                // 定义输出文件扩展名
                string[] outputExtensions = { ".csv", ".xml", ".svg", ".xlsx", ".xgl", ".zgl", ".pdf", ".doc" };

                // 定义致命错误关键词（会完全阻止处理流程）
                string[] fatalErrors = {
                    "The term 'Get-WmiObject' is not recognized", // PowerShell命令不存在 - 网关调用失败
                    "无法执行",
                    "执行失败",
                    "崩溃",
                    "Gateway failed",
                    "调用Gataway_2d失败",
                    "提取路径信息出错",  // 新增：路径提取错误
                    "路径匹配失败",      // 新增：路径匹配错误
                    "预检查失败",        // 新增：预检查错误
                    "文件规则不匹配",     // 新增：文件规则错误
                    "文件解析超时",      // 新增：文件解析超时错误
                    "处理超时",          // 新增：处理超时错误
                    "超时"               // 新增：超时错误
        };

                // 定义非致命错误关键词（不影响主要输出，处理可以继续）
                string[] nonFatalErrors = {
                    "DLL文件不存在",
                    "Could not load file",
                    "无法找到文件",
                    "Exception calling",
                    "Build-SAGAndOtherInfoTemplate"
        };

                // 从后往前扫描日志
                for (int i = logLines.Length - 1; i >= 0; i--)
                {
                    string line = logLines[i];

                    // 检查"处理文件结束"标记
                    if (line.Contains("处理文件结束"))
                        hasProcessEnd = true;

                    // 检查输出文件生成
                    if (line.Contains("Output\\") && outputExtensions.Any(ext => line.Contains(ext)))
                        hasOutputFiles = true;

                    // 错误分类（使用else-if确保优先级）
                    if (line.Contains("[error]"))
                    {
                        // 先检查是否为致命错误
                        if (fatalErrors.Any(fatal => line.Contains(fatal)))
                        {
                            hasFatalError = true;

                            // 特定错误类型标记
                            if (line.Contains("Get-WmiObject") || line.Contains("Gataway_2d"))
                            {
                                hasGatewayError = true;
                            }
                            else if (line.Contains("提取路径信息出错") || line.Contains("路径匹配失败"))
                            {
                                hasPathExtractionError = true;
                            }
                            else if (line.Contains("文件解析超时") || line.Contains("处理超时") || line.Contains("超时"))
                            {
                                hasTimeoutError = true;  // 标记超时错误
                            }
                        }
                        // 再检查是否为非致命错误
                        else if (nonFatalErrors.Any(nonFatal => line.Contains(nonFatal)))
                        {
                            hasNonFatalError = true;
                        }
                    }
                }

                // 状态判断逻辑（按优先级排序）
                if (hasFatalError)
                {
                    if (hasGatewayError)
                        return "网关调用失败";  // 特定的致命错误类型
                    else if (hasPathExtractionError)
                        return "路径提取失败";  // 新增：路径提取错误
                    else if (hasTimeoutError)
                        return "处理超时";      // 新增：超时错误
                    else
                        return "处理失败";
                }
                else if (hasProcessEnd && hasOutputFiles && !hasNonFatalError)
                    return "处理成功";  // 完全成功
                else if (hasProcessEnd && hasOutputFiles && hasNonFatalError)
                    return "处理成功(有警告)";  // 主要功能成功，但有非致命错误
                else if (hasProcessEnd && !hasOutputFiles)
                    return "处理完成但无输出文件";
                else if (!hasProcessEnd && hasOutputFiles)
                    return "处理异常";
                else if (!hasProcessEnd && logLines.Last().Contains("[debug]"))
                    return "正在处理中";
                else if (!hasProcessEnd && logLines.Last().Contains("[info]"))
                    return "处理中";
                else
                    return "状态未知";
            }
            catch (Exception ex)
            {
                return $"读取失败: {ex.Message}";
            }
        }
        /// <summary>
        /// 获取日志错误详情
        /// </summary>
        public string GetErrorDetailsFromLog(string filePath)
        {
            try
            {
                string ID = GetFirstAnetStringFromPath(filePath);
                if (string.IsNullOrEmpty(ID))
                    return "无法获取项目ID";

                var project = ConfigHelper.GetProjectById(ID);
                if (project == null)
                    return "项目配置不存在";

                string logFilePath = GetLogFilePath(project, filePath);

                if (!File.Exists(logFilePath))
                    return "日志文件不存在";

                var errorLines = File.ReadAllLines(logFilePath)
                    .Where(line => line.Contains("[error]") || line.Contains("异常") || line.Contains("错误"))
                    .TakeLast(3)
                    .ToList();

                return errorLines.Count > 0 ? string.Join("; ", errorLines) : "无详细错误信息";
            }
            catch (Exception ex)
            {
                return $"获取错误信息失败：{ex.Message}";
            }
        }

        /// <summary>
        /// 格式化文件大小
        /// </summary>
        public string FormatFileSizeSimple(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int counter = 0;
            decimal number = bytes;

            while (Math.Round(number / 1024) >= 1)
            {
                number /= 1024;
                counter++;
            }

            return $"{number:n1} {suffixes[counter]}";
        }

        /// <summary>
        /// 处理CSV特殊字符
        /// </summary>
        public string EscapeCsvValue(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
            {
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }
            return value;
        }

        /// <summary>
        /// 生成日志文件路径，保留 DataFolder 下的相对目录结构。
        /// 例：DataFolder\A\B\xxx.dwg → LogFolder\A\B\xxx.dwg.log
        /// 避免不同目录下同名文件的日志互相覆盖。
        /// </summary>
        public static string GetLogFilePath(Project project, string sourceFilePath)
        {
            string fileName = Path.GetFileName(sourceFilePath);
            string? sourceDir = Path.GetDirectoryName(sourceFilePath);
            if (string.IsNullOrEmpty(sourceDir)) return Path.Combine(project.LogFolder, fileName + ".log");

            string relativeDir = Path.GetRelativePath(project.DataFolder, sourceDir);
            if (relativeDir == ".") return Path.Combine(project.LogFolder, fileName + ".log");
            return Path.Combine(project.LogFolder, relativeDir, fileName + ".log");
        }

        /// <summary>
        /// 提取ANET_开头的项目ID
        /// </summary>
        public static string GetFirstAnetStringFromPath(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                return null;

            string[] parts = filePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (parts.Length > 0)
            {
                parts[parts.Length - 1] = Path.GetFileNameWithoutExtension(parts[parts.Length - 1]);
            }

            foreach (string part in parts)
            {
                if (part.StartsWith("ANET_"))
                {
                    return part;
                }
            }

            return null;
        }
        /// <summary>
        /// 获取所有解析错误的文件路径
        /// </summary>
        /// <param name="rootPath"></param>
        /// <returns></returns>
        public List<string> GetAllFailedFilePaths(string rootPath)
        {
            var failedFilePaths = new List<string>();

            try
            {
                // 获取所有文件路径
                var allFilePaths = GetAllFilePaths(rootPath);

                if (allFilePaths.Count == 0)
                {
                    Console.WriteLine("所选文件夹及子文件夹中未找到任何文件");
                    return failedFilePaths;
                }

                // 并行处理以提高性能（对于大量文件）
                var lockObject = new object();

                Parallel.ForEach(allFilePaths, filePath =>
                {
                    try
                    {
                        string processStatus = GetFileProcessStatus(filePath);

                        // 判断是否为失败状态（根据您现有的状态判断逻辑）
                        if (IsFailedStatus(processStatus))
                        {
                            lock (lockObject)
                            {
                                failedFilePaths.Add(filePath);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // 记录错误但继续处理其他文件
                        Console.WriteLine($"处理文件 {filePath} 时出错: {ex.Message}");

                        // 如果状态获取失败，也视为失败文件
                        lock (lockObject)
                        {
                            failedFilePaths.Add(filePath);
                        }
                    }
                });

                Console.WriteLine($"找到 {failedFilePaths.Count} 个解析失败的文件");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取失败文件路径时发生错误: {ex.Message}");
            }

            return failedFilePaths;
        }

        /// <summary>
        /// 判断处理状态是否为失败状态
        /// </summary>
        /// <param name="processStatus">处理状态字符串</param>
        /// <returns>是否为失败状态</returns>
        private static bool IsFailedStatus(string processStatus)
        {
            if (string.IsNullOrEmpty(processStatus))
                return true;

            // 定义失败状态的标识词（排除成功和有警告的状态）
            var failedIndicators = new[]
            {
        "处理失败",
        "网关调用失败",        // 特定的致命错误
        "路径提取失败",        // 新增：路径提取错误
        "错误",
        "异常",
        "失败",
        "状态获取失败",
        "无匹配项目ID",
        "项目配置不存在",
        "无日志文件",
        "读取失败",
        "处理异常",
        "处理完成但无输出文件", // 视为失败，因为没有产出
        "处理中",              // 未完成的状态视为需要重新处理
        "正在处理中",          // 未完成的状态视为需要重新处理
        "状态未知"
    };

            // 定义成功状态的标识词（即使有警告也视为成功）
            var successIndicators = new[]
            {
        "处理成功",
        "处理成功(有警告)"     // 有警告但主要功能成功，不视为失败
    };

            // 如果是成功状态，返回false
            if (successIndicators.Any(success =>
                processStatus.Contains(success, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            // 检查是否为失败状态
            return failedIndicators.Any(indicator =>
                processStatus.Contains(indicator, StringComparison.OrdinalIgnoreCase));
        }
        /// <summary>
        /// 清空log文件，若有文件则清除，没有则新建
        /// </summary>
        /// <param name="logFilePath"></param>
        /// <returns></returns>
        public bool ClearOrCreateLogFile(string logFilePath)
        {
            try
            {
                // 确保目录存在
                string directory = Path.GetDirectoryName(logFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // 检查文件是否存在
                bool fileExists = File.Exists(logFilePath);

                if (fileExists)
                {
                    // 先删除现有文件
                    File.Delete(logFilePath);
                }
                // 创建新文件（写入空内容）
                File.WriteAllText(logFilePath, string.Empty);

                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        #endregion
    }

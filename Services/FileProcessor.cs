using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Timers; // 注意：使用这个 Timer，而不是 Windows.Forms 的

namespace 重构DPC
{
    /// <summary>
    /// 文件监控处理器：整合目录树构建、文件系统实时监控、PowerShell 批量解析调度
    /// </summary>
    public class FileProcessor : IDisposable
    {
        /// <summary>多正则文件处理引擎（负责正则匹配与 PowerShell 脚本执行）</summary>
        private readonly MultiRegexFileProcessor _coreProcessor = new MultiRegexFileProcessor();
        /// <summary>文件系统监控器列表（每个启用的项目一个监控器）</summary>
        private readonly List<FileSystemWatcher> _watchers = new List<FileSystemWatcher>();
        /// <summary>解析任务的取消令牌源</summary>
        private CancellationTokenSource? _parseCts;
        /// <summary>防抖计时器（500ms），避免短时间内频繁触发目录刷新</summary>
        private System.Timers.Timer? _debounceTimer;

        /// <summary>是否正在监控文件变更</summary>
        public bool IsMonitoring { get; private set; } = false;
        /// <summary>目录结构发生变化时触发，通知 UI 刷新 TreeView</summary>
        public event EventHandler? DirectoryChanged;
        /// <summary>文件解析进度更新时触发，通知 UI 显示当前处理的文件名</summary>
        public event EventHandler<string>? ParsingProgress;

        /// <summary>
        /// 构造函数：初始化防抖计时器（500ms 延迟，到期触发目录刷新事件）
        /// </summary>
        public FileProcessor()
        {
            _debounceTimer = new System.Timers.Timer(500);
            _debounceTimer.AutoReset = false;
            _debounceTimer.Elapsed += (s, e) =>
            {
                try { DirectoryChanged?.Invoke(this, EventArgs.Empty); }
                catch { /* 防止未处理异常导致定时器停止 */ }
            };
        }

        #region 监控逻辑控制 (单按钮调用入口)

        /// <summary>
        /// 启动文件夹监控（仅 FileSystemWatcher，不启动扫描循环）。
        /// 程序启动时调用，无需用户手动触发。
        /// </summary>
        public void StartWatching()
        {
            if (_watchers.Count > 0) return; // 已经启动

            var config = ConfigHelper.LoadConfig();
            foreach (var project in config.Projects.Where(p => p.Enabled))
            {
                if (!Directory.Exists(project.DataFolder)) continue;

                var watcher = new FileSystemWatcher(project.DataFolder)
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite,
                    EnableRaisingEvents = true,
                    InternalBufferSize = 64 * 1024
                };

                watcher.Created += (s, e) => { _debounceTimer?.Stop(); _debounceTimer?.Start(); };
                watcher.Deleted += (s, e) => { _debounceTimer?.Stop(); _debounceTimer?.Start(); };
                watcher.Renamed += (s, e) => { _debounceTimer?.Stop(); _debounceTimer?.Start(); };

                _watchers.Add(watcher);
            }
        }

        /// <summary>
        /// 启动监控 + 扫描：文件夹监控 + 自动解析扫描
        /// </summary>
        public void StartMonitoringFromXml()
        {
            if (IsMonitoring) return;

            StartWatching();
            IsMonitoring = true;

            Task.Run(RunPeriodicScanLoopAsync).ContinueWith(t =>
            {
                if (t.IsFaulted)
                {
                    ParsingProgress?.Invoke(this, $"扫描异常: {t.Exception?.InnerException?.Message}");
                }
            }, TaskScheduler.Default);
        }

        /// <summary>
        /// 停止扫描循环（保留文件夹监控）
        /// </summary>
        public void StopScanLoop()
        {
            CancelParsing();
            IsMonitoring = false;
        }

        /// <summary>
        /// 停止所有：文件夹监控 + 扫描循环
        /// </summary>
        public void StopMonitoring()
        {
            foreach (var w in _watchers)
            {
                w.EnableRaisingEvents = false;
                w.Dispose();
            }
            _watchers.Clear();

            CancelParsing();
            IsMonitoring = false;
        }

        #endregion

        #region 核心解析逻辑 (ProcessMissingFiles)

        /// <summary>
        /// 扫描循环：启动时立即全量扫描所有项目，之后按各项目配置的间隔周期性扫描。
        /// 每次循环前强制重新读取配置文件，支持不关闭程序热修改扫描间隔。
        /// </summary>
        private async Task RunPeriodicScanLoopAsync()
        {
            _parseCts?.Cancel();
            _parseCts?.Dispose();
            _parseCts = new CancellationTokenSource();
            var token = _parseCts.Token;

            var lastScanTimes = new Dictionary<string, DateTime>();

            try
            {
                // === 阶段一：初始全量扫描，所有启用项目都扫一遍 ===
                {
                    ParsingProgress?.Invoke(this, "扫描已启动");
                    var config = ConfigHelper.ReloadConfig();
                    foreach (var project in config.Projects.Where(p => p.Enabled))
                    {
                        if (token.IsCancellationRequested) break;
                        if (!Directory.Exists(project.DataFolder)) continue;

                        ParsingProgress?.Invoke(this, $"[{project.ID}] 初始扫描...");
                        await ProcessFilesInDirectoryCore(project, project.DataFolder, token);
                        lastScanTimes[project.ID] = DateTime.Now;
                    }
                }

                // === 阶段二：周期性扫描，只扫配置了 ScanIntervalMinutes > 0 的项目 ===
                while (!token.IsCancellationRequested)
                {
                    var config = ConfigHelper.ReloadConfig();
                    var now = DateTime.Now;
                    double minWaitMinutes = double.MaxValue;

                    foreach (var project in config.Projects.Where(p => p.Enabled))
                    {
                        if (token.IsCancellationRequested) break;
                        if (!Directory.Exists(project.DataFolder)) continue;

                        int interval = project.ScanIntervalMinutes;
                        if (interval <= 0) continue;

                        lastScanTimes.TryGetValue(project.ID, out var lastScan);
                        if ((now - lastScan).TotalMinutes >= interval)
                        {
                            ParsingProgress?.Invoke(this, $"[{project.ID}] 周期扫描...");
                            await ProcessFilesInDirectoryCore(project, project.DataFolder, token);
                            lastScanTimes[project.ID] = DateTime.Now;
                            now = DateTime.Now;
                        }

                        double remaining = interval - (now - lastScanTimes[project.ID]).TotalMinutes;
                        if (remaining < minWaitMinutes)
                            minWaitMinutes = remaining;
                    }

                    if (minWaitMinutes >= int.MaxValue - 1)
                    {
                        ParsingProgress?.Invoke(this, "所有项目均未配置扫描间隔，仅执行初次扫描");
                        break;
                    }

                    double waitMs = Math.Max(minWaitMinutes * 60 * 1000, 10_000);
                    ParsingProgress?.Invoke(this, $"下次扫描将在 {minWaitMinutes:F1} 分钟后...");

                    try
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(waitMs), token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                _parseCts?.Dispose();
                _parseCts = null;
                ParsingProgress?.Invoke(this, "扫描任务已结束");
            }
        }

        /// <summary>
        /// 取消当前正在执行的解析任务
        /// </summary>
        public void CancelParsing() => _parseCts?.Cancel();

        /// <summary>
        /// 扫描指定目录下所有无日志文件（未处理/处理失败），执行正则匹配与 PowerShell 解析
        /// </summary>
        /// <param name="targetPath">用户选中的目录路径</param>
        public async Task ProcessMissingFilesInDirectory(string targetPath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(targetPath) || !Directory.Exists(targetPath))
                return;

            string projectId = FileProcessorHelper.GetFirstAnetStringFromPath(targetPath);
            if (string.IsNullOrEmpty(projectId))
                return;

            var project = ConfigHelper.GetProjectById(projectId);
            if (project == null)
                return;

            try
            {
                await ProcessFilesInDirectoryCore(project, targetPath, cancellationToken);
            }
            catch (OperationCanceledException) { }
            finally
            {
                ParsingProgress?.Invoke(this, "继续执行完成");
                DirectoryChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 核心方法：惰性扫描目录，边遍历边处理，避免扫描阶段长时间阻塞。
        /// </summary>
        private async Task ProcessFilesInDirectoryCore(Project project, string directory, CancellationToken token)
        {
            ParsingProgress?.Invoke(this, "正在扫描文件...");

            foreach (var filePath in Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories))
            {
                if (token.IsCancellationRequested) break;

                string fileName = Path.GetFileName(filePath);
                string logFilePath = FileProcessorHelper.GetLogFilePath(project, filePath);

                if (!IsProcessingSuccessful(logFilePath))
                {
                    var matchedResults = _coreProcessor.MatchSingleFile(project, filePath);
                    var match = matchedResults.FirstOrDefault();

                    if (match != null)
                    {
                        ParsingProgress?.Invoke(this, $"正在解析: {fileName}");
                        var result = await _coreProcessor.ExecutePowerShellScriptAsync(
                            match, project.ID, project, token);
                        if (!result.Success)
                        {
                            ParsingProgress?.Invoke(this, $"解析失败: {fileName} - {result.ScriptOutput}");
                        }
                    }
                }
            }
        }

        private static bool IsProcessingSuccessful(string logFilePath)
        {
            if (!File.Exists(logFilePath))
                return false;

            try
            {
                string content = File.ReadAllText(logFilePath);
                if (string.IsNullOrWhiteSpace(content))
                    return false;

                bool hasProcessEnd = content.Contains("处理文件结束");
                bool hasOutput    = content.Contains("Output\\");
                bool hasError     = content.Contains("[error]");

                return hasProcessEnd && hasOutput && !hasError;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region 目录树数据获取 (由 FileProcessorHelper 迁移而来)

        /// <summary>
        /// 从 XML 配置获取所有项目的目录结构数据，供 TreeView 展示
        /// </summary>
        public List<TreeNodeData> GetProjectDirectoryStructure()
        {
            var treeNodeDatas = new List<TreeNodeData>();
            var config = ConfigHelper.LoadConfig();

            foreach (var project in config.Projects)
            {
                var rootNode = new TreeNodeData { NodeName = project.ID, Tag = "Project: " + project.ID };

                if (Directory.Exists(project.DataFolder))
                {
                    var dataNode = new TreeNodeData
                    {
                        NodeName = "DataFolder: " + Path.GetFileName(project.DataFolder.TrimEnd('\\')),
                        Tag = project.DataFolder
                    };
                    dataNode.ChildNodes.AddRange(GetSubDirectoryDatas(project.DataFolder));
                    rootNode.ChildNodes.Add(dataNode);
                }
                treeNodeDatas.Add(rootNode);
            }
            return treeNodeDatas;
        }

        /// <summary>
        /// 递归获取指定路径下的所有子目录节点数据
        /// </summary>
        private List<TreeNodeData> GetSubDirectoryDatas(string parentPath)
        {
            var list = new List<TreeNodeData>();
            try
            {
                foreach (string dir in Directory.GetDirectories(parentPath))
                {
                    var node = new TreeNodeData { NodeName = Path.GetFileName(dir), Tag = dir };
                    node.ChildNodes.AddRange(GetSubDirectoryDatas(dir));
                    list.Add(node);
                }
            }
            catch (UnauthorizedAccessException)
            {
                // 无权限访问的目录跳过
            }
            catch (PathTooLongException)
            {
                // 路径过长的目录跳过
            }
            catch (DirectoryNotFoundException)
            {
                // 目录已被删除，跳过
            }
            catch (IOException)
            {
                // I/O 异常，跳过
            }
            return list;
        }

        #endregion

        /// <summary>
        /// 释放资源：停止所有文件监控并销毁防抖计时器
        /// </summary>
        public void Dispose()
        {
            StopMonitoring();
            _debounceTimer?.Dispose();
        }
    }
}

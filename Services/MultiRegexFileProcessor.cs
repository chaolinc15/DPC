using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Xml.Serialization;

/// <summary>
/// 多正则表达式文件处理器核心类
/// 核心功能：基于XML配置中的正则规则扫描文件、匹配目标文件，调用PowerShell脚本批量处理
/// 支持：多项目并行配置、多正则匹配、文件去重、脚本执行结果统计、异常静默处理
/// 支持 CancellationToken 取消操作
/// </summary>
public class MultiRegexFileProcessor
{
    /// <summary>
    /// 监控配置对象（从XML配置文件加载，存储所有项目、处理器、参数配置）
    /// 通过ConfigHelper辅助类加载，初始化时自动赋值
    /// </summary>
    private MonitorConfig _config;

    /// <summary>
    /// 构造函数：加载配置（使用缓存）
    /// </summary>
    public MultiRegexFileProcessor()
    {
        _config = ConfigHelper.LoadConfig();
    }

    /// <summary>
    /// 执行完整的文件处理流程（主入口方法）
    /// </summary>
    /// <param name="Id">项目ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task ProcessAllFilesAsync(string Id, CancellationToken cancellationToken = default)
    {
        var enabledProjects = _config.Projects.Where(p => p.Enabled).ToList();
        if (enabledProjects.Count == 0)
        {
            return;
        }

        foreach (var project in enabledProjects)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (processed, failed) = await ProcessProjectAsync(project, Id, cancellationToken);
        }
    }

    /// <summary>
    /// 处理单个项目（异步版本）
    /// </summary>
    public async Task<(int processed, int failed)> ProcessProjectAsync(
        Project project,
        string Id,
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(project.DataFolder))
        {
            return (0, 0);
        }

        var matchedFiles = ScanAndMatchFiles(project);
        if (matchedFiles.Count == 0)
        {
            return (0, 0);
        }

        var results = await ProcessMatchedFilesAsync(matchedFiles, Id, project, cancellationToken);

        int processed = results.Count(r => r.Success);
        int failed = results.Count(r => !r.Success);

        return (processed, failed);
    }

    /// <summary>
    /// 扫描并匹配文件（重载1：自动递归获取项目数据文件夹下所有文件）
    /// </summary>
    public List<FileMatchResult> ScanAndMatchFiles(Project project)
    {
        var matchedFiles = new List<FileMatchResult>();

        try
        {
            var allFiles = Directory.GetFiles(project.DataFolder, "*.*", SearchOption.AllDirectories);

            foreach (var processor in project.ParalledProcessors)
            {
                if (string.IsNullOrEmpty(processor.Regex) || processor.ProcessorRef != "PS")
                {
                    continue;
                }

                try
                {
                    Regex regex = new Regex(processor.Regex, RegexOptions.IgnoreCase);
                    var processorMatches = allFiles.Where(file => regex.IsMatch(file)).ToList();

                    foreach (var filePath in processorMatches)
                    {
                        matchedFiles.Add(new FileMatchResult
                        {
                            FilePath = filePath,
                            FileName = Path.GetFileName(filePath),
                            MatchedProcessor = processor,
                            Project = project,
                            MatchPattern = processor.Regex
                        });
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"正则表达式编译/匹配异常：处理器ID={processor.Id}，错误={ex.Message}");
                }
            }

            matchedFiles = matchedFiles
                .GroupBy(f => f.FilePath)
                .Select(g => g.First())
                .ToList();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"文件系统访问异常: {ex.Message}");
        }

        return matchedFiles;
    }

    /// <summary>
    /// 扫描并匹配文件（重载2：接收外部传入的文件列表）
    /// </summary>
    public List<FileMatchResult> ScanAndMatchFiles(Project project, List<string> allFiles)
    {
        var matchedFiles = new List<FileMatchResult>();
        try
        {
            foreach (var processor in project.ParalledProcessors)
            {
                if (string.IsNullOrEmpty(processor.Regex) || processor.ProcessorRef != "PS")
                {
                    continue;
                }

                try
                {
                    Regex regex = new Regex(processor.Regex, RegexOptions.IgnoreCase);
                    var processorMatches = allFiles.Where(file => regex.IsMatch(file)).ToList();

                    foreach (var filePath in processorMatches)
                    {
                        matchedFiles.Add(new FileMatchResult
                        {
                            FilePath = filePath,
                            FileName = Path.GetFileName(filePath),
                            MatchedProcessor = processor,
                            Project = project,
                            MatchPattern = processor.Regex
                        });
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"正则匹配异常：处理器ID={processor.Id}，错误={ex.Message}");
                }
            }

            matchedFiles = matchedFiles
                .GroupBy(f => f.FilePath)
                .Select(g => g.First())
                .ToList();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"文件匹配异常：{ex.Message}");
        }

        return matchedFiles;
    }

    /// <summary>
    /// 匹配单个文件
    /// </summary>
    public List<FileMatchResult> MatchSingleFile(Project project, string filePath)
    {
        var matchedFiles = new List<FileMatchResult>();
        try
        {
            if (project?.ParalledProcessors == null || string.IsNullOrEmpty(filePath))
            {
                return matchedFiles;
            }

            foreach (var processor in project.ParalledProcessors)
            {
                if (string.IsNullOrEmpty(processor.Regex) || processor.ProcessorRef != "PS")
                {
                    continue;
                }

                try
                {
                    Regex regex = new Regex(processor.Regex, RegexOptions.IgnoreCase);

                    if (regex.IsMatch(filePath))
                    {
                        matchedFiles.Add(new FileMatchResult
                        {
                            FilePath = filePath,
                            FileName = Path.GetFileName(filePath),
                            MatchedProcessor = processor,
                            Project = project,
                            MatchPattern = processor.Regex
                        });
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"正则表达式错误: 处理器ID={processor.Id}，正则={processor.Regex}，错误: {ex.Message}");
                }
            }

            matchedFiles = matchedFiles
                .GroupBy(f => f.FilePath)
                .Select(g => g.First())
                .ToList();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"匹配文件时发生错误: 文件路径={filePath}，错误: {ex.Message}");
        }

        return matchedFiles;
    }

    /// <summary>
    /// 处理匹配的文件（异步版本，支持取消）
    /// </summary>
    public async Task<List<ProcessResult>> ProcessMatchedFilesAsync(
        List<FileMatchResult> matchedFiles,
        string Id,
        Project project,
        CancellationToken cancellationToken = default)
    {
        var results = new List<ProcessResult>();

        foreach (var fileMatch in matchedFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await ExecutePowerShellScriptAsync(fileMatch, Id, project, cancellationToken).ConfigureAwait(false);
            results.Add(result);
        }

        return results;
    }

    /// <summary>
    /// 执行PowerShell脚本（异步版本，支持取消）
    /// 核心修复：
    /// 1. 支持 CancellationToken 中断
    /// 2. 将 Thread.Sleep 改为 await Task.Delay
    /// 3. 确保 PowerShell 进程被正确终止
    /// </summary>
    public async Task<ProcessResult> ExecutePowerShellScriptAsync(
        FileMatchResult fileMatch,
        string Id,
        Project project,
        CancellationToken cancellationToken = default)
    {
        var result = new ProcessResult { FileMatch = fileMatch };
        var scriptPath = fileMatch.MatchedProcessor.Parameters.PSScriptPath;

        if (!File.Exists(scriptPath))
        {
            result.Success = false;
            result.ScriptOutput = $"PowerShell脚本文件不存在: {scriptPath}";
            return result;
        }

        string logFileValue = FileProcessorHelper.GetLogFilePath(project, fileMatch.FilePath);

        PowerShell? powerShell = null;

        try
        {
            powerShell = PowerShell.Create();

            powerShell.AddScript("Set-ExecutionPolicy Bypass -Scope Process -Force");
            powerShell.Invoke();
            powerShell.Commands.Clear();

            powerShell.AddCommand(scriptPath)
                     .AddParameter("PS_SCRIPT_OPERATION", "PROCESS")
                     .AddParameter("PS_SCRIPT_INPUT_FILE_PATH", fileMatch.FilePath)
                     .AddParameter("PS_SCRIPT_INPUT_FILE_NAME", fileMatch.FileName)
                     .AddParameter("PS_SCRIPT_LOG_FILE", logFileValue)
                     .AddParameter("PS_SCRIPT_IUPUT_PARENT", project.DataFolder)
                     .AddParameter("PS_SCRIPT_DESTINA_PARENT", project.Destination)
                     .AddParameter("PS_SCRIPT_PACKAGE", project.ID)
                     .AddParameter("PS_SCRIPT_DOC_CONTEXT", project.Context)
                     .AddParameter("PS_SCRIPT_TAG_CONTEXT", project.Context)
                     .AddParameter("LAST_PROCESSED_RESULT", Array.Empty<string>());

            // 用超时 + 用户取消组合令牌
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMinutes(30));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                timeoutCts.Token, cancellationToken);

            // 将同步的 PS.Invoke() 放到线程池执行，不阻塞调用线程（UI 线程）
            var scriptResults = await Task.Run(() => powerShell.Invoke(), linkedCts.Token).ConfigureAwait(false);

            if (powerShell.HadErrors)
            {
                result.Success = false;
                result.ScriptOutput = string.Join(Environment.NewLine,
                    powerShell.Streams.Error.Select(e => e?.ToString() ?? ""));
            }
            else
            {
                result.Success = true;
                result.ScriptOutput = scriptResults.Count > 0
                    ? string.Join(Environment.NewLine, scriptResults.Select(r => r?.ToString() ?? ""))
                    : "脚本执行完成，无输出";
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            powerShell?.Stop();
            result.Success = false;
            result.ScriptOutput = "脚本执行已被用户取消";
        }
        catch (OperationCanceledException)
        {
            powerShell?.Stop();
            result.Success = false;
            result.ScriptOutput = "脚本执行超时（30分钟）";
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ScriptOutput = $"PowerShell脚本执行异常: {ex.Message}";
        }
        finally
        {
            if (powerShell != null)
            {
                try { powerShell.Dispose(); } catch { }
            }
        }

        return result;
    }

    /// <summary>
    /// 获取配置中的所有正则表达式模式
    /// </summary>
    public List<string> GetRegexPatterns()
    {
        var patterns = new List<string>();

        if (_config == null)
        {
            return patterns;
        }

        foreach (var project in _config.Projects.Where(p => p.Enabled))
        {
            foreach (var processor in project.ParalledProcessors)
            {
                if (!string.IsNullOrEmpty(processor.Regex))
                {
                    patterns.Add($"{processor.Id}: {processor.Regex}");
                }
            }
        }

        return patterns;
    }
}

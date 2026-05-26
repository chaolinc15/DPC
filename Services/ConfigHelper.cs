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
/// 配置加载辅助类（静态类）
/// 核心修复：添加配置缓存，避免每次调用都读取文件
/// </summary>
public static class ConfigHelper
{
    private static MonitorConfig _cachedConfig;
    private static readonly object _lock = new object();
    private static DateTime _lastLoadTime = DateTime.MinValue;
    private static string _lastConfigPath;

    /// <summary>
    /// 加载XML配置文件并反序列化为MonitorConfig对象
    /// 支持缓存，默认缓存有效期 5 分钟
    /// </summary>
    /// <param name="configPath">配置文件路径</param>
    /// <param name="forceReload">是否强制重新加载（忽略缓存）</param>
    /// <returns>反序列化后的MonitorConfig配置对象</returns>
    public static MonitorConfig LoadConfig(
        string configPath = @"D:\DPConfig\UIPConfiguration.xml",
        bool forceReload = false)
    {
        // 检查缓存是否有效（5分钟内，同一路径）
        if (!forceReload &&
            _cachedConfig != null &&
            _lastConfigPath == configPath &&
            (DateTime.Now - _lastLoadTime).TotalMinutes < 5)
        {
            return _cachedConfig;
        }

        lock (_lock)
        {
            // 双重检查
            if (!forceReload &&
                _cachedConfig != null &&
                _lastConfigPath == configPath &&
                (DateTime.Now - _lastLoadTime).TotalMinutes < 5)
            {
                return _cachedConfig;
            }

            if (!File.Exists(configPath))
                throw new FileNotFoundException($"配置文件未找到: {configPath}");

            var config = new MonitorConfig();

            var doc = XDocument.Load(configPath);
            var root = doc.Root;

            var projectsElement = root!.Element("Projects");
            if (projectsElement != null)
            {
                foreach (var projectElement in projectsElement.Elements("Project"))
                {
                    var project = new Project
                    {
                        ID = projectElement.Element("ID")?.Value,
                        DataFolder = projectElement.Element("DataFolder")?.Value,
                        Enabled = bool.Parse(projectElement.Element("Enabled")?.Value ?? "false"),
                        LogFolder = projectElement.Element("LogFolder")?.Value,
                        Destination = projectElement.Element("Destination")?.Value,
                        Regex = projectElement.Element("Regex")?.Value,
                        Context = projectElement.Element("Context")?.Value,
                        ScanIntervalMinutes = int.TryParse(projectElement.Element("ScanIntervalMinutes")?.Value, out var mins) ? mins : 0
                    };

                    var paralledProcessorsElement = projectElement.Element("ParalledProcessors");
                    if (paralledProcessorsElement != null)
                    {
                        foreach (var processorElement in paralledProcessorsElement.Elements("Processor"))
                        {
                            var processor = new Processor
                            {
                                Id = processorElement.Attribute("Id")?.Value,
                                Regex = processorElement.Attribute("Regex")?.Value,
                                ProcessorRef = processorElement.Attribute("ProcessorRef")?.Value
                            };

                            var parametersElement = processorElement.Element("Parameters");
                            if (parametersElement != null)
                            {
                                processor.Parameters = new Parameters();

                                var parametersType = typeof(Parameters);
                                foreach (var attribute in parametersElement.Attributes())
                                {
                                    var property = parametersType.GetProperty(attribute.Name.LocalName);
                                    if (property != null && property.CanWrite)
                                    {
                                        property.SetValue(processor.Parameters, attribute.Value);
                                    }
                                }
                            }

                            project.ParalledProcessors.Add(processor);
                        }
                    }

                    config.Projects.Add(project);
                }
            }

            // 更新缓存
            _cachedConfig = config;
            _lastLoadTime = DateTime.Now;
            _lastConfigPath = configPath;

            return config;
        }
    }

    /// <summary>
    /// 刷新配置缓存（强制重新加载）
    /// </summary>
    public static MonitorConfig ReloadConfig(string configPath = @"D:\DPConfig\UIPConfiguration.xml")
    {
        return LoadConfig(configPath, forceReload: true);
    }

    /// <summary>
    /// 清除配置缓存
    /// </summary>
    public static void ClearCache()
    {
        lock (_lock)
        {
            _cachedConfig = null;
            _lastLoadTime = DateTime.MinValue;
            _lastConfigPath = null;
        }
    }

    /// <summary>
    /// 根据项目ID查询项目配置（使用缓存）
    /// </summary>
    public static Project? GetProjectById(string projectId)
    {
        var config = LoadConfig();
        return config.Projects.FirstOrDefault(p => p.ID == projectId);
    }
}
using System;
using System.Xml;
using System.Xml.Serialization;
using System.Collections.Generic;

/// <summary>
/// 处理器参数配置类（用于存储处理器所需的参数信息）
/// 通常与Processor类关联，包含执行脚本的路径等配置
/// </summary>
public class Parameters
{
    /// <summary>
    /// PowerShell脚本的路径（处理器执行的脚本文件路径）
    /// 以XML属性形式序列化
    /// </summary>
    [XmlAttribute]
    public string PSScriptPath { get; set; }
}

/// <summary>
/// 并行处理器配置类（定义单个并行处理器的基本信息和关联参数）
/// 用于项目中配置的并行处理单元，包含匹配规则和引用信息
/// </summary>
public class Processor
{
    /// <summary>
    /// 处理器唯一标识ID（用于区分不同处理器）
    /// 以XML属性形式序列化
    /// </summary>
    [XmlAttribute]
    public string Id { get; set; }

    /// <summary>
    /// 用于匹配文件的正则表达式（处理器筛选目标文件的规则）
    /// 以XML属性形式序列化
    /// </summary>
    [XmlAttribute]
    public string Regex { get; set; }

    /// <summary>
    /// 引用的处理器ID（可能指向其他处理器的关联配置）
    /// 以XML属性形式序列化
    /// </summary>
    [XmlAttribute]
    public string ProcessorRef { get; set; }

    /// <summary>
    /// 处理器关联的参数配置（包含脚本路径等执行所需参数）
    /// 以XML子元素形式序列化
    /// </summary>
    [XmlElement]
    public Parameters Parameters { get; set; }
}

/// <summary>
/// 项目配置类（存储单个项目的核心配置信息）
/// 包含数据路径、日志路径、启用状态、处理器列表等关键信息
/// </summary>
public class Project
{
    /// <summary>
    /// 项目唯一标识ID（用于区分不同项目）
    /// 以XML子元素形式序列化
    /// </summary>
    [XmlElement("ID")]
    public string ID { get; set; }

    /// <summary>
    /// 数据文件夹路径（项目处理的源文件存放目录）
    /// 以XML子元素形式序列化
    /// </summary>
    [XmlElement("DataFolder")]
    public string DataFolder { get; set; }

    /// <summary>
    /// 项目是否启用（true：启用处理；false：禁用处理）
    /// 以XML子元素形式序列化
    /// </summary>
    [XmlElement("Enabled")]
    public bool Enabled { get; set; }

    /// <summary>
    /// 日志文件夹路径（项目处理过程中生成的日志文件存放目录）
    /// 以XML子元素形式序列化
    /// </summary>
    [XmlElement("LogFolder")]
    public string LogFolder { get; set; }

    /// <summary>
    /// 目标文件夹路径（处理完成后的文件存放目录）
    /// 以XML子元素形式序列化
    /// </summary>
    [XmlElement("Destination")]
    public string Destination { get; set; }

    /// <summary>
    /// 项目级别的正则表达式（用于筛选该项目下的文件）
    /// 以XML子元素形式序列化
    /// </summary>
    [XmlElement("Regex")]
    public string Regex { get; set; }

    /// <summary>
    /// 项目上下文信息（可能用于存储项目相关的附加说明或配置）
    /// 以XML子元素形式序列化
    /// </summary>
    [XmlElement("Context")]
    public string Context { get; set; }

    /// <summary>
    /// 周期性扫描间隔（分钟）。0 或不设置表示仅启动时扫描一次。
    /// 每次扫描前重新读取此值，支持不重启程序热修改。
    /// </summary>
    [XmlElement("ScanIntervalMinutes")]
    public int ScanIntervalMinutes { get; set; }

    /// <summary>
    /// 并行处理器列表（该项目包含的所有并行处理器配置）
    /// 以XML数组形式序列化，子元素为Processor
    /// </summary>
    [XmlArray("ParalledProcessors")]
    [XmlArrayItem("Processor")]
    public List<Processor> ParalledProcessors { get; set; } = new List<Processor>();
}

/// <summary>
/// 监控配置根节点类（整个配置文件的根元素）
/// 包含所有项目的配置信息，是XML序列化/反序列化的入口
/// </summary>
[XmlRoot("MonitorConfig")] // 指定XML根节点名称为"MonitorConfig"
public class MonitorConfig
{
    /// <summary>
    /// 所有项目的配置列表（系统中所有项目的集合）
    /// 以XML数组形式序列化，子元素为Project
    /// </summary>
    [XmlArray("Projects")]
    [XmlArrayItem("Project")]
    public List<Project> Projects { get; set; } = new List<Project>();
}

/// <summary>
/// 文件匹配结果类（记录文件与处理器的匹配信息）
/// 用于存储文件被哪个处理器匹配、匹配规则等信息
/// </summary>
public class FileMatchResult
{
    /// <summary>
    /// 匹配文件的完整路径（包含目录的绝对路径）
    /// </summary>
    public string FilePath { get; set; }

    /// <summary>
    /// 匹配文件的名称（不含路径，含扩展名）
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// 匹配到的处理器（该文件被哪个处理器筛选出来）
    /// </summary>
    public Processor MatchedProcessor { get; set; }

    /// <summary>
    /// 关联的项目（该文件所属的项目配置）
    /// </summary>
    public Project Project { get; set; }

    /// <summary>
    /// 匹配使用的正则表达式模式（实际用于匹配该文件的规则）
    /// </summary>
    public string MatchPattern { get; set; }
}

/// <summary>
/// 处理结果类（记录文件处理的最终结果信息）
/// 包含处理成功状态、输出信息及关联的匹配结果
/// </summary>
public class ProcessResult
{
    /// <summary>
    /// 处理是否成功（true：处理完成且无错误；false：处理失败）
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 脚本执行输出信息（处理器执行过程中产生的日志或结果文本）
    /// </summary>
    public string ScriptOutput { get; set; }

    /// <summary>
    /// 关联的文件匹配结果（该处理结果对应的文件匹配信息）
    /// </summary>
    public FileMatchResult FileMatch { get; set; }
}
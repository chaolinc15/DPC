# AVEVA 数据处理中心 — 产品说明文档

## 1. 产品简介

AVEVA 数据处理中心（DPC）是一款用于工程数据文件自动化批量处理的 Windows 桌面工具。它通过正则匹配目标文件，调用 PowerShell 脚本执行处理，并提供实时文件监控、处理状态追踪和错误结果导出功能。

### 1.1 核心功能

| 功能 | 说明 |
|------|------|
| 目录结构浏览 | 左侧 TreeView 展示项目文件夹层次结构 |
| 文件状态监控 | 右侧 DataGridView 展示文件大小、处理状态、处理时间 |
| 自动扫描处理 | 启动后自动扫描 DataFolder 下文件，按配置间隔定时重复 |
| 手动处理 | 右键菜单支持"处理文件""批量处理""继续执行" |
| 处理状态追踪 | 日志文件解析，展示 12 种处理状态（成功/失败/超时等） |
| 失败结果导出 | 将失败文件清单导出为 CSV |
| 实时取消 | 处理中途可随时取消，自动终止 PowerShell 进程 |
| 热修改配置 | 修改扫描间隔、处理器规则无需重启 |

### 1.2 处理能力

| 文件类型 | 处理结果 |
|---------|---------|
| AutoCAD 图纸 (.dwg/.dxf) | SVG 预览图 + 结构化 XML |
| P&ID 图纸 (.pid) | SVG 预览图 + 位号数据 XML |
| 三维模型 (.rvm/.xgl/.zgl) | VNET 元数据 + SAG XML |
| 工程表单 (.xls/.xlsx) | ADP 解析后的结构化数据 |
| 办公文档 (.docx) | DIG 解析后的结构化数据 |
| EIWM 文件 (.xml) | SAG 语义关联图 XML |

### 1.3 技术指标

| 指标 | 值 |
|------|-----|
| 开发框架 | .NET 8.0 WinForms |
| 脚本引擎 | PowerShell 5.1+ |
| 单文件 PS 超时 | 30 分钟 |
| 配置热加载 | 支持（扫描间隔、处理器规则） |
| 并发处理 | 文件串行、项目并行 |
| 日志保留 | 永久（LogFolder 中） |

---

## 2. 系统架构

```
┌────────────────────────────────────────────┐
│              DPC 主程序 (.NET 8.0)          │
│  ┌──────┐ ┌──────────┐ ┌────────────────┐  │
│  │ UI层 │ │ 业务调度层│ │ 正则+PS引擎   │  │
│  └──────┘ └──────────┘ └───────┬────────┘  │
│                                │            │
│                    UIPConfiguration.xml     │
│                    (配置桥梁)               │
└────────────────────────────────┼───────────┘
                                 │ PSScriptPath
                                 ▼
┌────────────────────────────────────────────┐
│          PowerShell 脚本引擎               │
│  00.ImportDependency → 00.PreProcessor     │
│       → XX.Processor → FilePostProcessor  │
│       → JobPostProcessor                  │
│                                            │
│  modules/ (Params/Common/Business/Project) │
└────────────────────────────────────────────┘
```

### 2.1 项目结构

```
DPC 程序/
├── UI/DPC.cs                  主窗体逻辑
├── UI/DPC.Designer.cs         设计器 + Dispose
├── Services/
│   ├── FileProcessor.cs       监控 + 扫描循环 + 目录树
│   ├── MultiRegexFileProcessor.cs  正则匹配 + PS 调度
│   ├── FileProcessorHelper.cs      文件操作 + 日志解析
│   └── ConfigHelper.cs             配置加载
└── Models/
    └── config.cs               配置模型 (DTO)

Scripts 脚本/
├── 00.ImportDependency.ps1    依赖加载器
├── 00.PreProcessor.ps1        预处理器
├── 10~40.XX.Processor.ps1    各文件类型处理器
├── 95.SkipProcessor.ps1      跳过处理器
├── 99.OtherProcessor.ps1     兜底处理器
├── FilePostProcessor.ps1     导入 AVEVA NET
├── JobPostProcessor.ps1      作业收尾
└── modules/                  公共模块
```

### 2.2 数据目录约定

```
项目根目录/
├── 01.SourceData/    ← DataFolder（源文件，被监控）
├── 03.Log/           ← LogFolder（处理日志，每个文件一个 .log）
├── 04.StagingArea/   ← Destination（处理结果输出）
└── 06.cfg/scripts/   ← 处理脚本
```

---

## 3. 工作流程

### 3.1 自动扫描模式

```
程序启动 → 自动开启文件夹监控
  → 用户点击"启动自动扫描"
    → 阶段一：立即全量扫描所有项目 DataFolder
    → 阶段二：按 ScanIntervalMinutes 定时重复扫描
    → 用户点击"停止"或"取消" → 扫描终止 + PS 进程终止
```

### 3.2 手动处理模式

```
用户右键文件夹 → "继续执行" → 扫描该目录下未处理/失败的文件
用户右键文件   → "处理文件" → 处理选中的文件
用户右键文件夹 → "批量处理" → 处理该目录下所有文件
```

### 3.3 互斥保护

自动扫描期间："继续执行""处理文件""批量处理"按钮自动禁用，防止并发冲突。停止扫描后自动恢复。

---

## 4. 配置说明

### 4.1 配置文件

**路径：** `D:\DPConfig\UIPConfiguration.xml`

### 4.2 关键配置项

| 配置项 | 说明 | 示例 |
|--------|------|------|
| `ID` | 项目标识（以 `ANET_` 开头） | `ANET_CSPC` |
| `DataFolder` | 源文件监控目录 | `D:\Data\01.SourceData\CSPC` |
| `LogFolder` | 日志存放目录 | `D:\Data\03.Log` |
| `Destination` | 处理结果输出目录 | `D:\Data\04.StagingArea` |
| `ScanIntervalMinutes` | 扫描间隔（分钟），0=仅一次 | `5` |
| `Processor.Regex` | 文件匹配正则 | `\.dwg$` |
| `Processor.PSScriptPath` | 处理脚本绝对路径 | `D:\...\25.GCTProcessor.ps1` |

### 4.3 热修改

| 可热修改项 | 生效方式 |
|-----------|---------|
| `ScanIntervalMinutes` | 下一个扫描周期自动生效 |
| `Processor` 新增/修改 | 下一个扫描周期自动生效 |
| `DataFolder` / `Enabled` | 需重启程序 |

---

## 5. 版本历史

| 版本 | 日期 | 关键变更 |
|------|------|---------|
| v2026.05.26 | 2026-05-26 | 异步 PS 执行、取消机制、扫描间隔热修改、param()块激活、UI互斥保护 |

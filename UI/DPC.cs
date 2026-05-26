using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 重构DPC
{
    /// <summary>
    /// AVEVA 数据处理中心主窗体，提供目录浏览、文件管理、批量处理和实时监控的 UI 交互
    /// </summary>
    public partial class DPC : Form
    {
        /// <summary>
        /// 文件处理业务帮助类实例（文件操作、日志解析、状态判断）
        /// </summary>
        private readonly FileProcessorHelper _fileProcessor = new FileProcessorHelper();
        /// <summary>
        /// 文件监控处理器实例（目录树构建、实时监控、PowerShell 脚本调度）
        /// </summary>
        private readonly FileProcessor _fileProcessor1 = new FileProcessor();

        /// <summary>
        /// 构造函数：初始化窗体控件并绑定事件处理程序
        /// </summary>
        public DPC()
        {
            InitializeComponent();
            this.Text = $"AVEVA数据处理中心 v2026.05.25-{DateTime.Now:HHmmss}";
            // 绑定事件
            dataGridView1.CellContentClick += DataGridView1_CellContentClick;
            toolStripSplitButton3.ButtonClick += ExportAllFailedResultsWithSubfolders_Click;
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
            // 订阅类库发出的 "目录已改变" 事件
            _fileProcessor1.DirectoryChanged += FileProcessor_DirectoryChanged;
            toolStripDropDownButton5.Click += toolStripDropDownButton5_Click;
            toolStripSplitButton2.ButtonClick += (s, e) =>
            {
                // 取消自动扫描
                _fileProcessor1.CancelParsing();
                // 取消手动操作（处理文件/继续执行）
                _uiOperationCts?.Cancel();
                _uiOperationCts?.Dispose();
                _uiOperationCts = null;
                // 恢复手动操作按钮
                继续执行ToolStripMenuItem.Enabled = true;
                toolStripMenuItem1.Enabled = true;
                批量处理ToolStripMenuItem.Enabled = true;
                toolStripStatusLabel5.Text = "已取消所有处理任务";
            };
            _fileProcessor1.ParsingProgress += (s, msg) =>
            {
                this.BeginInvoke(new Action(() => toolStripStatusLabel5.Text = msg));
            };

            // UI 线程定时器：直接刷新 TreeView，不依赖跨线程事件链路
            _uiRefreshTimer.Interval = 6 * 60 * 1000; // 6 分钟刷新一次 TreeView
            _uiRefreshTimer.Tick += (s, e) =>
            {
                if (IsDisposed || Disposing) return;
                LoadTreeViewDirectory();
                _treeRefreshCount++;
                toolStripStatusLabel7.Text = $"刷新:{_treeRefreshCount} {DateTime.Now:HH:mm:ss}";
            };
        }
        private bool _treeRefreshPending;
        private int _treeRefreshCount;
        private CancellationTokenSource? _uiOperationCts; // 用户手动操作（处理文件/继续执行）的取消令牌
        private readonly System.Windows.Forms.Timer _uiRefreshTimer = new System.Windows.Forms.Timer();

        /// <summary>
        /// 目录变更事件处理：当文件监控检测到目录变化时，在主线程上刷新 TreeView
        /// </summary>
        private void FileProcessor_DirectoryChanged(object? sender, EventArgs e)
        {
            if (this.IsDisposed || this.Disposing) return;

            // 上一次刷新还没完成，跳过本次
            if (_treeRefreshPending) return;
            _treeRefreshPending = true;

            this.BeginInvoke(new Action(() =>
            {
                try
                {
                    LoadTreeViewDirectory();
                    _treeRefreshCount++;
                    toolStripStatusLabel7.Text = $"刷新:{_treeRefreshCount} {DateTime.Now:HH:mm:ss}";
                }
                finally
                {
                    _treeRefreshPending = false;
                }
            }));
        }
        /// <summary>
        /// 窗体加载事件：初始化TreeView目录结构
        /// </summary>
        private void DPC_Load(object sender, EventArgs e)
        {
            // 启动文件夹监控（不依赖按钮，程序打开即生效）
            _fileProcessor1.StartWatching();
            _uiRefreshTimer.Start();
            LoadTreeViewDirectory();

            toolStripDropDownButton2.Text = "启动自动扫描";
            toolStripStatusLabel5.Text = "自动扫描已关闭";
            toolStripDropDownButton5.Text = "刷新目录";
        }

        /// <summary>
        /// 加载目录结构到TreeView（调用类库方法）
        /// </summary>
        private void LoadTreeViewDirectory()
        {
            try
            {
                treeView1.BeginUpdate();
                try
                {
                    treeView1.Nodes.Clear();

                    var treeNodeDatas = _fileProcessor1.GetProjectDirectoryStructure();

                    foreach (var nodeData in treeNodeDatas)
                    {
                        var treeNode = ConvertToTreeNode(nodeData);
                        treeView1.Nodes.Add(treeNode);
                    }

                    treeView1.ExpandAll();
                }
                finally
                {
                    treeView1.EndUpdate();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"刷新目录树失败: {ex.Message}");
            }
        }

        /// <summary>
        /// DTO转换为TreeView节点（UI层专属逻辑）
        /// </summary>
        private TreeNode ConvertToTreeNode(TreeNodeData nodeData)
        {
            var treeNode = new TreeNode(nodeData.NodeName);
            treeNode.Tag = nodeData.Tag;
            foreach (var childData in nodeData.ChildNodes)
            {
                treeNode.Nodes.Add(ConvertToTreeNode(childData));
            }
            return treeNode;
        }

        /// <summary>
        /// TreeView节点点击事件：加载文件信息（调用类库方法）
        /// </summary>
        private void treeView1_MouseClick(object sender, MouseEventArgs e)
        {
            dataGridView1.Rows.Clear();
            toolStripStatusLabel4.Text = "0";
            toolStripStatusLabel5.Text = "";

            if (treeView1.SelectedNode?.Tag is not string tagValue)
                return;
            toolStripStatusLabel5.Text = tagValue;

            try
            {
                // 调用类库判断是否为目录，获取文件列表
                if (_fileProcessor.IsDirectory(tagValue))
                {
                    var fileInfos = _fileProcessor.GetFilesInDirectory(tagValue);
                    toolStripStatusLabel4.Text = fileInfos.Count.ToString();

                    foreach (var fileInfo in fileInfos)
                    {
                        AddFileToDataGridView(fileInfo, tagValue, _fileProcessor);
                    }
                }
                else if (_fileProcessor.IsFile(tagValue))
                {
                    var fileInfo = _fileProcessor.GetFileDetail(tagValue);
                    AddFileToDataGridView(fileInfo, tagValue, _fileProcessor);
                    toolStripStatusLabel4.Text = "1";
                }
                else
                {
                    toolStripStatusLabel4.Text = "0";
                    dataGridView1.Rows.Clear();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法读取内容: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 添加文件信息到DataGridView（提取的公共方法）
        /// </summary>
        private void AddFileToDataGridView(FileInfoDto fileInfo, string directoryPath, FileProcessorHelper processorHelper)
        {
            try
            {
                var filepath = fileInfo.FilePath;
                var projectId = FileProcessorHelper.GetFirstAnetStringFromPath(filepath);

                // 初始化时间显示
                string startTimeDisplay = "无日志";
                string endTimeDisplay = "无日志";

                // 获取日志时间信息
                if (!string.IsNullOrEmpty(projectId))
                {
                    var project = ConfigHelper.GetProjectById(projectId);
                    if (project != null && !string.IsNullOrEmpty(project.LogFolder))
                    {
                        string logFilePath = FileProcessorHelper.GetLogFilePath(project, filepath);
                        var logTimeRange = processorHelper.GetLogTimeRange(logFilePath);
                        startTimeDisplay = logTimeRange.StartTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? "无开始时间";
                        endTimeDisplay = logTimeRange.EndTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? "无结束时间";
                    }
                }
                // 添加行到DataGridView
                int rowIndex = dataGridView1.Rows.Add();
                DataGridViewRow row = dataGridView1.Rows[rowIndex];
                row.Cells["filename"].Value = fileInfo.FileName ?? "未知";
                row.Cells["fileExtension"].Value = fileInfo.Extension ?? "";
                row.Cells["fileSize"].Value = fileInfo.FormattedSize ?? "0 B";
                row.Cells["filePath"].Value = directoryPath ?? "";
                row.Cells["Colretrun"].Value = fileInfo.ProcessStatus ?? "状态未知";
                row.Cells["stratTime"].Value = startTimeDisplay; // 修正列名拼写
                row.Cells["endTime"].Value = endTimeDisplay;
            }
            catch (Exception ex)
            {
                // 单个文件处理失败不影响其他文件
                Console.WriteLine($"添加文件到表格失败 {fileInfo.FileName}: {ex.Message}");
                // 仍然添加行，但显示错误信息
                int rowIndex = dataGridView1.Rows.Add();
                DataGridViewRow row = dataGridView1.Rows[rowIndex];
                row.Cells["filename"].Value = fileInfo.FileName ?? "未知";
                row.Cells["fileExtension"].Value = fileInfo.Extension ?? "";
                row.Cells["fileSize"].Value = fileInfo.FormattedSize ?? "0 B";
                row.Cells["filePath"].Value = directoryPath ?? "";
                row.Cells["Colretrun"].Value = "数据加载失败";
                row.Cells["stratTime"].Value = "错误";
                row.Cells["endTime"].Value = "错误";
            }
        }
        /// <summary>
        /// 导出失败结果事件（仅调用类库，不包含业务逻辑）
        /// </summary>
        private void ExportAllFailedResultsWithSubfolders_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
            {
                folderDialog.Description = "请选择要扫描的根文件夹（将包含所有子文件夹）";
                folderDialog.ShowNewFolderButton = false;

                if (folderDialog.ShowDialog() != DialogResult.OK)
                    return;

                string rootPath = folderDialog.SelectedPath;

                using (SaveFileDialog saveDialog = new SaveFileDialog())
                {
                    saveDialog.Filter = "CSV文件 (*.csv)|*.csv|所有文件 (*.*)|*.*";
                    saveDialog.FileName = $"解析失败结果_{Path.GetFileName(rootPath)}_{DateTime.Now:yyyyMMddHHmmss}.csv";
                    saveDialog.Title = "保存失败结果";
                    saveDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

                    if (saveDialog.ShowDialog() != DialogResult.OK)
                        return;

                    try
                    {
                        // 调用类库执行导出
                        var exportResult = _fileProcessor.ExportFailedResults(rootPath, saveDialog.FileName);
                        if (exportResult.Success)
                        {
                            if (MessageBox.Show(
                                $"成功导出 {exportResult.FailedCount} 条失败记录到：\n{saveDialog.FileName}\n是否立即打开文件？",
                                "导出成功",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Information
                            ) == DialogResult.Yes)
                            {
                                Process.Start(new ProcessStartInfo(saveDialog.FileName) { UseShellExecute = true });
                            }
                        }
                        else
                        {
                            MessageBox.Show($"导出失败：{exportResult.ErrorMessage}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"导出失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
        /// <summary>
        /// 批量处理事件（调用类库）
        /// </summary>
        private async void 批量处理ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (treeView1.SelectedNode?.Tag is string folderPath)
            {
                批量处理ToolStripMenuItem.Enabled = false;

                _uiOperationCts?.Cancel();
                _uiOperationCts?.Dispose();
                _uiOperationCts = new CancellationTokenSource();
                var token = _uiOperationCts.Token;

                try
                {
                    await _fileProcessor.BatchProcessFilesAsync(folderPath, token);
                }
                catch (OperationCanceledException)
                {
                    toolStripStatusLabel5.Text = "批量处理已取消";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"批量处理过程中出错: {ex.Message}");
                }
                finally
                {
                    批量处理ToolStripMenuItem.Enabled = true;
                }
            }
        }

        /// <summary>
        /// 处理从 DataGridView 中选中的文件（支持单选和多选）
        /// </summary>
        private async void toolStripMenuItem1_Click(object sender, EventArgs e)
        {
            toolStripMenuItem1.Enabled = false;

            // 创建可取消的令牌，使"取消"按钮能终止本次操作
            _uiOperationCts?.Cancel();
            _uiOperationCts?.Dispose();
            _uiOperationCts = new CancellationTokenSource();
            var token = _uiOperationCts.Token;

            try
            {
                var selectedFilePaths = GetSelectedFilePaths();
                if (!selectedFilePaths.Any()) return;

                var processResults = await _fileProcessor.ProcessSelectedFilesAsync(selectedFilePaths, token);

                int successCount = processResults.Count(r => r.Success);
                int failCount = processResults.Count(r => !r.Success);
                MessageBox.Show($"处理完成：成功 {successCount} 个，失败 {failCount} 个", "处理结果");
            }
            catch (OperationCanceledException)
            {
                toolStripStatusLabel5.Text = "文件处理已取消";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"处理文件时出错: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                toolStripMenuItem1.Enabled = true;
                _uiOperationCts?.Dispose();
                _uiOperationCts = null;
            }
        }

        /// <summary>
        /// 删除文件事件（调用类库）
        /// </summary>
        private void DeleteFiles_Click(object sender, EventArgs e)
        {
            var selectedFilePaths = GetSelectedFilePaths();
            if (!selectedFilePaths.Any())
            {
                MessageBox.Show("请选择要删除的文件。");
                return;
            }

            // 调用类库删除文件
            var deleteResult = _fileProcessor.DeleteFiles(selectedFilePaths);
            if (deleteResult.Success)
            {
                MessageBox.Show($"成功删除 {deleteResult.DeletedCount} 个文件", "删除成功");
                // 刷新当前目录
                if (treeView1.SelectedNode != null)
                {
                    treeView1_MouseClick(sender, new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0));
                }
            }
            else
            {
                MessageBox.Show($"删除失败：{deleteResult.ErrorMessage}", "错误");
            }
        }

        /// <summary>
        /// 处理结果列点击事件（调用类库打开日志）
        /// </summary>
        private void DataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dataGridView1.Columns[e.ColumnIndex].Name == "Colretrun")
            {
                var cell = dataGridView1.Rows[e.RowIndex].Cells[e.ColumnIndex] as DataGridViewLinkCell;
                if (cell != null)
                {
                    string filePath = Path.Combine(
                        dataGridView1.Rows[e.RowIndex].Cells["filePath"].Value?.ToString() ?? "",
                        dataGridView1.Rows[e.RowIndex].Cells["filename"].Value?.ToString() ?? ""
                    );

                    // 调用类库获取日志路径并打开
                    var openResult = _fileProcessor.OpenLogFile(filePath);
                    if (!openResult.Success)
                    {
                        MessageBox.Show(openResult.ErrorMessage, openResult.IsWarning ? "提示" : "错误", MessageBoxButtons.OK, openResult.IsWarning ? MessageBoxIcon.Information : MessageBoxIcon.Error);
                    }
                    else
                    {
                        cell.LinkVisited = true;
                    }
                }
            }
        }

        /// <summary>
        /// 选中行数更新（UI层专属）
        /// </summary>
        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            int count = dataGridView1.SelectedRows.Count;
            toolStripStatusLabel6.Text = $"{count} 行";
        }

        /// <summary>
        /// 主窗体获取选中文件路径（UI层专属，不放入类库）
        /// </summary>
        private List<string> GetSelectedFilePaths()
        {
            var selectedFilePaths = new List<string>();
            foreach (DataGridViewRow row in dataGridView1.SelectedRows)
            {
                if (row.IsNewRow) continue;
                string fileDir = row.Cells["filePath"].Value?.ToString() ?? "";
                string fileName = row.Cells["filename"].Value?.ToString() ?? "";
                selectedFilePaths.Add(Path.Combine(fileDir, fileName));
            }
            return selectedFilePaths;
        }
        /// <summary>
        /// 右键菜单"删除文件"点击事件：委托到 DeleteFiles_Click 统一处理
        /// </summary>
        private void ToolStripMenuItem3_Click(object sender, EventArgs e) => DeleteFiles_Click(sender, e);
        /// <summary>
        /// 工具栏"删除"按钮点击事件：委托到 DeleteFiles_Click 统一处理
        /// </summary>
        private void toolStripDropDownButton3_Click(object sender, EventArgs e) => DeleteFiles_Click(sender, e);
        /// <summary>
        /// TreeView 右键菜单"批量删除"点击事件：委托到 DeleteFiles_Click 统一处理
        /// </summary>
        private void 批量删除ToolStripMenuItem_Click(object sender, EventArgs e) => DeleteFiles_Click(sender, e);

        /// <summary>
        /// 批量处理解析失败的文件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void toolStripSplitButton4_ButtonClick(object sender, EventArgs e)
        {
            // 创建文件夹选择对话框
            FolderBrowserDialog folderDialog = new FolderBrowserDialog();
            folderDialog.ShowNewFolderButton = false;  // 不允许创建新文件夹

            // 用户取消选择时直接返回
            if (folderDialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            // 获取用户选择的根目录路径
            string rootPath = folderDialog.SelectedPath;

            // 禁用按钮防止重复点击
            toolStripSplitButton4.Enabled = false;

            try
            {
                // 异步扫描指定目录下的所有解析失败文件
                // 使用Task.Run将同步方法转为异步执行，避免阻塞UI线程
                List<string> failedFilePaths = await Task.Run(() =>
                    _fileProcessor.GetAllFailedFilePaths(rootPath));

                // 检查是否找到失败文件
                if (failedFilePaths.Count == 0)
                {
                    MessageBox.Show("未找到解析失败的文件", "提示");
                    return;  // 没有失败文件时直接返回
                }

                // 异步处理所有失败文件
                var processResults = await _fileProcessor.ProcessSelectedFilesAsync(failedFilePaths);

                // 统计处理结果：成功和失败的数量
                int successCount = processResults.Count(r => r.Success);
                int failCount = processResults.Count(r => !r.Success);

                // 向用户显示处理结果
                MessageBox.Show($"处理完成：成功 {successCount} 个，失败 {failCount} 个", "处理结果");
            }
            catch (Exception ex)
            {
                // 捕获并显示处理过程中发生的异常
                MessageBox.Show($"批量处理过程中出错: {ex.Message}", "错误");
            }
            finally
            {
                // 无论成功或失败，最终都要重新启用按钮
                toolStripSplitButton4.Enabled = true;
            }
        }

        /// <summary>
        /// TreeView 右键菜单"继续执行"：扫描选中目录中所有无日志文件并执行 PowerShell 解析
        /// </summary>
        private async void 继续执行ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (treeView1.SelectedNode?.Tag == null)
            {
                MessageBox.Show("请先选择一个目录", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string folderPath = treeView1.SelectedNode.Tag!.ToString();
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                MessageBox.Show("所选路径无效或不存在", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            继续执行ToolStripMenuItem.Enabled = false;
            toolStripStatusLabel5.Text = "正在继续执行...";

            _uiOperationCts?.Cancel();
            _uiOperationCts?.Dispose();
            _uiOperationCts = new CancellationTokenSource();
            var token = _uiOperationCts.Token;

            try
            {
                await _fileProcessor1.ProcessMissingFilesInDirectory(folderPath, token);
                MessageBox.Show("继续执行完成", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                toolStripStatusLabel5.Text = "继续执行已取消";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"继续执行出错: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                继续执行ToolStripMenuItem.Enabled = true;
                toolStripStatusLabel5.Text = "继续执行完成";

                if (treeView1.SelectedNode != null)
                {
                    treeView1_MouseClick(sender, new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0));
                }
            }
        }

        /// <summary>
        /// 实时监控开关按钮点击事件：切换文件监控的启动/停止状态
        /// </summary>
        private async void toolStripDropDownButton2_Click(object? sender, EventArgs e)
        {
            if (_fileProcessor1.IsMonitoring)
            {
                _fileProcessor1.StopScanLoop();
                // 同时取消正在进行的手动操作
                _uiOperationCts?.Cancel();
                _uiOperationCts?.Dispose();
                _uiOperationCts = null;
                // 恢复手动操作按钮
                继续执行ToolStripMenuItem.Enabled = true;
                toolStripMenuItem1.Enabled = true;
                批量处理ToolStripMenuItem.Enabled = true;
                toolStripDropDownButton2.Text = "启动自动扫描";
                toolStripStatusLabel5.Text = "自动扫描已关闭";
            }
            else
            {
                try
                {
                    _fileProcessor1.StartMonitoringFromXml();
                    // 自动扫描期间禁用手动操作，防止冲突
                    继续执行ToolStripMenuItem.Enabled = false;
                    toolStripMenuItem1.Enabled = false;
                    批量处理ToolStripMenuItem.Enabled = false;
                    toolStripDropDownButton2.Text = "停止自动扫描";
                    toolStripStatusLabel5.Text = "正在自动扫描中...";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"启动扫描失败: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 刷新目录树按钮：立即重建 TreeView
        /// </summary>
        private void toolStripDropDownButton5_Click(object sender, EventArgs e)
        {
            LoadTreeViewDirectory();
            _treeRefreshCount++;
            toolStripStatusLabel7.Text = $"刷新:{_treeRefreshCount} {DateTime.Now:HH:mm:ss}";
        }

    }
}
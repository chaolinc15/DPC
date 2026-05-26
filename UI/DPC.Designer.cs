namespace 重构DPC
{
    partial class DPC
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fileProcessor1?.Dispose();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(DPC));
            statusStrip1 = new StatusStrip();
            toolStripDropDownButton2 = new ToolStripDropDownButton();
            toolStripDropDownButton3 = new ToolStripDropDownButton();
            toolStripDropDownButton4 = new ToolStripDropDownButton();
            toolStripDropDownButton5 = new ToolStripDropDownButton();
            toolStripDropDownButton7 = new ToolStripDropDownButton();
            toolStripSplitButton1 = new ToolStripSplitButton();
            toolStripSplitButton2 = new ToolStripSplitButton();
            toolStripSplitButton3 = new ToolStripSplitButton();
            toolStripSplitButton4 = new ToolStripSplitButton();
            imageList1 = new ImageList(components);
            statusStrip2 = new StatusStrip();
            toolStripStatusLabel8 = new ToolStripStatusLabel();
            toolStripStatusLabel7 = new ToolStripStatusLabel();
            toolStripStatusLabel1 = new ToolStripStatusLabel();
            toolStripStatusLabel4 = new ToolStripStatusLabel();
            toolStripStatusLabel2 = new ToolStripStatusLabel();
            toolStripStatusLabel5 = new ToolStripStatusLabel();
            toolStripStatusLabel3 = new ToolStripStatusLabel();
            toolStripStatusLabel6 = new ToolStripStatusLabel();
            splitContainer1 = new SplitContainer();
            treeView1 = new TreeView();
            contextMenuStrip2 = new ContextMenuStrip(components);
            批量处理ToolStripMenuItem = new ToolStripMenuItem();
            批量删除ToolStripMenuItem = new ToolStripMenuItem();
            继续执行ToolStripMenuItem = new ToolStripMenuItem();
            dataGridView1 = new DataGridView();
            filename = new DataGridViewTextBoxColumn();
            fileExtension = new DataGridViewTextBoxColumn();
            filesize = new DataGridViewTextBoxColumn();
            filePath = new DataGridViewTextBoxColumn();
            Colretrun = new DataGridViewLinkColumn();
            stratTime = new DataGridViewTextBoxColumn();
            endTime = new DataGridViewTextBoxColumn();
            contextMenuStrip1 = new ContextMenuStrip(components);
            toolStripMenuItem1 = new ToolStripMenuItem();
            ToolStripMenuItem3 = new ToolStripMenuItem();
            ToolStripMenuItem2 = new ToolStripMenuItem();
            statusStrip1.SuspendLayout();
            statusStrip2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainer1).BeginInit();
            splitContainer1.Panel1.SuspendLayout();
            splitContainer1.Panel2.SuspendLayout();
            splitContainer1.SuspendLayout();
            contextMenuStrip2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            contextMenuStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // statusStrip1
            // 
            statusStrip1.Dock = DockStyle.Top;
            statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripDropDownButton2, toolStripDropDownButton3, toolStripDropDownButton4, toolStripDropDownButton5, toolStripDropDownButton7, toolStripSplitButton1, toolStripSplitButton2, toolStripSplitButton3, toolStripSplitButton4 });
            statusStrip1.Location = new Point(0, 0);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new Size(866, 23);
            statusStrip1.TabIndex = 0;
            statusStrip1.Text = "statusStrip1";
            // 
            // toolStripDropDownButton2
            // 
            toolStripDropDownButton2.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStripDropDownButton2.Image = (Image)resources.GetObject("toolStripDropDownButton2.Image");
            toolStripDropDownButton2.ImageTransparentColor = Color.Magenta;
            toolStripDropDownButton2.Name = "toolStripDropDownButton2";
            toolStripDropDownButton2.Size = new Size(93, 21);
            toolStripDropDownButton2.Text = "启动实时监控";
            toolStripDropDownButton2.Click += toolStripDropDownButton2_Click;
            // 
            // toolStripDropDownButton3
            // 
            toolStripDropDownButton3.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStripDropDownButton3.Image = (Image)resources.GetObject("toolStripDropDownButton3.Image");
            toolStripDropDownButton3.ImageTransparentColor = Color.Magenta;
            toolStripDropDownButton3.Name = "toolStripDropDownButton3";
            toolStripDropDownButton3.Size = new Size(45, 21);
            toolStripDropDownButton3.Text = "删除";
            toolStripDropDownButton3.Click += toolStripDropDownButton3_Click;
            // 
            // toolStripDropDownButton4
            // 
            toolStripDropDownButton4.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStripDropDownButton4.Image = (Image)resources.GetObject("toolStripDropDownButton4.Image");
            toolStripDropDownButton4.ImageTransparentColor = Color.Magenta;
            toolStripDropDownButton4.Name = "toolStripDropDownButton4";
            toolStripDropDownButton4.Size = new Size(45, 21);
            toolStripDropDownButton4.Text = "上传";
            // 
            // toolStripDropDownButton5
            // 
            toolStripDropDownButton5.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStripDropDownButton5.Image = (Image)resources.GetObject("toolStripDropDownButton5.Image");
            toolStripDropDownButton5.ImageTransparentColor = Color.Magenta;
            toolStripDropDownButton5.Name = "toolStripDropDownButton5";
            toolStripDropDownButton5.Size = new Size(45, 21);
            toolStripDropDownButton5.Text = "处理";
            // 
            // toolStripDropDownButton7
            // 
            toolStripDropDownButton7.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStripDropDownButton7.Image = (Image)resources.GetObject("toolStripDropDownButton7.Image");
            toolStripDropDownButton7.ImageTransparentColor = Color.Magenta;
            toolStripDropDownButton7.Name = "toolStripDropDownButton7";
            toolStripDropDownButton7.Size = new Size(69, 21);
            toolStripDropDownButton7.Text = "强制处理";
            // 
            // toolStripSplitButton1
            // 
            toolStripSplitButton1.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStripSplitButton1.Image = (Image)resources.GetObject("toolStripSplitButton1.Image");
            toolStripSplitButton1.ImageTransparentColor = Color.Magenta;
            toolStripSplitButton1.Name = "toolStripSplitButton1";
            toolStripSplitButton1.Size = new Size(48, 21);
            toolStripSplitButton1.Text = "退回";
            // 
            // toolStripSplitButton2
            // 
            toolStripSplitButton2.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStripSplitButton2.Image = (Image)resources.GetObject("toolStripSplitButton2.Image");
            toolStripSplitButton2.ImageTransparentColor = Color.Magenta;
            toolStripSplitButton2.Name = "toolStripSplitButton2";
            toolStripSplitButton2.Size = new Size(72, 21);
            toolStripSplitButton2.Text = "取消处理";
            toolStripSplitButton2.ToolTipText = "取消";
            // 
            // toolStripSplitButton3
            // 
            toolStripSplitButton3.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStripSplitButton3.Image = (Image)resources.GetObject("toolStripSplitButton3.Image");
            toolStripSplitButton3.ImageTransparentColor = Color.Magenta;
            toolStripSplitButton3.Name = "toolStripSplitButton3";
            toolStripSplitButton3.Size = new Size(96, 21);
            toolStripSplitButton3.Text = "导出错误信息";
            // 
            // toolStripSplitButton4
            // 
            toolStripSplitButton4.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStripSplitButton4.Image = (Image)resources.GetObject("toolStripSplitButton4.Image");
            toolStripSplitButton4.ImageTransparentColor = Color.Magenta;
            toolStripSplitButton4.Name = "toolStripSplitButton4";
            toolStripSplitButton4.Size = new Size(72, 21);
            toolStripSplitButton4.Text = "强制处理";
            toolStripSplitButton4.ButtonClick += toolStripSplitButton4_ButtonClick;
            // 
            // imageList1
            // 
            imageList1.ColorDepth = ColorDepth.Depth32Bit;
            imageList1.ImageSize = new Size(16, 16);
            imageList1.TransparentColor = Color.Transparent;
            // 
            // statusStrip2
            // 
            statusStrip2.Items.AddRange(new ToolStripItem[] { toolStripStatusLabel8, toolStripStatusLabel7, toolStripStatusLabel1, toolStripStatusLabel4, toolStripStatusLabel2, toolStripStatusLabel5, toolStripStatusLabel3, toolStripStatusLabel6 });
            statusStrip2.Location = new Point(0, 544);
            statusStrip2.Name = "statusStrip2";
            statusStrip2.Size = new Size(866, 22);
            statusStrip2.TabIndex = 1;
            statusStrip2.Text = "statusStrip2";
            // 
            // toolStripStatusLabel8
            // 
            toolStripStatusLabel8.Name = "toolStripStatusLabel8";
            toolStripStatusLabel8.Size = new Size(44, 17);
            toolStripStatusLabel8.Text = "状态：";
            // 
            // toolStripStatusLabel7
            // 
            toolStripStatusLabel7.Name = "toolStripStatusLabel7";
            toolStripStatusLabel7.Size = new Size(32, 17);
            toolStripStatusLabel7.Text = "正常";
            // 
            // toolStripStatusLabel1
            // 
            toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            toolStripStatusLabel1.Size = new Size(44, 17);
            toolStripStatusLabel1.Text = "总数：";
            // 
            // toolStripStatusLabel4
            // 
            toolStripStatusLabel4.Name = "toolStripStatusLabel4";
            toolStripStatusLabel4.Size = new Size(131, 17);
            toolStripStatusLabel4.Text = "toolStripStatusLabel4";
            // 
            // toolStripStatusLabel2
            // 
            toolStripStatusLabel2.Name = "toolStripStatusLabel2";
            toolStripStatusLabel2.Size = new Size(44, 17);
            toolStripStatusLabel2.Text = "路径：";
            // 
            // toolStripStatusLabel5
            // 
            toolStripStatusLabel5.Name = "toolStripStatusLabel5";
            toolStripStatusLabel5.Size = new Size(131, 17);
            toolStripStatusLabel5.Text = "toolStripStatusLabel5";
            // 
            // toolStripStatusLabel3
            // 
            toolStripStatusLabel3.Name = "toolStripStatusLabel3";
            toolStripStatusLabel3.Size = new Size(44, 17);
            toolStripStatusLabel3.Text = "选中：";
            // 
            // toolStripStatusLabel6
            // 
            toolStripStatusLabel6.Name = "toolStripStatusLabel6";
            toolStripStatusLabel6.Size = new Size(131, 17);
            toolStripStatusLabel6.Text = "toolStripStatusLabel6";
            // 
            // splitContainer1
            // 
            splitContainer1.Dock = DockStyle.Fill;
            splitContainer1.FixedPanel = FixedPanel.Panel1;
            splitContainer1.Location = new Point(0, 23);
            splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            splitContainer1.Panel1.Controls.Add(treeView1);
            // 
            // splitContainer1.Panel2
            // 
            splitContainer1.Panel2.Controls.Add(dataGridView1);
            splitContainer1.Size = new Size(866, 521);
            splitContainer1.SplitterDistance = 245;
            splitContainer1.TabIndex = 2;
            // 
            // treeView1
            // 
            treeView1.ContextMenuStrip = contextMenuStrip2;
            treeView1.Dock = DockStyle.Fill;
            treeView1.Location = new Point(0, 0);
            treeView1.Name = "treeView1";
            treeView1.Size = new Size(245, 521);
            treeView1.TabIndex = 0;
            treeView1.MouseClick += treeView1_MouseClick;
            treeView1.MouseDoubleClick += treeView1_MouseClick;
            // 
            // contextMenuStrip2
            // 
            contextMenuStrip2.Items.AddRange(new ToolStripItem[] { 批量处理ToolStripMenuItem, 批量删除ToolStripMenuItem, 继续执行ToolStripMenuItem });
            contextMenuStrip2.Name = "contextMenuStrip2";
            contextMenuStrip2.Size = new Size(125, 70);
            // 
            // 批量处理ToolStripMenuItem
            // 
            批量处理ToolStripMenuItem.Name = "批量处理ToolStripMenuItem";
            批量处理ToolStripMenuItem.Size = new Size(124, 22);
            批量处理ToolStripMenuItem.Text = "批量处理";
            批量处理ToolStripMenuItem.Click += 批量处理ToolStripMenuItem_Click;
            // 
            // 批量删除ToolStripMenuItem
            // 
            批量删除ToolStripMenuItem.Name = "批量删除ToolStripMenuItem";
            批量删除ToolStripMenuItem.Size = new Size(124, 22);
            批量删除ToolStripMenuItem.Text = "批量删除";
            批量删除ToolStripMenuItem.Click += 批量删除ToolStripMenuItem_Click;
            // 
            // 继续执行ToolStripMenuItem
            // 
            继续执行ToolStripMenuItem.Name = "继续执行ToolStripMenuItem";
            继续执行ToolStripMenuItem.Size = new Size(124, 22);
            继续执行ToolStripMenuItem.Text = "继续执行";
            继续执行ToolStripMenuItem.Click += 继续执行ToolStripMenuItem_Click;
            // 
            // dataGridView1
            // 
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Columns.AddRange(new DataGridViewColumn[] { filename, fileExtension, filesize, filePath, Colretrun, stratTime, endTime });
            dataGridView1.ContextMenuStrip = contextMenuStrip1;
            dataGridView1.Dock = DockStyle.Fill;
            dataGridView1.Location = new Point(0, 0);
            dataGridView1.Name = "dataGridView1";
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.Size = new Size(617, 521);
            dataGridView1.TabIndex = 0;
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
            // 
            // filename
            // 
            filename.HeaderText = "文件名";
            filename.Name = "filename";
            // 
            // fileExtension
            // 
            fileExtension.HeaderText = "拓展名";
            fileExtension.Name = "fileExtension";
            // 
            // filesize
            // 
            filesize.HeaderText = "文件大小";
            filesize.Name = "filesize";
            // 
            // filePath
            // 
            filePath.HeaderText = "文件路径";
            filePath.Name = "filePath";
            // 
            // Colretrun
            // 
            Colretrun.HeaderText = "处理结果";
            Colretrun.Name = "Colretrun";
            Colretrun.Resizable = DataGridViewTriState.True;
            Colretrun.SortMode = DataGridViewColumnSortMode.Automatic;
            // 
            // stratTime
            // 
            stratTime.HeaderText = "开始时间";
            stratTime.Name = "stratTime";
            // 
            // endTime
            // 
            endTime.HeaderText = "结束时间";
            endTime.Name = "endTime";
            // 
            // contextMenuStrip1
            // 
            contextMenuStrip1.Items.AddRange(new ToolStripItem[] { toolStripMenuItem1, ToolStripMenuItem3, ToolStripMenuItem2 });
            contextMenuStrip1.Name = "contextMenuStrip1";
            contextMenuStrip1.Size = new Size(125, 70);
            // 
            // toolStripMenuItem1
            // 
            toolStripMenuItem1.Name = "toolStripMenuItem1";
            toolStripMenuItem1.Size = new Size(124, 22);
            toolStripMenuItem1.Text = "处理文件";
            toolStripMenuItem1.Click += toolStripMenuItem1_Click;
            // 
            // ToolStripMenuItem3
            // 
            ToolStripMenuItem3.Name = "ToolStripMenuItem3";
            ToolStripMenuItem3.Size = new Size(124, 22);
            ToolStripMenuItem3.Text = "删除文件";
            ToolStripMenuItem3.Click += ToolStripMenuItem3_Click;
            // 
            // ToolStripMenuItem2
            // 
            ToolStripMenuItem2.Name = "ToolStripMenuItem2";
            ToolStripMenuItem2.Size = new Size(124, 22);
            ToolStripMenuItem2.Text = "查看日志";
            // 
            // DPC
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(866, 566);
            Controls.Add(splitContainer1);
            Controls.Add(statusStrip2);
            Controls.Add(statusStrip1);
            Name = "DPC";
            Text = "AVEVA数据处理中心";
            Load += DPC_Load;
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            statusStrip2.ResumeLayout(false);
            statusStrip2.PerformLayout();
            splitContainer1.Panel1.ResumeLayout(false);
            splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainer1).EndInit();
            splitContainer1.ResumeLayout(false);
            contextMenuStrip2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            contextMenuStrip1.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private StatusStrip statusStrip1;
        private ToolStripDropDownButton toolStripDropDownButton2;
        private ToolStripDropDownButton toolStripDropDownButton3;
        private ToolStripDropDownButton toolStripDropDownButton4;
        private ToolStripDropDownButton toolStripDropDownButton5;
        private ToolStripDropDownButton toolStripDropDownButton7;
        private ToolStripSplitButton toolStripSplitButton1;
        private ToolStripSplitButton toolStripSplitButton2;
        private ImageList imageList1;
        private StatusStrip statusStrip2;
        private ToolStripStatusLabel toolStripStatusLabel1;
        private ToolStripStatusLabel toolStripStatusLabel4;
        private ToolStripStatusLabel toolStripStatusLabel2;
        private ToolStripStatusLabel toolStripStatusLabel5;
        private ToolStripStatusLabel toolStripStatusLabel3;
        private ToolStripStatusLabel toolStripStatusLabel6;
        private SplitContainer splitContainer1;
        private TreeView treeView1;
        private DataGridView dataGridView1;
        private ContextMenuStrip contextMenuStrip2;
        private ToolStripMenuItem 批量处理ToolStripMenuItem;
        private ToolStripMenuItem 批量删除ToolStripMenuItem;
        private ContextMenuStrip contextMenuStrip1;
        private ToolStripMenuItem toolStripMenuItem1;
        private ToolStripMenuItem ToolStripMenuItem3;
        private ToolStripMenuItem ToolStripMenuItem2;
        private ToolStripStatusLabel toolStripStatusLabel7;
        private ToolStripStatusLabel toolStripStatusLabel8;
        private ToolStripSplitButton toolStripSplitButton3;
        private ToolStripSplitButton toolStripSplitButton4;
        private DataGridViewTextBoxColumn filename;
        private DataGridViewTextBoxColumn fileExtension;
        private DataGridViewTextBoxColumn filesize;
        private DataGridViewTextBoxColumn filePath;
        private DataGridViewLinkColumn Colretrun;
        private DataGridViewTextBoxColumn stratTime;
        private DataGridViewTextBoxColumn endTime;
        private ToolStripMenuItem 继续执行ToolStripMenuItem;
    }
}
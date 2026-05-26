using System.Collections.Generic;

/// <summary>
/// 树形节点数据传输对象（DTO），解耦类库与 UI 控件，避免直接引用 Windows.Forms.TreeNode
/// </summary>
public class TreeNodeData
{
    /// <summary>
    /// 节点在 UI 上显示的文本
    /// </summary>
    public string NodeName { get; set; } = string.Empty;

    /// <summary>
    /// 节点携带的隐藏数据（通常存放磁盘完整路径）
    /// </summary>
    public object Tag { get; set; }

    /// <summary>
    /// 当前节点的子节点集合
    /// </summary>
    public List<TreeNodeData> ChildNodes { get; set; } = new List<TreeNodeData>();
}

namespace 重构DPC
{
    /// <summary>
    /// 应用程序入口类
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// 应用程序的主入口点，启动 AVEVA 数据处理中心主窗体
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new DPC());
        }
    }
}

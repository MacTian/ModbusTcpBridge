namespace ModbusTcpBridge.App;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetDefaultFont(new Font("Microsoft YaHei UI", 9F));
        Application.Run(new FormMain());
    }
}

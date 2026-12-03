namespace Blik;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args is ["--apply-update", var parent, var installed] && int.TryParse(parent, out int parentId))
        {
            AppUpdates.Apply(parentId, installed);
            return;
        }
        if (args is ["--cleanup-update", var helper, var staged] && int.TryParse(helper, out int helperId))
            AppUpdates.Cleanup(helperId, staged);
        Application.Run(new Dashboard());
    }
}

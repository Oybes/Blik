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
        bool background = args is ["--background"];
        using var instance = new Mutex(true, @"Local\Oybes.Blik.Instance", out bool first);
        using var activate = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Oybes.Blik.Show");
        if (!first)
        {
            if (!background) activate.Set();
            return;
        }

        try
        {
            using var context = new ApplicationContext();
            using var dashboard = new Dashboard();
            dashboard.FormClosed += (_, _) => context.ExitThread();
            if (background) dashboard.StartInBackground();
            else dashboard.ShowDashboard();
            var wait = ThreadPool.RegisterWaitForSingleObject(activate, (_, _) =>
            {
                try { dashboard.BeginInvoke(dashboard.ShowDashboard); }
                catch (InvalidOperationException) { } // The dashboard is closing.
            }, null, Timeout.Infinite, executeOnlyOnce: false);
            try { Application.Run(context); }
            finally { wait.Unregister(null); }
        }
        finally { instance.ReleaseMutex(); }
    }
}

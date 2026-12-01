namespace GameDiscLauncher;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            var configuration = LauncherConfiguration.Load(AppContext.BaseDirectory);
            Application.Run(new LauncherForm(configuration));
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"No se pudo iniciar el launcher.\n\n{exception.Message}",
                "Launcher",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}

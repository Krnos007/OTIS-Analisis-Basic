namespace OTIS.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var initialFile = args.Length > 0 ? args[0] : null;
        var initialSheet = args.Length > 1 ? args[1] : null;
        Application.Run(new MainForm(initialFile, initialSheet));
    }
}

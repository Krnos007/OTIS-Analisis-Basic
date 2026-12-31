namespace OTIS.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var filePath = args.Length > 0 ? args[0] : null;
        var sheetName = args.Length > 1 ? args[1] : null;
        Application.Run(new MainForm(filePath, sheetName));
    }
}

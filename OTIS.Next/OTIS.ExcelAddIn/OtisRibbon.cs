using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ExcelDna.Integration.CustomUI;

namespace OTIS.ExcelAddIn;

/// <summary>
/// Native Excel entry point. The active workbook is handed to OTIS as a read-only input.
/// </summary>
[ComVisible(true)]
public sealed class OtisRibbon : ExcelRibbon
{
    public override string GetCustomUI(string ribbonId) => """
        <customUI xmlns="http://schemas.microsoft.com/office/2009/07/customui">
          <ribbon>
            <tabs>
              <tab id="tabOtis" label="OTIS">
                <group id="groupOtisAnalysis" label="Análisis offline">
                  <button id="btnAnalyzeActiveWorkbook"
                          label="Analizar libro activo"
                          size="large"
                          imageMso="TableAnalyze"
                          screentip="Analizar el libro activo"
                          supertip="Abre OTIS con el libro y la hoja activos. El archivo original se procesa sin modificarlo."
                          onAction="OnAnalyzeActiveWorkbook"/>
                  <button id="btnOpenOtis"
                          label="Abrir OTIS"
                          imageMso="TableInsertDialog"
                          screentip="Abrir OTIS Análisis Basic"
                          supertip="Abre la aplicación OTIS para seleccionar archivos Excel y CSV localmente."
                          onAction="OnOpenDesktop"/>
                  <button id="btnAboutOtis"
                          label="Acerca de OTIS"
                          imageMso="Info"
                          onAction="OnAbout"/>
                </group>
              </tab>
            </tabs>
          </ribbon>
        </customUI>
        """;

    public void OnAnalyzeActiveWorkbook(IRibbonControl control)
    {
        try
        {
            dynamic excel = ExcelDna.Integration.ExcelDnaUtil.Application;
            dynamic workbook = excel.ActiveWorkbook;
            if (workbook is null)
            {
                MessageBox.Show("No hay ningún libro activo en Excel.", "OTIS Análisis Basic",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var workbookPath = Convert.ToString(workbook.FullName);
            var workbookDirectory = Convert.ToString(workbook.Path);
            if (string.IsNullOrWhiteSpace(workbookDirectory) || string.IsNullOrWhiteSpace(workbookPath))
            {
                MessageBox.Show("Guarda primero el libro en formato XLSX o XLSM. OTIS necesita una ruta local para procesarlo.",
                    "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!IsSupportedWorkbookPath(workbookPath))
            {
                MessageBox.Show("El libro activo debe estar guardado como XLSX, XLSM o CSV.",
                    "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var sheetName = Convert.ToString(excel.ActiveSheet?.Name);
            LaunchDesktop(workbookPath, sheetName);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo transferir el libro activo a OTIS. {ex.GetBaseException().Message}",
                "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void OnOpenDesktop(IRibbonControl control) => LaunchDesktop(null, null);

    public static bool IsSupportedWorkbookPath(string? path)
    {
        var extension = Path.GetExtension(path ?? string.Empty);
        return extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".xlsm", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".csv", StringComparison.OrdinalIgnoreCase);
    }

    private static void LaunchDesktop(string? workbookPath, string? sheetName)
    {
        var xllPath = ExcelDna.Integration.ExcelDnaUtil.XllPath;
        var addInDirectory = Path.GetDirectoryName(xllPath)
            ?? throw new InvalidOperationException("No se pudo determinar la carpeta del complemento.");
        var installDirectory = Directory.GetParent(addInDirectory)?.FullName
            ?? throw new InvalidOperationException("No se pudo determinar la carpeta de instalación.");
        var desktopPath = Path.Combine(installDirectory, "OTIS.Desktop.exe");

        if (!File.Exists(desktopPath))
        {
            MessageBox.Show("No se encontró OTIS.Desktop.exe junto al complemento. Repara la instalación de OTIS.",
                "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = desktopPath,
            UseShellExecute = false,
            WorkingDirectory = installDirectory
        };
        if (!string.IsNullOrWhiteSpace(workbookPath))
        {
            startInfo.ArgumentList.Add(workbookPath);
            if (!string.IsNullOrWhiteSpace(sheetName))
                startInfo.ArgumentList.Add(sheetName);
        }
        Process.Start(startInfo);
    }

    public void OnAbout(IRibbonControl control)
    {
        MessageBox.Show(
            "OTIS Análisis Basic\nComplemento de Microsoft Excel\nProcesamiento local y sin enviar libros a la nube.\n\n" +
            $"Versión: {Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0"}",
            "Acerca de OTIS", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

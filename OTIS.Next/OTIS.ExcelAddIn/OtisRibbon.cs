using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ExcelDna.Integration.CustomUI;

namespace OTIS.ExcelAddIn;

/// <summary>
/// First native Excel ribbon entry point. Analytical processing remains in OTIS.Engine;
/// the desktop client is opened for workflows not yet exposed in the worksheet UI.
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
                  <button id="btnOpenOtis"
                          label="Abrir OTIS"
                          size="large"
                          imageMso="TableInsertDialog"
                          screentip="Abrir OTIS Análisis Basic"
                          supertip="Abre la aplicación OTIS para analizar archivos Excel y CSV localmente."
                          onAction="OnOpenDesktop"/>
                  <button id="btnAnalyzeActiveWorkbook"
                          label="Analizar libro activo"
                          size="large"
                          imageMso="TableAnalyze"
                          screentip="Enviar el libro activo a OTIS"
                          supertip="Abre OTIS con la ruta del libro y la hoja activa. El libro se procesa localmente y en modo de solo lectura."
                          onAction="OnAnalyzeActiveWorkbook"/>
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

    public void OnOpenDesktop(IRibbonControl control)
    {
        try { LaunchDesktop(); }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo abrir OTIS. {ex.GetBaseException().Message}",
                "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void OnAnalyzeActiveWorkbook(IRibbonControl control)
    {
        try
        {
            dynamic excel = ExcelDna.Integration.ExcelDnaUtil.Application;
            dynamic workbook = excel.ActiveWorkbook;
            if (workbook is null)
            {
                MessageBox.Show("Abre primero un libro en Excel.", "OTIS Análisis Basic",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var workbookPath = Convert.ToString(workbook.FullName) ?? "";
            if (string.IsNullOrWhiteSpace(workbookPath) || !File.Exists(workbookPath))
            {
                MessageBox.Show("Guarda primero el libro en el equipo. OTIS necesita una ruta local para procesarlo.",
                    "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var extension = Path.GetExtension(workbookPath);
            if (!extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".xlsm", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Esta versión admite libros XLSX/XLSM y archivos CSV. Guarda o exporta el libro a uno de esos formatos.",
                    "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string sheetName = "";
            if (!extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
            {
                dynamic activeSheet = excel.ActiveSheet;
                sheetName = Convert.ToString(activeSheet.Name) ?? "";
            }

            LaunchDesktop(workbookPath, sheetName);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo obtener el libro activo de Excel. {ex.GetBaseException().Message}",
                "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void LaunchDesktop(string? filePath = null, string? sheetName = null)
    {
        var xllPath = ExcelDna.Integration.ExcelDnaUtil.XllPath;
        var addInDirectory = Path.GetDirectoryName(xllPath)
            ?? throw new InvalidOperationException("No se pudo determinar la carpeta del complemento.");
        var installDirectory = Directory.GetParent(addInDirectory)?.FullName
            ?? throw new InvalidOperationException("No se pudo determinar la carpeta de instalación.");
        var desktopPath = Path.Combine(installDirectory, "OTIS.Desktop.exe");

        if (!File.Exists(desktopPath))
            throw new FileNotFoundException("No se encontró OTIS.Desktop.exe. Repara la instalación de OTIS.", desktopPath);

        var startInfo = new ProcessStartInfo
        {
            FileName = desktopPath,
            UseShellExecute = true,
            WorkingDirectory = installDirectory
        };
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            startInfo.ArgumentList.Add(filePath);
            startInfo.ArgumentList.Add(sheetName ?? "");
        }
        Process.Start(startInfo);
    }

    public void OnAbout(IRibbonControl control)
    {
        MessageBox.Show(
            "OTIS Análisis Basic\nComplemento de Microsoft Excel\nProcesamiento local y sin enviar libros a la nube.\n\n" +
            $"Versión: {Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0"}",
            "Acerca de OTIS",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }
}

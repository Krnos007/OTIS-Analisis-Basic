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
        try
        {
            var xllPath = ExcelDna.Integration.ExcelDnaUtil.XllPath;
            var addInDirectory = Path.GetDirectoryName(xllPath)
                ?? throw new InvalidOperationException("No se pudo determinar la carpeta del complemento.");
            var installDirectory = Directory.GetParent(addInDirectory)?.FullName
                ?? throw new InvalidOperationException("No se pudo determinar la carpeta de instalación.");
            var desktopPath = Path.Combine(installDirectory, "OTIS.Desktop.exe");

            if (!File.Exists(desktopPath))
            {
                MessageBox.Show(
                    "No se encontró OTIS.Desktop.exe junto al complemento. Repara la instalación de OTIS.",
                    "OTIS Análisis Basic",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = desktopPath,
                UseShellExecute = true,
                WorkingDirectory = installDirectory
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"No se pudo abrir OTIS. {ex.Message}",
                "OTIS Análisis Basic",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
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

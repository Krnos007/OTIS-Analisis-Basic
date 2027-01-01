using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ExcelDna.Integration.CustomUI;

namespace OTIS.ExcelAddIn;

/// <summary>Excel ribbon entry point. All analysis remains in the local OTIS Desktop application.</summary>
[ComVisible(true)]
[Guid("6B82EFA7-9A64-4F70-A75D-42A3E5D6C801")]
public sealed class OtisRibbon : ExcelRibbon
{
    public override string GetCustomUI(string ribbonId) => """
        <customUI xmlns="http://schemas.microsoft.com/office/2009/07/customui">
          <ribbon>
            <tabs>
              <tab id="tabOtis" label="OTIS">
                <group id="groupOtisStart" label="Inicio">
                  <button id="btnAnalyzeActiveWorkbook" label="Analizar libro activo" size="large"
                          imageMso="TableAnalyze" screentip="Analizar libro activo"
                          supertip="Abre OTIS con el archivo y la hoja activos, sin modificar el original."
                          onAction="OnAnalyzeActiveWorkbook"/>
                  <button id="btnOpenOtis" label="Abrir OTIS" size="large" imageMso="FileOpen"
                          screentip="Abrir OTIS Análisis Basic"
                          supertip="Abre la aplicación para seleccionar o arrastrar varios archivos."
                          onAction="OnOpenDesktop"/>
                </group>
                <group id="groupOtisModules" label="Módulos de análisis">
                  <menu id="menuOtisModules" label="Seleccionar módulo" size="large" imageMso="TableAnalyze">
                    <button id="moduleReadRecords" label="Leer y explorar registros" onAction="OnLaunchModule"/>
                    <button id="moduleSummaryCdr" label="Estadísticas CDR" onAction="OnLaunchModule"/>
                    <button id="moduleSummarySms" label="Estadísticas SMS" onAction="OnLaunchModule"/>
                    <button id="moduleSummaryLocations" label="Análisis de antenas" onAction="OnLaunchModule"/>
                    <button id="moduleCompareLocations" label="Comparar ubicaciones" onAction="OnLaunchModule"/>
                    <button id="moduleSeparate" label="Separar comunicaciones" onAction="OnLaunchModule"/>
                    <button id="moduleCommonContacts" label="Contactos comunes" onAction="OnLaunchModule"/>
                    <button id="moduleRelationshipGraph" label="Grafo de relaciones" onAction="OnLaunchModule"/>
                    <button id="moduleGlobalSearch" label="Búsqueda global" onAction="OnLaunchModule"/>
                    <button id="moduleCompareFiles" label="Comparar archivos" onAction="OnLaunchModule"/>
                    <button id="moduleMergeFiles" label="Unir archivos" onAction="OnLaunchModule"/>
                    <button id="moduleDeduplicate" label="Deduplicar registros" onAction="OnLaunchModule"/>
                    <button id="moduleNormalizePhones" label="Normalizar teléfonos" onAction="OnLaunchModule"/>
                    <button id="moduleValidate" label="Validar registros" onAction="OnLaunchModule"/>
                  </menu>
                </group>
                <group id="groupOtisHelp" label="Ayuda">
                  <button id="btnAboutOtis" label="Acerca de OTIS" imageMso="Info" onAction="OnAbout"/>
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
            var context = GetActiveWorkbookContext();
            if (context.Path is null)
            {
                MessageBox.Show("No hay un libro activo guardado. Abre o guarda un archivo compatible primero.",
                    "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            LaunchDesktop(context.Path, context.Sheet, null);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo transferir el libro activo a OTIS. {ex.GetBaseException().Message}",
                "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void OnLaunchModule(IRibbonControl control)
    {
        var operation = control.Id switch
        {
            "moduleReadRecords" => "read_records",
            "moduleSummaryCdr" => "summary_cdr",
            "moduleSummarySms" => "summary_sms",
            "moduleSummaryLocations" => "summary_locations",
            "moduleCompareLocations" => "compare_locations",
            "moduleSeparate" => "separate_communications",
            "moduleCommonContacts" => "common_contacts",
            "moduleRelationshipGraph" => "relationship_graph",
            "moduleGlobalSearch" => "global_search",
            "moduleCompareFiles" => "compare_files",
            "moduleMergeFiles" => "merge_files",
            "moduleDeduplicate" => "deduplicate_exact",
            "moduleNormalizePhones" => "normalize_phones",
            "moduleValidate" => "validate_records",
            _ => throw new ArgumentException("Módulo OTIS desconocido.")
        };
        try
        {
            // A module must remain launchable even when the active workbook is unsaved or unsupported.
            // In that case OTIS opens normally and the user can select files in Desktop.
            var context = GetOptionalActiveWorkbookContext();
            LaunchDesktop(context.Path, context.Sheet, operation);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo abrir el módulo OTIS. {ex.GetBaseException().Message}",
                "OTIS Análisis Basic", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void OnOpenDesktop(IRibbonControl control) => LaunchDesktop(null, null, null);

    public static bool IsSupportedWorkbookPath(string? path)
    {
        var extension = Path.GetExtension(path ?? string.Empty);
        return extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".xlsm", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".csv", StringComparison.OrdinalIgnoreCase);
    }

    private static (string? Path, string? Sheet) GetActiveWorkbookContext()
    {
        dynamic excel = ExcelDna.Integration.ExcelDnaUtil.Application;
        dynamic workbook = excel.ActiveWorkbook;
        if (workbook is null) return (null, null);
        var workbookPath = Convert.ToString(workbook.FullName);
        var workbookDirectory = Convert.ToString(workbook.Path);
        if (string.IsNullOrWhiteSpace(workbookDirectory) || string.IsNullOrWhiteSpace(workbookPath))
            throw new InvalidOperationException("Guarda primero el libro como XLSX, XLSM o CSV.");
        if (!IsSupportedWorkbookPath(workbookPath))
            throw new InvalidOperationException("El libro activo debe estar guardado como XLSX, XLSM o CSV.");
        var sheetName = Convert.ToString(excel.ActiveSheet?.Name);
        return (workbookPath, sheetName);
    }

    private static (string? Path, string? Sheet) GetOptionalActiveWorkbookContext()
    {
        try { return GetActiveWorkbookContext(); }
        catch (InvalidOperationException) { return (null, null); }
    }

    private static void LaunchDesktop(string? workbookPath, string? sheetName, string? operation)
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
        startInfo.ArgumentList.Add(workbookPath ?? string.Empty);
        startInfo.ArgumentList.Add(sheetName ?? string.Empty);
        startInfo.ArgumentList.Add(operation ?? string.Empty);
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

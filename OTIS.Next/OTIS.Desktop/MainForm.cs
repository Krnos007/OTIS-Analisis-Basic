using System.Text.Json;
using System.Data;
using System.Diagnostics;
using OTIS.Engine;

namespace OTIS.Desktop;

public sealed class MainForm : Form
{
    private readonly TextBox _file = new() { Dock = DockStyle.Fill, ReadOnly = true, PlaceholderText = "Añade archivos CSV, XLSX o XLSM…" };
    private readonly List<string> _inputFiles = [];
    private readonly ListBox _fileList = new() { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
    private readonly Panel _dropZone = new() { Dock = DockStyle.Fill, AllowDrop = true, BorderStyle = BorderStyle.FixedSingle, MinimumSize = new Size(220, 86) };
    private readonly ComboBox _themeSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly TextBox _sheet = new() { Width = 180, PlaceholderText = "Nombre de hoja (opcional)" };
    private readonly ComboBox _operation = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly ComboBox _collectionSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly Dictionary<string, JsonElement> _resultCollections = new(StringComparer.Ordinal);
    private readonly TextBox _options = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Consolas", 9), Text = "{}", Visible = false };
    private readonly FlowLayoutPanel _parameterPanel = new() { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, Padding = new Padding(4) };
    private readonly CheckBox _advancedMode = new() { Text = "Editar parámetros JSON (avanzado)", AutoSize = true };
    private readonly Dictionary<string, Control> _parameterFields = new(StringComparer.Ordinal);
    private readonly TextBox _output = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill, Font = new Font("Consolas", 9) };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly TextBox _filter = new() { Dock = DockStyle.Fill, PlaceholderText = "Filtrar resultados…" };
    private readonly Button _run = new() { Text = "Ejecutar análisis", AutoSize = true };
    private readonly Button _save = new() { Text = "Guardar JSON", AutoSize = true, Enabled = false };
    private readonly Button _exportExcel = new() { Text = "Exportar libro OTIS…", AutoSize = true, Enabled = false };
    private readonly Button _openSource = new() { Text = "Abrir fuente de fila seleccionada", AutoSize = true, Enabled = false };
    private readonly Button _navigateExcel = new() { Text = "Ir a fila en Excel", AutoSize = true, Enabled = false };
    private readonly Label _rowCount = new() { AutoSize = true, Text = "0 filas" };
    private readonly Label _status = new() { AutoSize = true, Text = "Listo. El procesamiento se realiza localmente." };
    private string? _lastJson;

    private sealed record OperationChoice(string Name, string Label);

    private static readonly OperationChoice[] OperationsList =
    [
        new("read_records", "Leer registros"), new("summary_cdr", "Estadísticas CDR"),
        new("summary_sms", "Estadísticas SMS"), new("summary_locations", "Estadísticas de antenas"),
        new("compare_locations", "Comparar ubicaciones"), new("separate_communications", "Separar comunicaciones"),
        new("common_contacts", "Contactos comunes"), new("relationship_graph", "Grafo de relaciones"),
        new("global_search", "Búsqueda global"), new("compare_files", "Comparar archivos"),
        new("merge_files", "Unir archivos"), new("deduplicate_exact", "Deduplicar registros"),
        new("normalize_phones", "Normalizar teléfonos"), new("validate_records", "Validar registros")
    ];

    public MainForm(string? initialFilePath = null, string? initialSheetName = null, string? initialOperationName = null)
    {
        Text = "OTIS Análisis Basic";
        Width = 1180; Height = 780; MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BuildLayout();
        _operation.DataSource = OperationsList.ToList();
        _operation.DisplayMember = "Label";
        _operation.ValueMember = "Name";
        if (!string.IsNullOrWhiteSpace(initialOperationName) && OperationsList.Any(x => x.Name == initialOperationName))
            _operation.SelectedValue = initialOperationName;
        _operation.SelectedIndexChanged += (_, _) => BuildParameterControls();
        _themeSelector.Items.AddRange(new object[] { "Claro", "Oscuro", "Azul profesional", "Grafito" });
        _themeSelector.SelectedItem = LoadThemePreference();
        _themeSelector.SelectedIndexChanged += (_, _) => ApplyTheme(_themeSelector.SelectedItem?.ToString() ?? "Claro", save: true);
        _fileList.SelectedIndexChanged += (_, _) => UpdateFileActions();
        ConfigureDropTarget(_dropZone);
        ConfigureDropTarget(_fileList);
        _collectionSelector.SelectedIndexChanged += (_, _) => DisplaySelectedCollection();
        _advancedMode.CheckedChanged += (_, _) =>
        {
            _options.Visible = _advancedMode.Checked;
            _parameterPanel.Visible = !_advancedMode.Checked;
        };
        BuildParameterControls();
        _run.Click += async (_, _) => await RunAnalysisAsync();
        _save.Click += (_, _) => SaveResult();
        _exportExcel.Click += (_, _) => ExportTable();
        _openSource.Click += (_, _) => OpenSelectedSource();
        _navigateExcel.Click += (_, _) => NavigateToSelectedExcelRow();
        _grid.SelectionChanged += (_, _) => UpdateSourceButton();
        _filter.TextChanged += (_, _) => ApplyGridFilter();
        _grid.CellDoubleClick += (_, e) => ShowSourceLocation(e.RowIndex);
        ApplyTheme(_themeSelector.SelectedItem?.ToString() ?? "Claro", save: false);

        if (!string.IsNullOrWhiteSpace(initialFilePath))
        {
            var fullPath = Path.GetFullPath(initialFilePath);
            if (File.Exists(fullPath))
            {
                AddFiles([fullPath]);
                _sheet.Text = initialSheetName ?? "";
                _status.Text = "Libro recibido desde Excel. Selecciona la operación y ejecuta el análisis local.";
                Text = "OTIS Análisis Basic — " + Path.GetFileName(fullPath);
            }
            else
            {
                _status.Text = "Excel envió una ruta que ya no existe. Selecciona el archivo manualmente.";
            }
        }
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 5 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, AutoSize = true };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var heading = new Label { Text = "OTIS ANÁLISIS BASIC", Font = new Font("Segoe UI", 19, FontStyle.Bold), AutoSize = true, Padding = new Padding(0, 0, 0, 2) };
        var headingStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        headingStack.Controls.Add(heading);
        headingStack.Controls.Add(new Label { Text = "Plataforma local de análisis y trazabilidad de datos", AutoSize = true, ForeColor = SystemColors.GrayText });
        header.Controls.Add(headingStack, 0, 0);
        var themePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
        themePanel.Controls.Add(new Label { Text = "Apariencia", AutoSize = true, Padding = new Padding(0, 6, 6, 0) });
        themePanel.Controls.Add(_themeSelector);
        header.Controls.Add(themePanel, 1, 0);
        root.Controls.Add(header, 0, 0);

        var inputGroup = new GroupBox { Text = " 1 · ARCHIVOS DE ENTRADA ", Dock = DockStyle.Fill, Padding = new Padding(10), MinimumSize = new Size(0, 160) };
        var inputLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        inputLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var fileToolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        fileToolbar.Controls.Add(_file);
        _file.Width = 430;
        var browse = new Button { Text = "＋ Añadir archivos", AutoSize = true, Height = 34 };
        browse.Click += (_, _) => SelectFile();
        var remove = new Button { Text = "Quitar seleccionado", AutoSize = true, Height = 34 };
        remove.Click += (_, _) => RemoveSelectedFile();
        var clear = new Button { Text = "Limpiar", AutoSize = true, Height = 34 };
        clear.Click += (_, _) => { _inputFiles.Clear(); RefreshFileList(); ResetResultState(); };
        fileToolbar.Controls.Add(browse); fileToolbar.Controls.Add(remove); fileToolbar.Controls.Add(clear);
        inputLayout.Controls.Add(fileToolbar, 0, 0);
        var fileBody = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 6, 0, 0) };
        fileBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        fileBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        fileBody.Controls.Add(_fileList, 0, 0);
        var dropText = new Label { Text = "ARRASTRA Y SUELTA AQUÍ\n\nCSV  ·  XLSX  ·  XLSM\n\nO pulsa «Añadir archivos»", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 10, FontStyle.Bold), Padding = new Padding(8) };
        _dropZone.Controls.Add(dropText);
        ConfigureDropTarget(dropText);
        fileBody.Controls.Add(_dropZone, 1, 0);
        inputLayout.Controls.Add(fileBody, 0, 1);
        inputGroup.Controls.Add(inputLayout);
        root.Controls.Add(inputGroup, 0, 1);

        var config = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(0, 8, 0, 8) };
        config.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        config.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        config.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var operationRow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        operationRow.Controls.Add(new Label { Text = "Operación", AutoSize = true, Padding = new Padding(0, 7, 8, 0) });
        operationRow.Controls.Add(_operation);
        operationRow.Controls.Add(_advancedMode);
        config.Controls.Add(operationRow, 0, 0);
        config.Controls.Add(_parameterPanel, 0, 1);
        config.Controls.Add(_options, 0, 1);
        config.Controls.Add(new Label { Text = "Los parámetros se muestran según la operación. El modo JSON queda disponible para ajustes avanzados.", AutoSize = true, ForeColor = SystemColors.GrayText }, 0, 2);
        root.Controls.Add(config, 0, 2);

        var resultPanel = new GroupBox { Text = "Resultados: tabla filtrable y detalle JSON", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var tableTab = new TabPage("Tabla");
        var tableLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        tableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        tableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var collectionRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        collectionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        collectionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        collectionRow.Controls.Add(new Label { Text = "Conjunto de resultados:", AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 7, 8, 0) }, 0, 0);
        collectionRow.Controls.Add(_collectionSelector, 1, 0);
        tableLayout.Controls.Add(collectionRow, 0, 0);
        tableLayout.Controls.Add(_filter, 0, 1);
        tableLayout.Controls.Add(_grid, 0, 2);
        tableTab.Controls.Add(tableLayout);
        var jsonTab = new TabPage("JSON");
        jsonTab.Controls.Add(_output);
        tabs.TabPages.Add(tableTab); tabs.TabPages.Add(jsonTab);
        resultPanel.Controls.Add(tabs);
        root.Controls.Add(resultPanel, 0, 3);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 8, 0, 0) };
        footer.Controls.Add(_run); footer.Controls.Add(_save); footer.Controls.Add(_exportExcel); footer.Controls.Add(_openSource); footer.Controls.Add(_navigateExcel); footer.Controls.Add(_rowCount); footer.Controls.Add(_status);
        root.Controls.Add(footer, 0, 4);
    }

    private void BuildParameterControls()
    {
        _parameterFields.Clear();
        _parameterPanel.Controls.Clear();
        var operation = _operation.SelectedValue as string ?? "read_records";
        switch (operation)
        {
            case "summary_cdr":
            case "summary_sms":
            case "summary_locations":
                AddTextOption("subject_number", "Número de interés (opcional)", "");
                break;
            case "compare_locations":
                AddTextOption("number_a", "Primer número", "");
                AddTextOption("number_b", "Segundo número", "");
                AddTextOption("window_minutes", "Ventana de tiempo (min)", "60");
                break;
            case "separate_communications":
                AddMultiOption("selected_numbers", "Números a separar (uno por línea)", "");
                break;
            case "common_contacts":
                AddMultiOption("subject_numbers", "Números de interés (uno por línea)", "");
                break;
            case "relationship_graph":
                AddMultiOption("subject_numbers", "Números iniciales (uno por línea)", "");
                AddTextOption("max_levels", "Niveles máximos", "3");
                AddTextOption("max_routes", "Rutas máximas", "5000");
                AddTextOption("max_edge_visits", "Visitas máximas de aristas", "200000");
                break;
            case "global_search":
                AddTextOption("query", "Texto que se buscará", "", true);
                AddTextOption("limit", "Máximo de resultados (1–10000)", "1000");
                break;
            case "compare_files":
                AddTextOption("second_path", "Segundo archivo (si no está en la cola)", "", false);
                AddTextOption("first_sheet", "Hoja del primer archivo (opcional)", "");
                AddTextOption("second_sheet", "Hoja del segundo archivo (opcional)", "");
                break;
            case "merge_files":
                AddMultiOption("paths", "Archivos adicionales (una ruta por línea; máximo 99)", "");
                break;
            case "normalize_phones":
                AddTextOption("national_country", "País para números nacionales (ISO, opcional)", "");
                AddMultiOption("fields", "Campos telefónicos (uno por línea)", "origin\ndestination\nnumber");
                AddCheckOption("assume_national", "Interpretar números sin prefijo como nacionales", false);
                break;
        }
        if (_parameterPanel.Controls.Count == 0)
            _parameterPanel.Controls.Add(new Label { Text = "Esta operación no requiere parámetros adicionales.", AutoSize = true, ForeColor = SystemColors.GrayText, Padding = new Padding(4, 8, 4, 4) });
    }

    private void AddTextOption(string key, string label, string value, bool required = false)
    {
        var group = new Panel { Width = 250, Height = 58, Margin = new Padding(4) };
        group.Controls.Add(new Label { Text = required ? label + " *" : label, AutoSize = true, Dock = DockStyle.Top });
        var input = new TextBox { Text = value, Dock = DockStyle.Bottom };
        group.Controls.Add(input);
        _parameterFields[key] = input;
        _parameterPanel.Controls.Add(group);
    }

    private void AddMultiOption(string key, string label, string value)
    {
        var group = new Panel { Width = 250, Height = 100, Margin = new Padding(4) };
        group.Controls.Add(new Label { Text = label, AutoSize = true, Dock = DockStyle.Top });
        var input = new TextBox { Text = value, Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        group.Controls.Add(input);
        _parameterFields[key] = input;
        _parameterPanel.Controls.Add(group);
    }

    private void AddCheckOption(string key, string label, bool value)
    {
        var input = new CheckBox { Text = label, Checked = value, AutoSize = true, Margin = new Padding(8, 12, 8, 8) };
        _parameterFields[key] = input;
        _parameterPanel.Controls.Add(input);
    }

    private Dictionary<string, JsonElement> BuildOptionsFromForm()
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (key, control) in _parameterFields)
        {
            if (control is CheckBox check)
            {
                values[key] = check.Checked;
                continue;
            }
            var text = control is TextBox box ? box.Text.Trim() : "";
            if (string.IsNullOrWhiteSpace(text))
            {
                if (key == "query")
                    throw new ArgumentException($"El campo «{key}» es obligatorio.");
                continue;
            }
            if (key is "window_minutes" or "max_levels" or "max_routes" or "max_edge_visits" or "limit")
            {
                var minimum = key == "window_minutes" ? 0 : 1;
                if (!int.TryParse(text, out var number) || number < minimum)
                    throw new FormatException(key == "window_minutes"
                        ? "«window_minutes» debe ser un entero entre 0 y 1440."
                        : $"«{key}» debe ser un número entero positivo.");
                if (key == "limit" && number > 10000)
                    throw new ArgumentException("El límite de resultados no puede superar 10000.");
                values[key] = number;
            }
            else if (key is "selected_numbers" or "subject_numbers" or "paths" or "fields")
            {
                var items = MultiValueInput.Parse(text, paths: key == "paths");
                if (items.Length > 0) values[key] = items;
                if (key == "paths" && items.Length > 99)
                    throw new ArgumentException("Puede añadir hasta 99 archivos adicionales.");
            }
            else values[key] = text;
        }
        return values.ToDictionary(pair => pair.Key, pair => JsonSerializer.SerializeToElement(pair.Value).Clone(), StringComparer.Ordinal);
    }

    private void SelectFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Seleccionar archivos para OTIS",
            Filter = "Archivos compatibles|*.csv;*.xlsx;*.xlsm|CSV|*.csv|Libros Excel|*.xlsx;*.xlsm",
            CheckFileExists = true,
            Multiselect = true
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) AddFiles(dialog.FileNames);
    }

    private void AddFiles(IEnumerable<string> paths)
    {
        var added = 0;
        foreach (var candidate in paths)
        {
            if (string.IsNullOrWhiteSpace(candidate) || !File.Exists(candidate)) continue;
            var full = Path.GetFullPath(candidate);
            var extension = Path.GetExtension(full);
            if (!extension.Equals(".csv", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".xlsm", StringComparison.OrdinalIgnoreCase)) continue;
            if (_inputFiles.Contains(full, StringComparer.OrdinalIgnoreCase)) continue;
            if (_inputFiles.Count >= 100) break;
            _inputFiles.Add(full);
            added++;
        }
        RefreshFileList();
        if (added > 0) ResetResultState();
        _status.Text = added > 0
            ? $"Se añadieron {added} archivo(s). Total en la cola: {_inputFiles.Count}."
            : _inputFiles.Count == 0 ? "Arrastra archivos CSV/XLSX/XLSM o pulsa Añadir archivos." : "No se añadieron archivos nuevos.";
    }

    private void RefreshFileList()
    {
        _fileList.BeginUpdate();
        _fileList.Items.Clear();
        foreach (var path in _inputFiles) _fileList.Items.Add(path);
        _fileList.EndUpdate();
        _file.Text = _inputFiles.Count switch
        {
            0 => "No hay archivos seleccionados",
            1 => _inputFiles[0],
            _ => $"{_inputFiles.Count} archivos listos para procesar"
        };
        UpdateFileActions();
    }

    private void UpdateFileActions()
    {
        // The list selection is intentionally kept visible for predictable file removal.
    }

    private void RemoveSelectedFile()
    {
        if (_fileList.SelectedItem is string selected)
        {
            _inputFiles.RemoveAll(x => string.Equals(x, selected, StringComparison.OrdinalIgnoreCase));
            RefreshFileList();
            ResetResultState();
        }
    }

    private void ConfigureDropTarget(Control target)
    {
        target.AllowDrop = true;
        target.DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true) e.Effect = DragDropEffects.Copy;
            else e.Effect = DragDropEffects.None;
        };
        target.DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] dropped) AddFiles(dropped);
        };
    }

    private void ResetResultState()
    {
        _output.Clear(); _lastJson = null; _save.Enabled = false; _exportExcel.Enabled = false;
        _openSource.Enabled = false; _navigateExcel.Enabled = false; _grid.DataSource = null;
        _collectionSelector.DataSource = null; _resultCollections.Clear(); _rowCount.Text = "0 filas";
    }

    private async Task RunAnalysisAsync()
    {
        if (_inputFiles.Count == 0)
        {
            MessageBox.Show(this, "Añade al menos un archivo CSV, XLSX o XLSM. Puedes seleccionar varios o arrastrarlos al área de entrada.", "OTIS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Dictionary<string, JsonElement> options;
        try
        {
            if (_advancedMode.Checked)
            {
                using var doc = JsonDocument.Parse(_options.Text);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("Los parámetros deben ser un objeto JSON.");
                options = doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone(), StringComparer.Ordinal);
            }
            else options = BuildOptionsFromForm();
            var selectedOperation = (string?)_operation.SelectedValue ?? "read_records";
            if (selectedOperation == "compare_files" &&
                (!options.TryGetValue("second_path", out var secondPathValue) ||
                 secondPathValue.ValueKind != JsonValueKind.String ||
                 string.IsNullOrWhiteSpace(secondPathValue.GetString())) &&
                _inputFiles.Count >= 2)
            {
                using var secondPathDocument = JsonDocument.Parse(JsonSerializer.Serialize(_inputFiles[1]));
                options["second_path"] = secondPathDocument.RootElement.Clone();
            }
            OperationOptionsValidator.Validate(selectedOperation, options);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or ArgumentException)
        {
            MessageBox.Show(this, $"Parámetros no válidos: {ex.Message}", "OTIS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _run.Enabled = false; _save.Enabled = false; _openSource.Enabled = false; _navigateExcel.Enabled = false; _status.Text = "Procesando localmente…";
        _output.Clear();
        try
        {
            var operation = (string?)_operation.SelectedValue ?? "read_records";
            var paths = _inputFiles.ToArray();
            var sheet = string.IsNullOrWhiteSpace(_sheet.Text) ? null : _sheet.Text.Trim();
            var result = await Task.Run(() => Operations.ExecuteMany(operation, paths, sheet, options));
            _lastJson = JsonSerializer.Serialize(new { status = "ok", operation, result }, new JsonSerializerOptions { WriteIndented = true });
            _output.Text = _lastJson;
            PopulateResultGrid(result);
            _save.Enabled = true; _exportExcel.Enabled = _grid.Columns.Count > 0 && _grid.Rows.Cast<DataGridViewRow>().Any(r => !r.IsNewRow); UpdateRowCount(); UpdateSourceButton(); _status.Text = "Finalizado localmente. Puede exportar filas visibles o abrir el archivo fuente de una fila.";
        }
        catch (Exception ex)
        {
            _lastJson = JsonSerializer.Serialize(new { status = "error", error = new { type = ex.GetType().Name, description = ex.Message } }, new JsonSerializerOptions { WriteIndented = true });
            _output.Text = _lastJson; _grid.DataSource = null; _save.Enabled = true; _exportExcel.Enabled = false; _openSource.Enabled = false; _navigateExcel.Enabled = false; UpdateRowCount(); _status.Text = "La operación terminó con un error.";
        }
        finally { _run.Enabled = true; }
    }


    private sealed record ResultCollectionChoice(string Path, string Label);

    private void PopulateResultGrid(object result)
    {
        var json = JsonSerializer.SerializeToElement(result);
        _resultCollections.Clear();
        CollectResultArrays(json, "", _resultCollections);

        var operation = _operation.SelectedValue as string ?? "";
        string[] preferred = operation switch
        {
            _ when _resultCollections.ContainsKey("import_diagnostics") => ["import_diagnostics", "records", "results", "matches"],
            "relationship_graph" => ["directed_edges", "routes_between_subjects"],
            "common_contacts" => ["shared_contacts", "exclusive_contacts", "contacts_by_subject", "direct_subject_communications"],
            "summary_locations" => ["frequency_by_antenna", "frequency_by_area", "frequency_by_number", "activity_by_day"],
            "compare_files" => ["exact_match_groups", "only_in_a", "only_in_b"],
            "compare_locations" => ["matches"],
            "deduplicate_exact" => ["kept_records", "duplicate_records"],
            "normalize_phones" => ["results"],
            "separate_communications" => ["records"],
            "merge_files" => ["records"],
            "global_search" => ["matches"],
            "read_records" => ["records"],
            _ => ["records", "results", "matches"]
        };
        var ordered = _resultCollections.Keys
            .OrderBy(path =>
            {
                var index = Array.FindIndex(preferred, name =>
                    path.Equals(name, StringComparison.Ordinal) ||
                    path.StartsWith(name + ".", StringComparison.Ordinal));
                return index < 0 ? int.MaxValue : index;
            })
            .ThenBy(path => path, StringComparer.Ordinal)
            .Select(path => new ResultCollectionChoice(path,
                path.Equals("import_diagnostics", StringComparison.Ordinal)
                    ? "Diagnóstico de importación (por archivo)"
                    : path.Replace('.', ' ')))
            .ToList();

        _collectionSelector.DataSource = null;
        _collectionSelector.DisplayMember = nameof(ResultCollectionChoice.Label);
        _collectionSelector.ValueMember = nameof(ResultCollectionChoice.Path);
        _collectionSelector.DataSource = ordered;
        _collectionSelector.Enabled = ordered.Count > 0;
        if (ordered.Count > 0 && ordered[0].Path == "import_diagnostics")
            _status.Text = "Importación revisada. Selecciona «Diagnóstico de importación (por archivo)» para ver encabezados y campos reconocidos.";
        if (ordered.Count == 0)
        {
            var summaryTable = new DataTable();
            summaryTable.Columns.Add("Indicador", typeof(string));
            summaryTable.Columns.Add("Valor", typeof(string));
            if (json.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in json.EnumerateObject())
                {
                    if (property.Value.ValueKind is JsonValueKind.Array or JsonValueKind.Object or JsonValueKind.Null)
                        continue;
                    summaryTable.Rows.Add(property.Name, property.Value.ToString());
                }
                var hasInputCount = json.TryGetProperty("input_record_count", out var inputCount) &&
                    inputCount.ValueKind == JsonValueKind.Number;
                var inputRecords = hasInputCount ? inputCount.GetInt32() : -1;
                if (inputRecords == 0)
                    summaryTable.Rows.Add("Diagnóstico", "Los archivos se abrieron, pero no se detectaron filas de datos. Comprueba la hoja y la fila de encabezados.");
                else if (json.TryGetProperty("valid_communications", out var cdrCount) &&
                    cdrCount.ValueKind == JsonValueKind.Number && cdrCount.GetInt32() == 0 && inputRecords > 0)
                    summaryTable.Rows.Add("Diagnóstico", "Hay filas, pero no se identificaron CDR con los campos de origen y destino. Revisa los encabezados y su correspondencia.");
                else if (json.TryGetProperty("total_sms", out var smsCount) &&
                    smsCount.ValueKind == JsonValueKind.Number && smsCount.GetInt32() == 0 && inputRecords > 0)
                    summaryTable.Rows.Add("Diagnóstico", "Hay filas, pero no se identificaron SMS. Comprueba el campo Tipo, Mensaje o la estructura del archivo.");
                else if (json.TryGetProperty("location_records", out var locationCount) &&
                    locationCount.ValueKind == JsonValueKind.Number && locationCount.GetInt32() == 0 && inputRecords > 0)
                    summaryTable.Rows.Add("Diagnóstico", "No se encontraron campos de antena o coordenadas reconocibles en los registros.");
                else if (json.TryGetProperty("coincidence_count", out var coincidences) &&
                    coincidences.ValueKind == JsonValueKind.Number && coincidences.GetInt32() == 0)
                    summaryTable.Rows.Add("Diagnóstico", "No se encontraron coincidencias con los números, antenas y ventana temporal indicados.");
            }
            if (summaryTable.Rows.Count == 0)
                summaryTable.Rows.Add("Resultado", "No hay filas tabulares. Consulta el detalle JSON para ver métricas y advertencias.");
            _grid.DataSource = summaryTable;
            UpdateRowCount();
            UpdateSourceButton();
            return;
        }
        _collectionSelector.SelectedIndex = 0;
        DisplaySelectedCollection();
    }

    private static void CollectResultArrays(JsonElement element, string prefix, Dictionary<string, JsonElement> collections)
    {
        if (element.ValueKind != JsonValueKind.Object) return;
        foreach (var property in element.EnumerateObject())
        {
            var path = prefix.Length == 0 ? property.Name : prefix + "." + property.Name;
            if (property.Value.ValueKind == JsonValueKind.Array)
            {
                if (property.Value.GetArrayLength() > 0 &&
                    property.Value.EnumerateArray().Any(item => item.ValueKind == JsonValueKind.Object))
                    collections[path] = property.Value;
            }
            else if (property.Value.ValueKind == JsonValueKind.Object)
            {
                CollectResultArrays(property.Value, path, collections);
            }
        }
    }

    private void DisplaySelectedCollection()
    {
        var path = _collectionSelector.SelectedValue as string;
        if (string.IsNullOrWhiteSpace(path) || !_resultCollections.TryGetValue(path, out var rows)) return;
        var objects = rows.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object).ToList();
        var columns = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var item in objects) CollectColumns(item, "", columns);
        var resultTable = new DataTable();
        foreach (var column in columns) resultTable.Columns.Add(column, typeof(string));
        foreach (var item in objects)
        {
            var row = resultTable.NewRow();
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            Flatten(item, "", values);
            foreach (var pair in values)
                if (resultTable.Columns.Contains(pair.Key)) row[pair.Key] = pair.Value;
            resultTable.Rows.Add(row);
        }
        _grid.DataSource = resultTable;
        ApplyGridFilter();
        UpdateRowCount();
        UpdateSourceButton();
    }

    private static void CollectColumns(JsonElement element, string prefix, SortedSet<string> columns)
    {
        if (element.ValueKind != JsonValueKind.Object) { if (prefix.Length > 0) columns.Add(prefix); return; }
        foreach (var property in element.EnumerateObject())
        {
            var name = prefix.Length == 0 ? property.Name : prefix + "." + property.Name;
            if (property.Value.ValueKind == JsonValueKind.Object) CollectColumns(property.Value, name, columns);
            else columns.Add(name);
        }
    }

    private static void Flatten(JsonElement element, string prefix, Dictionary<string, string> values)
    {
        if (element.ValueKind != JsonValueKind.Object) { if (prefix.Length > 0) values[prefix] = element.ToString(); return; }
        foreach (var property in element.EnumerateObject())
        {
            var name = prefix.Length == 0 ? property.Name : prefix + "." + property.Name;
            if (property.Value.ValueKind == JsonValueKind.Object) Flatten(property.Value, name, values);
            else values[name] = property.Value.ValueKind == JsonValueKind.Array ? property.Value.GetRawText() : property.Value.ToString();
        }
    }

    private void ApplyGridFilter()
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.IsNewRow) continue;
            row.Visible = string.IsNullOrWhiteSpace(_filter.Text) ||
                row.Cells.Cast<DataGridViewCell>().Any(cell => Convert.ToString(cell.Value)?.Contains(_filter.Text.Trim(), StringComparison.OrdinalIgnoreCase) == true);
        }
        UpdateRowCount();
    }

    private void UpdateRowCount()
    {
        var total = _grid.Rows.Cast<DataGridViewRow>().Count(r => !r.IsNewRow);
        var visible = _grid.Rows.Cast<DataGridViewRow>().Count(r => !r.IsNewRow && r.Visible);
        _rowCount.Text = $"{visible:N0} de {total:N0} filas";
    }

    private void UpdateSourceButton()
    {
        var row = _grid.CurrentRow;
        var hasSource = row is not null && !row.IsNewRow &&
            !string.IsNullOrWhiteSpace(FindCell(row, "source_file")) &&
            !string.IsNullOrWhiteSpace(FindCell(row, "source_row"));
        _openSource.Enabled = hasSource;
        var extension = hasSource ? Path.GetExtension(FindCell(row!, "source_file") ?? "") : "";
        _navigateExcel.Enabled = hasSource && !string.IsNullOrWhiteSpace(FindCell(row!, "source_sheet")) &&
            (extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) || extension.Equals(".xlsm", StringComparison.OrdinalIgnoreCase));
    }

    private void ShowSourceLocation(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= _grid.Rows.Count) return;
        var row = _grid.Rows[rowIndex];
        var file = FindCell(row, "source_file");
        var sheet = FindCell(row, "source_sheet");
        var sourceRow = FindCell(row, "source_row");
        if (string.IsNullOrWhiteSpace(file) || string.IsNullOrWhiteSpace(sourceRow))
        {
            _status.Text = "Esta fila no contiene metadatos de procedencia.";
            return;
        }
        var location = $"{file}\t{sheet}\t{sourceRow}";
        Clipboard.SetText(location);
        _status.Text = $"Procedencia copiada: {file} | Hoja: {sheet ?? "(CSV)"} | Fila: {sourceRow}. Fuente sin modificar.";
    }

    private void OpenSelectedSource()
    {
        var row = _grid.CurrentRow;
        if (row is null) return;
        var file = FindCell(row, "source_file");
        var sheet = FindCell(row, "source_sheet");
        var sourceRow = FindCell(row, "source_row");
        if (string.IsNullOrWhiteSpace(file) || string.IsNullOrWhiteSpace(sourceRow))
        {
            _status.Text = "La fila seleccionada no contiene una referencia de origen completa.";
            return;
        }
        try
        {
            var fullPath = Path.GetFullPath(file);
            if (!File.Exists(fullPath))
            {
                _status.Text = $"No se encuentra el archivo fuente: {fullPath}";
                return;
            }
            Clipboard.SetText($"{fullPath}\t{sheet}\t{sourceRow}");
            Process.Start(new ProcessStartInfo { FileName = fullPath, UseShellExecute = true });
            _status.Text = $"Archivo fuente abierto. Referencia copiada: hoja {sheet ?? "(CSV)"}, fila {sourceRow}. OTIS no modifica la fuente.";
        }
        catch (Exception ex)
        {
            _status.Text = $"No se pudo abrir la fuente: {ex.Message}";
        }
    }

    private void NavigateToSelectedExcelRow()
    {
        var row = _grid.CurrentRow;
        if (row is null) return;
        var file = FindCell(row, "source_file");
        var sheet = FindCell(row, "source_sheet");
        var sourceRowText = FindCell(row, "source_row");
        if (string.IsNullOrWhiteSpace(file) || string.IsNullOrWhiteSpace(sheet) ||
            !int.TryParse(sourceRowText, out var sourceRow) || sourceRow < 1)
        {
            _status.Text = "La fila no contiene una referencia Excel válida.";
            return;
        }
        if (!OperatingSystem.IsWindows())
        {
            _status.Text = "La navegación automática requiere Windows y Excel de escritorio.";
            return;
        }
        var fullPath = Path.GetFullPath(file);
        if (!File.Exists(fullPath))
        {
            _status.Text = $"No se encuentra el archivo fuente: {fullPath}";
            return;
        }
        var extension = Path.GetExtension(fullPath);
        if (!extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".xlsm", StringComparison.OrdinalIgnoreCase))
        {
            _status.Text = "La navegación a celdas solo está disponible para libros XLSX/XLSM.";
            return;
        }
        try
        {
            var excelType = Type.GetTypeFromProgID("Excel.Application", throwOnError: false);
            if (excelType is null)
            {
                _status.Text = "Microsoft Excel de escritorio no está instalado. Puede abrir la fuente manualmente.";
                return;
            }
            dynamic excel = Activator.CreateInstance(excelType)!;
            excel.Visible = true;
            excel.DisplayAlerts = false;
            excel.AutomationSecurity = 3; // msoAutomationSecurityForceDisable: no ejecutar macros del libro.
            dynamic workbook = excel.Workbooks.Open(fullPath, 0, true);
            dynamic worksheet = workbook.Worksheets[sheet];
            worksheet.Activate();
            dynamic target = worksheet.Cells[sourceRow, 1];
            excel.Goto(target, true);
            target.Select();
            _status.Text = $"Excel abierto en {sheet}!A{sourceRow}. Libro abierto en modo solo lectura; OTIS no modifica la fuente.";
        }
        catch (Exception ex)
        {
            _status.Text = $"No se pudo navegar en Excel: {ex.GetBaseException().Message}";
        }
    }

    private static string? FindCell(DataGridViewRow row, string columnName)
    {
        foreach (DataGridViewCell cell in row.Cells)
            if (cell.OwningColumn?.Name.EndsWith(columnName, StringComparison.OrdinalIgnoreCase) == true)
                return Convert.ToString(cell.Value);
        return null;
    }


    private void ExportTable()
    {
        if (_grid.Columns.Count == 0) return;
        using var dialog = new SaveFileDialog { Filter = "Libro Excel moderno|*.xlsx", FileName = "OTIS_resultados.xlsx", AddExtension = true, DefaultExt = "xlsx" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var columns = _grid.Columns.Cast<DataGridViewColumn>().Where(column => column.Visible).ToList();
            var visibleRows = _grid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow && row.Visible).ToList();
            var resultRows = visibleRows.Select(row => (IReadOnlyList<string>)columns
                .Select(column => Convert.ToString(row.Cells[column.Index].Value, System.Globalization.CultureInfo.InvariantCulture) ?? "")
                .ToList()).ToList();

            var summaryRows = new List<IReadOnlyList<string>>
            {
                new[] { "Aplicación", "OTIS Análisis Basic" },
                new[] { "Operación", Convert.ToString(_operation.SelectedValue) ?? "" },
                new[] { "Archivos de entrada", string.Join(" | ", _inputFiles) },
                new[] { "Hoja solicitada", _sheet.Text },
                new[] { "Fecha de exportación", DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz") },
                new[] { "Filas visibles exportadas", visibleRows.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                new[] { "Filas totales en la tabla", _grid.Rows.Cast<DataGridViewRow>().Count(row => !row.IsNewRow).ToString(System.Globalization.CultureInfo.InvariantCulture) },
                new[] { "Filtro aplicado", _filter.Text },
                new[] { "Archivo original modificado", "No" }
            };
            var selectedCollection = Convert.ToString(_collectionSelector.SelectedValue) ?? "";
            summaryRows.Insert(2, new[] { "Conjunto de resultados", selectedCollection });
            summaryRows.Insert(3, new[] { "Cantidad de archivos", _inputFiles.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) });
            var provenanceRows = new List<IReadOnlyList<string>>();
            for (var index = 0; index < visibleRows.Count; index++)
            {
                var row = visibleRows[index];
                var sources = ExtractProvenance(row);
                foreach (var source in sources)
                    provenanceRows.Add(new[]
                    {
                        (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                        selectedCollection,
                        source.File,
                        source.Sheet,
                        source.Row
                    });
            }

            XlsxExporter.ExportWorkbook(dialog.FileName,
            [
                new XlsxExporter.WorksheetData("Resumen", ["Campo", "Valor"], summaryRows),
                new XlsxExporter.WorksheetData("Resultados", columns.Select(column => column.HeaderText).ToList(), resultRows),
                new XlsxExporter.WorksheetData("Procedencia", ["Registro exportado", "Conjunto", "Archivo de origen", "Hoja de origen", "Fila de origen"], provenanceRows)
            ]);
            _status.Text = $"Libro OTIS exportado: {visibleRows.Count:N0} registros y {provenanceRows.Count:N0} referencias de procedencia. El archivo fuente permanece intacto.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"No se pudo exportar el libro: {ex.Message}", "OTIS", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static List<ProvenanceExtractor.SourceReference> ExtractProvenance(DataGridViewRow row)
    {
        var cells = row.Cells.Cast<DataGridViewCell>().Select(cell =>
            new KeyValuePair<string, string?>(cell.OwningColumn?.Name ?? "",
                Convert.ToString(cell.Value, System.Globalization.CultureInfo.InvariantCulture)));
        return ProvenanceExtractor.Extract(cells);
    }


    private static string LoadThemePreference()
    {
        try
        {
            var path = Path.Combine(Application.UserAppDataPath, "preferences.json");
            if (File.Exists(path))
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path));
                var theme = document.RootElement.TryGetProperty("theme", out var value) ? value.GetString() : null;
                if (theme is "Claro" or "Oscuro" or "Azul profesional" or "Grafito") return theme;
            }
        }
        catch { }
        return "Azul profesional";
    }

    private void ApplyTheme(string theme, bool save = false)
    {
        var palette = theme switch
        {
            "Oscuro" => (Back: Color.FromArgb(30, 34, 42), Panel: Color.FromArgb(39, 45, 55), Fore: Color.FromArgb(235, 239, 245), Accent: Color.FromArgb(75, 145, 220), Grid: Color.FromArgb(34, 40, 49)),
            "Grafito" => (Back: Color.FromArgb(43, 45, 48), Panel: Color.FromArgb(55, 58, 62), Fore: Color.FromArgb(240, 240, 240), Accent: Color.FromArgb(190, 145, 75), Grid: Color.FromArgb(48, 50, 54)),
            "Claro" => (Back: Color.FromArgb(246, 248, 251), Panel: Color.White, Fore: Color.FromArgb(35, 43, 55), Accent: Color.FromArgb(35, 105, 175), Grid: Color.White),
            _ => (Back: Color.FromArgb(235, 241, 248), Panel: Color.White, Fore: Color.FromArgb(30, 48, 68), Accent: Color.FromArgb(24, 83, 135), Grid: Color.White)
        };
        BackColor = palette.Back;
        ForeColor = palette.Fore;
        void Paint(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                control.ForeColor = palette.Fore;
                control.BackColor = control is GroupBox or Panel or TableLayoutPanel or FlowLayoutPanel or TabPage
                    ? palette.Panel : palette.Back;
                if (control is Button button)
                {
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 0;
                    button.BackColor = palette.Accent;
                    button.ForeColor = Color.White;
                    button.Padding = new Padding(10, 5, 10, 5);
                    button.Cursor = Cursors.Hand;
                }
                else if (control is DataGridView grid)
                {
                    grid.BackgroundColor = palette.Grid;
                    grid.DefaultCellStyle.BackColor = palette.Grid;
                    grid.DefaultCellStyle.ForeColor = palette.Fore;
                    grid.DefaultCellStyle.SelectionBackColor = palette.Accent;
                    grid.DefaultCellStyle.SelectionForeColor = Color.White;
                    grid.ColumnHeadersDefaultCellStyle.BackColor = palette.Panel;
                    grid.ColumnHeadersDefaultCellStyle.ForeColor = palette.Fore;
                    grid.EnableHeadersVisualStyles = false;
                    grid.GridColor = palette.Back;
                }
                else if (control is TextBox or ListBox or ComboBox)
                {
                    control.BackColor = palette.Panel;
                    control.ForeColor = palette.Fore;
                }
                if (control.HasChildren) Paint(control);
            }
        }
        Paint(this);
        if (save)
        {
            try
            {
                Directory.CreateDirectory(Application.UserAppDataPath);
                File.WriteAllText(Path.Combine(Application.UserAppDataPath, "preferences.json"),
                    JsonSerializer.Serialize(new { theme }), new System.Text.UTF8Encoding(false));
            }
            catch { }
        }
    }

    private void SaveResult()
    {
        if (_lastJson is null) return;
        using var dialog = new SaveFileDialog { Filter = "Archivo JSON|*.json", FileName = "OTIS_resultado.json", AddExtension = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        File.WriteAllText(dialog.FileName, _lastJson, new System.Text.UTF8Encoding(false));
        _status.Text = "Resultado guardado localmente.";
    }
}

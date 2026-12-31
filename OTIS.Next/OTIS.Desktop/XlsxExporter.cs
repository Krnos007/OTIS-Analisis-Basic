using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace OTIS.Desktop;

/// <summary>Escribe libros XLSX nuevos, sin dependencias externas y sin modificar la fuente.</summary>
public static class XlsxExporter
{
    public sealed record WorksheetData(string Name, IReadOnlyList<string> Headers, IEnumerable<IReadOnlyList<string>> Rows);

    public static void Export(DataGridView grid, string path)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var columns = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToList();
        var rows = grid.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible).ToList();
        Export(path, columns.Select(c => c.HeaderText).ToList(),
            rows.Select(row => (IReadOnlyList<string>)columns.Select(column =>
                Convert.ToString(row.Cells[column.Index].Value, CultureInfo.InvariantCulture) ?? "").ToList()));
    }

    public static void Export(string path, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows) =>
        ExportWorkbook(path, [new WorksheetData("OTIS_Resultados", headers, rows)]);

    public static void ExportWorkbook(string path, IReadOnlyList<WorksheetData> worksheets)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(worksheets);
        if (worksheets.Count == 0) throw new ArgumentException("El libro debe contener al menos una hoja.", nameof(worksheets));
        if (worksheets.Count > 255) throw new ArgumentOutOfRangeException(nameof(worksheets), "El libro no puede superar 255 hojas.");
        var prepared = new List<(string Name, IReadOnlyList<string> Headers, List<string[]> Rows)>();
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var sheet in worksheets)
        {
            ArgumentNullException.ThrowIfNull(sheet);
            ArgumentNullException.ThrowIfNull(sheet.Headers);
            ArgumentNullException.ThrowIfNull(sheet.Rows);
            if (sheet.Headers.Count == 0) throw new ArgumentException($"La hoja {sheet.Name} no tiene columnas.");
            if (sheet.Headers.Count > 16384) throw new ArgumentOutOfRangeException(nameof(worksheets), "Excel admite como máximo 16.384 columnas.");
            var name = SanitizeSheetName(sheet.Name, usedNames);
            var rows = sheet.Rows.Select(row => row.ToArray()).ToList();
            if (rows.Count > 1_048_575) throw new ArgumentOutOfRangeException(nameof(worksheets), "Excel admite como máximo 1.048.576 filas incluida la cabecera.");
            if (rows.Any(row => row.Length != sheet.Headers.Count))
                throw new ArgumentException($"Todas las filas de {name} deben tener el mismo número de columnas que la cabecera.");
            prepared.Add((name, sheet.Headers, rows));
        }

        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        using var file = new FileStream(fullPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        using var archive = new ZipArchive(file, ZipArchiveMode.Create);
        WriteXml(archive, "[Content_Types].xml", writer =>
        {
            writer.WriteStartElement("Types", "http://schemas.openxmlformats.org/package/2006/content-types");
            writer.WriteStartElement("Default"); writer.WriteAttributeString("Extension", "rels"); writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-package.relationships+xml"); writer.WriteEndElement();
            writer.WriteStartElement("Default"); writer.WriteAttributeString("Extension", "xml"); writer.WriteAttributeString("ContentType", "application/xml"); writer.WriteEndElement();
            writer.WriteStartElement("Override"); writer.WriteAttributeString("PartName", "/xl/workbook.xml"); writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"); writer.WriteEndElement();
            for (var i = 0; i < prepared.Count; i++)
            {
                writer.WriteStartElement("Override"); writer.WriteAttributeString("PartName", $"/xl/worksheets/sheet{i + 1}.xml");
                writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"); writer.WriteEndElement();
            }
            writer.WriteEndElement();
        });
        WriteXml(archive, "_rels/.rels", writer =>
        {
            writer.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships");
            writer.WriteStartElement("Relationship"); writer.WriteAttributeString("Id", "rId1");
            writer.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument");
            writer.WriteAttributeString("Target", "xl/workbook.xml"); writer.WriteEndElement(); writer.WriteEndElement();
        });
        WriteXml(archive, "xl/workbook.xml", writer =>
        {
            writer.WriteStartElement("workbook", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
            writer.WriteAttributeString("xmlns", "r", null, "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
            writer.WriteStartElement("sheets");
            for (var i = 0; i < prepared.Count; i++)
            {
                writer.WriteStartElement("sheet"); writer.WriteAttributeString("name", prepared[i].Name);
                writer.WriteAttributeString("sheetId", (i + 1).ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("r", "id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships", $"rId{i + 1}");
                writer.WriteEndElement();
            }
            writer.WriteEndElement(); writer.WriteEndElement();
        });
        WriteXml(archive, "xl/_rels/workbook.xml.rels", writer =>
        {
            writer.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships");
            for (var i = 0; i < prepared.Count; i++)
            {
                writer.WriteStartElement("Relationship"); writer.WriteAttributeString("Id", $"rId{i + 1}");
                writer.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet");
                writer.WriteAttributeString("Target", $"worksheets/sheet{i + 1}.xml"); writer.WriteEndElement();
            }
            writer.WriteEndElement();
        });
        for (var i = 0; i < prepared.Count; i++)
        {
            var sheet = prepared[i];
            WriteXml(archive, $"xl/worksheets/sheet{i + 1}.xml", writer => WriteWorksheet(writer, sheet.Headers, sheet.Rows));
        }
    }

    private static void WriteWorksheet(XmlWriter writer, IReadOnlyList<string> headers, IReadOnlyList<string[]> rows)
    {
        writer.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
        writer.WriteStartElement("sheetViews"); writer.WriteStartElement("sheetView"); writer.WriteAttributeString("workbookViewId", "0");
        writer.WriteStartElement("pane"); writer.WriteAttributeString("ySplit", "1"); writer.WriteAttributeString("topLeftCell", "A2");
        writer.WriteAttributeString("activePane", "bottomLeft"); writer.WriteAttributeString("state", "frozen"); writer.WriteEndElement();
        writer.WriteStartElement("selection"); writer.WriteAttributeString("pane", "bottomLeft"); writer.WriteAttributeString("activeCell", "A2");
        writer.WriteAttributeString("sqref", "A2"); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
        writer.WriteStartElement("cols");
        for (var column = 0; column < headers.Count; column++)
        {
            var width = CalculateColumnWidth(headers[column], rows, column);
            writer.WriteStartElement("col");
            writer.WriteAttributeString("min", (column + 1).ToString(CultureInfo.InvariantCulture));
            writer.WriteAttributeString("max", (column + 1).ToString(CultureInfo.InvariantCulture));
            writer.WriteAttributeString("width", width.ToString("0.##", CultureInfo.InvariantCulture));
            writer.WriteAttributeString("customWidth", "1");
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
        writer.WriteStartElement("sheetData"); WriteRow(writer, 1, headers);
        for (var i = 0; i < rows.Count; i++) WriteRow(writer, i + 2, rows[i]);
        writer.WriteEndElement();
        writer.WriteStartElement("autoFilter"); writer.WriteAttributeString("ref", $"A1:{ColumnName(headers.Count)}{rows.Count + 1}");
        writer.WriteEndElement(); writer.WriteEndElement();
    }

    private static double CalculateColumnWidth(string header, IReadOnlyList<string[]> rows, int columnIndex)
    {
        const int sampleLimit = 10_000;
        const double minWidth = 10;
        const double maxWidth = 60;
        var longest = (header ?? "").Length;
        var count = Math.Min(rows.Count, sampleLimit);
        for (var i = 0; i < count; i++)
        {
            var valueLength = rows[i][columnIndex]?.Length ?? 0;
            if (valueLength > longest) longest = valueLength;
            if (longest >= maxWidth) return maxWidth;
        }
        return Math.Clamp(longest + 2d, minWidth, maxWidth);
    }

    private static string SanitizeSheetName(string? value, HashSet<string> used)
    {
        var name = string.IsNullOrWhiteSpace(value) ? "Resultados" : value.Trim();
        foreach (var invalid in new[] { ':', '\\', '/', '?', '*', '[', ']' }) name = name.Replace(invalid, '_');
        name = name.Trim('\'', ' ');
        if (name.Length == 0) name = "Resultados";
        if (name.Length > 31) name = name[..31];
        var root = name; var suffix = 2;
        while (!used.Add(name))
        {
            var tail = $"_{suffix++}";
            name = root[..Math.Min(root.Length, 31 - tail.Length)] + tail;
        }
        return name;
    }

    private static void WriteRow(XmlWriter writer, int rowNumber, IEnumerable<string> values)
    {
        writer.WriteStartElement("row"); writer.WriteAttributeString("r", rowNumber.ToString(CultureInfo.InvariantCulture));
        var col = 0;
        foreach (var rawValue in values)
        {
            var value = RemoveInvalidXmlCharacters(rawValue ?? "");
            writer.WriteStartElement("c"); writer.WriteAttributeString("r", ColumnName(++col) + rowNumber.ToString(CultureInfo.InvariantCulture));
            writer.WriteAttributeString("t", "inlineStr"); writer.WriteStartElement("is"); writer.WriteStartElement("t");
            writer.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
            writer.WriteString(value); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
        }
        writer.WriteEndElement();
    }

    private static string RemoveInvalidXmlCharacters(string value) =>
        string.Concat(value.EnumerateRunes().Where(rune =>
            rune.Value is 0x9 or 0xA or 0xD ||
            (rune.Value >= 0x20 && rune.Value <= 0xD7FF) ||
            (rune.Value >= 0xE000 && rune.Value <= 0xFFFD) ||
            (rune.Value >= 0x10000 && rune.Value <= 0x10FFFF)));

    private static string ColumnName(int number)
    {
        var name = "";
        while (number > 0) { number--; name = (char)('A' + number % 26) + name; number /= 26; }
        return name;
    }

    private static void WriteXml(ZipArchive archive, string entryName, Action<XmlWriter> write)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, CloseOutput = false });
        write(writer);
    }
}

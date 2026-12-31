using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace OTIS.Desktop;

/// <summary>Escribe libros XLSX nuevos sin paquetes externos y sin modificar el archivo fuente.</summary>
public static class XlsxExporter
{
    public static void Export(DataGridView grid, string path)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var columns = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToList();
        var rows = grid.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible).ToList();
        var headers = columns.Select(c => c.HeaderText).ToList();
        var values = rows.Select(row => (IReadOnlyList<string>)columns
            .Select(column => Convert.ToString(row.Cells[column.Index].Value, CultureInfo.InvariantCulture) ?? "")
            .ToList()).ToList();
        Export(path, headers, values);
    }

    public static void Export(string path, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);
        if (headers.Count == 0) throw new ArgumentException("No hay columnas para exportar.", nameof(headers));
        if (headers.Count > 16384) throw new ArgumentOutOfRangeException(nameof(headers), "Excel admite como máximo 16.384 columnas.");

        var materializedRows = rows.Select(row => row.ToArray()).ToList();
        if (materializedRows.Count > 1_048_575) throw new ArgumentOutOfRangeException(nameof(rows), "Excel admite como máximo 1.048.576 filas incluida la cabecera.");
        if (materializedRows.Any(row => row.Length != headers.Count))
            throw new ArgumentException("Todas las filas deben tener el mismo número de columnas que la cabecera.", nameof(rows));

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
            writer.WriteStartElement("Override"); writer.WriteAttributeString("PartName", "/xl/worksheets/sheet1.xml"); writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"); writer.WriteEndElement();
            writer.WriteEndElement();
        });
        WriteXml(archive, "_rels/.rels", writer =>
        {
            writer.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships");
            writer.WriteStartElement("Relationship"); writer.WriteAttributeString("Id", "rId1"); writer.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"); writer.WriteAttributeString("Target", "xl/workbook.xml"); writer.WriteEndElement();
            writer.WriteEndElement();
        });
        WriteXml(archive, "xl/workbook.xml", writer =>
        {
            writer.WriteStartElement("workbook", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
            writer.WriteAttributeString("xmlns", "r", null, "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
            writer.WriteStartElement("sheets"); writer.WriteStartElement("sheet"); writer.WriteAttributeString("name", "OTIS_Resultados"); writer.WriteAttributeString("sheetId", "1"); writer.WriteAttributeString("r", "id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships", "rId1"); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
        });
        WriteXml(archive, "xl/_rels/workbook.xml.rels", writer =>
        {
            writer.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships");
            writer.WriteStartElement("Relationship"); writer.WriteAttributeString("Id", "rId1"); writer.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"); writer.WriteAttributeString("Target", "worksheets/sheet1.xml"); writer.WriteEndElement(); writer.WriteEndElement();
        });
        WriteXml(archive, "xl/worksheets/sheet1.xml", writer =>
        {
            writer.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
            writer.WriteStartElement("sheetViews");
            writer.WriteStartElement("sheetView"); writer.WriteAttributeString("workbookViewId", "0");
            writer.WriteStartElement("pane"); writer.WriteAttributeString("ySplit", "1"); writer.WriteAttributeString("topLeftCell", "A2"); writer.WriteAttributeString("activePane", "bottomLeft"); writer.WriteAttributeString("state", "frozen"); writer.WriteEndElement();
            writer.WriteStartElement("selection"); writer.WriteAttributeString("pane", "bottomLeft"); writer.WriteAttributeString("activeCell", "A2"); writer.WriteAttributeString("sqref", "A2"); writer.WriteEndElement();
            writer.WriteEndElement(); writer.WriteEndElement();

            writer.WriteStartElement("sheetData");
            WriteRow(writer, 1, headers);
            for (var i = 0; i < materializedRows.Count; i++) WriteRow(writer, i + 2, materializedRows[i]);
            writer.WriteEndElement();

            var lastColumn = ColumnName(headers.Count);
            var lastRow = materializedRows.Count + 1;
            writer.WriteStartElement("autoFilter");
            writer.WriteAttributeString("ref", $"A1:{lastColumn}{lastRow}");
            writer.WriteEndElement();
            writer.WriteEndElement();
        });
    }

    private static void WriteRow(XmlWriter writer, int rowNumber, IEnumerable<string> values)
    {
        writer.WriteStartElement("row"); writer.WriteAttributeString("r", rowNumber.ToString(CultureInfo.InvariantCulture));
        var col = 0;
        foreach (var rawValue in values)
        {
            var value = RemoveInvalidXmlCharacters(rawValue ?? "");
            writer.WriteStartElement("c"); writer.WriteAttributeString("r", ColumnName(++col) + rowNumber.ToString(CultureInfo.InvariantCulture)); writer.WriteAttributeString("t", "inlineStr");
            writer.WriteStartElement("is"); writer.WriteStartElement("t"); writer.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve"); writer.WriteString(value); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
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

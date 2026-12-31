using System.IO.Compression;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace OTIS.Engine;

public static class FileReader
{
    private const string RowMarker = "__OTIS_SOURCE_ROW__";
    public static IReadOnlyList<SourceRecord> Read(string path, string? sheetName = null)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full)) throw new FileNotFoundException($"No existe el archivo: {full}", full);
        return Path.GetExtension(full).ToLowerInvariant() switch
        {
            ".csv" => ReadCsv(full),
            ".xlsx" or ".xlsm" => ReadXlsx(full, sheetName),
            var ext => throw new InvalidDataException($"Formato no admitido: {ext}. Use CSV, XLSX o XLSM.")
        };
    }

    private static IReadOnlyList<SourceRecord> ReadCsv(string path)
    {
        var bytes = File.ReadAllBytes(path);
        string content;
        try { content = new UTF8Encoding(false, true).GetString(bytes.AsSpan(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0)); }
        catch (DecoderFallbackException) { content = DecodeWindows1252(bytes); }
        using var sr = new StringReader(content);
        var first = sr.ReadLine() ?? "";
        var delimiter = DetectDelimiter(first);
        var rows = ParseCsv(content, delimiter);
        if (rows.Count == 0) return [];
        var headers = rows[0].Select(x => x ?? "").ToList();
        var markerIndex = headers.IndexOf(RowMarker);
        if (headers.LastIndexOf(RowMarker) != markerIndex) throw new InvalidDataException($"Más de una columna reservada {RowMarker}.");
        var dataHeaders = headers.Where((_, i) => i != markerIndex).ToList();
        var result = new List<SourceRecord>();
        for (var i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.All(string.IsNullOrWhiteSpace)) continue;
            string? marker = markerIndex >= 0 && markerIndex < row.Count ? row[markerIndex] : null;
            var cells = row.Where((_, index) => index != markerIndex).ToList();
            var values = MakeValues(dataHeaders, cells);
            var sourceRow = i + 1;
            if (!string.IsNullOrWhiteSpace(marker))
            {
                if (!int.TryParse(marker, out sourceRow) || sourceRow < 1) throw new InvalidDataException($"Número de fila Excel inválido en {RowMarker}.");
            }
            result.Add(new SourceRecord(values, path, null, sourceRow, dataHeaders, HeaderMap.Normalize(dataHeaders, values)));
        }
        return result;
    }

    private static string DecodeWindows1252(byte[] bytes)
    {
        // .NET's invariant runtime does not always include legacy code pages.
        // Map the Windows-1252 extension range explicitly and decode the rest as Latin-1.
        const string extension = "€\u0081‚ƒ„…†‡ˆ‰Š‹Œ\u008DŽ\u008F\u0090‘’“”•–—˜™š›œ\u009DžŸ";
        var chars = Encoding.Latin1.GetChars(bytes);
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] is >= '\u0080' and <= '\u009F') chars[i] = extension[chars[i] - '\u0080'];
        return new string(chars);
    }

    private static char DetectDelimiter(string header)
    {
        var candidates = new[] { ',', ';', '\t', '|' };
        return candidates.Select(c => (Delimiter: c, Count: ParseCsv(header, c).FirstOrDefault()?.Count ?? 0))
            .OrderByDescending(x => x.Count).ThenBy(x => Array.IndexOf(candidates, x.Delimiter)).First().Delimiter;
    }

    private static List<List<string>> ParseCsv(string input, char delimiter)
    {
        var rows = new List<List<string>>(); var row = new List<string>(); var cell = new StringBuilder();
        var quoted = false;
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < input.Length && input[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false; else cell.Append(c);
            }
            else if (c == '"' && cell.Length == 0) quoted = true;
            else if (c == delimiter) { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < input.Length && input[i + 1] == '\n') i++;
                row.Add(cell.ToString()); cell.Clear(); rows.Add(row); row = [];
            }
            else cell.Append(c);
        }
        if (quoted) throw new InvalidDataException("CSV inválido: comillas sin cerrar.");
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row); }
        return rows;
    }

    private static Dictionary<string, string?> MakeValues(IReadOnlyList<string> headers, IReadOnlyList<string> cells)
    {
        var result = new Dictionary<string, string?>(StringComparer.Ordinal);
        for (int i = 0; i < Math.Max(headers.Count, cells.Count); i++)
        {
            var key = i < headers.Count ? headers[i] : $"__extra_column_{i - headers.Count + 1}";
            var baseKey = key; var suffix = 2;
            while (result.ContainsKey(key)) key = $"{baseKey}#{suffix++}";
            result[key] = i < cells.Count ? cells[i] : null;
        }
        return result;
    }

    private static IReadOnlyList<SourceRecord> ReadXlsx(string path, string? requestedSheet)
    {
        using var archive = ZipFile.OpenRead(path);
        XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        XNamespace pkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";
        var workbook = LoadXml(archive, "xl/workbook.xml");
        var relationships = LoadXml(archive, "xl/_rels/workbook.xml.rels");
        var targets = relationships.Root!.Elements(pkgRel + "Relationship").ToDictionary(x => (string)x.Attribute("Id")!, x => (string)x.Attribute("Target")!);
        var shared = archive.GetEntry("xl/sharedStrings.xml") is null ? new List<string>() : LoadXml(archive, "xl/sharedStrings.xml").Root!.Elements(main + "si").Select(si => string.Concat(si.Descendants(main + "t").Select(t => (string?)t ?? ""))).ToList();
        var dateStyleIndices = ReadDateStyleIndices(archive, main);
        var date1904 = (string?)workbook.Root!.Element(main + "workbookPr")?.Attribute("date1904") is "1" or "true";
        var result = new List<SourceRecord>();
        foreach (var sheet in workbook.Root!.Element(main + "sheets")!.Elements(main + "sheet"))
        {
            var name = (string)sheet.Attribute("name")!;
            if (requestedSheet is not null && !string.Equals(name, requestedSheet, StringComparison.Ordinal)) continue;
            var state = (string?)sheet.Attribute("state"); if (state is not null && state != "visible") continue;
            var rid = (string)sheet.Attribute(rel + "id")!;
            var target = targets[rid].Replace('\\', '/');
            var entryPath = target.StartsWith('/') ? target.TrimStart('/') : "xl/" + target;
            var sheetXml = LoadXml(archive, entryPath);
            var rows = sheetXml.Root!.Element(main + "sheetData")?.Elements(main + "row").ToList() ?? [];
            if (rows.Count == 0) continue;
            var headerCells = ReadCells(rows[0], main, shared, dateStyleIndices, date1904);
            var maxColumn = headerCells.Keys.Concat(rows.Skip(1).SelectMany(r => ReadCells(r, main, shared, dateStyleIndices, date1904).Keys)).Select(ColumnIndex).DefaultIfEmpty(0).Max();
            var headers = Enumerable.Range(1, maxColumn).Select(i => headerCells.GetValueOrDefault(ColumnName(i)) ?? "").ToList();
            for (int r = 1; r < rows.Count; r++)
            {
                var cells = ReadCells(rows[r], main, shared, dateStyleIndices, date1904);
                if (cells.Values.All(string.IsNullOrWhiteSpace)) continue;
                var values = new Dictionary<string, string?>(StringComparer.Ordinal);
                for (int c = 0; c < headers.Count; c++)
                {
                    var key = headers[c]; var baseKey = key; var suffix = 2;
                    while (values.ContainsKey(key)) key = $"{baseKey}#{suffix++}";
                    values[key] = cells.GetValueOrDefault(ColumnName(c + 1));
                }
                result.Add(new SourceRecord(values, Path.GetFullPath(path), name, (int?)rows[r].Attribute("r") ?? r + 1, headers, HeaderMap.Normalize(headers, values)));
            }
        }
        if (requestedSheet is not null && result.Count == 0 && !workbook.Root.Element(main + "sheets")!.Elements(main + "sheet").Any(s => (string?)s.Attribute("name") == requestedSheet))
            throw new InvalidDataException($"No existe la hoja solicitada: {requestedSheet}");
        return result;
    }

    private static Dictionary<string, string?> ReadCells(XElement row, XNamespace ns, IReadOnlyList<string> shared, IReadOnlySet<int> dateStyleIndices, bool date1904)
    {
        var result = new Dictionary<string, string?>();
        foreach (var cell in row.Elements(ns + "c"))
        {
            var reference = (string?)cell.Attribute("r"); if (reference is null) continue;
            var type = (string?)cell.Attribute("t");
            string? value = type == "inlineStr" ? string.Concat(cell.Descendants(ns + "t").Select(t => (string?)t ?? "")) : (string?)cell.Element(ns + "v");
            if (type == "s" && int.TryParse(value, out var index) && index >= 0 && index < shared.Count) value = shared[index];
            else if (type == "b") value = value switch { "1" => "TRUE", "0" => "FALSE", _ => value };
            else if (type is null && int.TryParse((string?)cell.Attribute("s"), out var styleIndex) && dateStyleIndices.Contains(styleIndex) && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial))
                value = FormatExcelDate(serial, date1904);
            result[RegexNonLetters().Replace(reference, "")] = value;
        }
        return result;
    }
    private static HashSet<int> ReadDateStyleIndices(ZipArchive archive, XNamespace ns)
    {
        var entry = archive.GetEntry("xl/styles.xml");
        if (entry is null) return [];
        var styles = LoadXml(archive, "xl/styles.xml").Root!;
        var customFormats = styles.Element(ns + "numFmts")?.Elements(ns + "numFmt")
            .Where(x => int.TryParse((string?)x.Attribute("numFmtId"), out _))
            .ToDictionary(x => (int)x.Attribute("numFmtId")!, x => (string?)x.Attribute("formatCode") ?? "")
            ?? new Dictionary<int, string>();
        var builtInDateFormats = Enumerable.Range(14, 9).Concat(Enumerable.Range(27, 10))
            .Concat(Enumerable.Range(45, 3)).Concat(Enumerable.Range(50, 9)).ToHashSet();
        var result = new HashSet<int>();
        var formats = styles.Element(ns + "cellXfs")?.Elements(ns + "xf").ToList() ?? [];
        for (var i = 0; i < formats.Count; i++)
        {
            if (!int.TryParse((string?)formats[i].Attribute("numFmtId"), out var id)) continue;
            if (builtInDateFormats.Contains(id) ||
                (customFormats.TryGetValue(id, out var code) && IsDateFormat(code)))
                result.Add(i);
        }
        return result;
    }

    private static bool IsDateFormat(string formatCode)
    {
        var cleaned = Regex.Replace(formatCode, @"""[^""]*""|\\\\.|\\[[^\\]]*\\]|_.|\\*.", "");
        return Regex.IsMatch(cleaned, "[ymdhs]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string FormatExcelDate(double serial, bool date1904)
    {
        if (!double.IsFinite(serial) || serial < 0 || serial > 2958465)
            return serial.ToString(CultureInfo.InvariantCulture);
        try
        {
            // Excel's 1900 date system contains the fictitious 29-Feb-1900.
            var adjusted = date1904 ? serial + 1462 : serial < 60 ? serial + 1 : serial;
            var date = DateTime.FromOADate(adjusted);
            return date.TimeOfDay == TimeSpan.Zero
                ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }
        catch (ArgumentException)
        {
            return serial.ToString(CultureInfo.InvariantCulture);
        }
    }

    private static System.Text.RegularExpressions.Regex RegexNonLetters() => ColumnRegex.Value;
    private static readonly Lazy<System.Text.RegularExpressions.Regex> ColumnRegex = new(() => new System.Text.RegularExpressions.Regex("[0-9]", System.Text.RegularExpressions.RegexOptions.Compiled));
    private static int ColumnIndex(string name) { int n = 0; foreach (var c in name) n = n * 26 + c - 'A' + 1; return n; }
    private static string ColumnName(int index) { var s = ""; while (index > 0) { index--; s = (char)('A' + index % 26) + s; index /= 26; } return s; }
    private static XDocument LoadXml(ZipArchive archive, string path)
    {
        var entry = archive.GetEntry(path) ?? throw new InvalidDataException($"Libro Excel inválido: falta {path}.");
        using var stream = entry.Open(); return XDocument.Load(stream);
    }
}

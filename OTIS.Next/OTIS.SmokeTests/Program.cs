using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using OTIS.Engine;
using OTIS.ExcelAddIn;
using OTIS.Desktop;

var root = Path.Combine(Path.GetTempPath(), "otis-smoke-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var parsedPaths = MultiValueInput.Parse(string.Join(Environment.NewLine, new[]
    {
        @"C:\datos\CDR, diciembre.csv",
        @"C:\datos\CDR; enero.csv",
        @"C:\datos\normal.csv"
    }), paths: true);
    Check(parsedPaths.Length == 3 &&
          parsedPaths[0] == "C:\\datos\\CDR, diciembre.csv" &&
          parsedPaths[1] == "C:\\datos\\CDR; enero.csv",
          "Interfaz: preservar comas y punto y coma dentro de rutas de Windows");
    var parsedNumbers = MultiValueInput.Parse(string.Join(Environment.NewLine, new[] { "A, B; C", "D" }));
    Check(parsedNumbers.SequenceEqual(new[] { "A", "B", "C", "D" }),
          "Interfaz: conservar separadores para listas de números y campos");

    // Validación de opciones: impedir parámetros incompletos o fuera de límites antes de leer archivos.
    OperationOptionsValidator.Validate("global_search", Options("""{"query":"555","limit":10000}"""));
    Check(true, "Opciones: búsqueda con límite máximo válido");
    CheckThrows<ArgumentException>(() => OperationOptionsValidator.Validate("global_search", Options("""{"limit":10}""")),
        "Opciones: búsqueda exige texto");
    OperationOptionsValidator.Validate("compare_locations", Options("""{"number_a":"A","number_b":"B","window_minutes":0}"""));
    CheckThrows<ArgumentOutOfRangeException>(() => OperationOptionsValidator.Validate("compare_locations", Options("""{"number_a":"A","number_b":"B","window_minutes":1441}""")),
        "Opciones: rechazar ventana temporal superior a 1440");
    CheckThrows<ArgumentException>(() => OperationOptionsValidator.Validate("separate_communications", Options("""{"selected_numbers":["A"]}""")),
        "Opciones: separar comunicaciones exige al menos dos números");
    CheckThrows<ArgumentException>(() => OperationOptionsValidator.Validate("common_contacts", Options("""{"subject_numbers":["A","B","C","D","E","F","G","H","I","J","K","L","M","N","O","P","Q","R","S","T","U"]}""")),
        "Opciones: contactos comunes limita a 20 números");
    CheckThrows<ArgumentException>(() => OperationOptionsValidator.Validate("merge_files", Options("""{"paths":["file0.csv","file1.csv","file2.csv","file3.csv","file4.csv","file5.csv","file6.csv","file7.csv","file8.csv","file9.csv","file10.csv","file11.csv","file12.csv","file13.csv","file14.csv","file15.csv","file16.csv","file17.csv","file18.csv","file19.csv","file20.csv","file21.csv","file22.csv","file23.csv","file24.csv","file25.csv","file26.csv","file27.csv","file28.csv","file29.csv","file30.csv","file31.csv","file32.csv","file33.csv","file34.csv","file35.csv","file36.csv","file37.csv","file38.csv","file39.csv","file40.csv","file41.csv","file42.csv","file43.csv","file44.csv","file45.csv","file46.csv","file47.csv","file48.csv","file49.csv","file50.csv","file51.csv","file52.csv","file53.csv","file54.csv","file55.csv","file56.csv","file57.csv","file58.csv","file59.csv","file60.csv","file61.csv","file62.csv","file63.csv","file64.csv","file65.csv","file66.csv","file67.csv","file68.csv","file69.csv","file70.csv","file71.csv","file72.csv","file73.csv","file74.csv","file75.csv","file76.csv","file77.csv","file78.csv","file79.csv","file80.csv","file81.csv","file82.csv","file83.csv","file84.csv","file85.csv","file86.csv","file87.csv","file88.csv","file89.csv","file90.csv","file91.csv","file92.csv","file93.csv","file94.csv","file95.csv","file96.csv","file97.csv","file98.csv","file99.csv"]}""")),
        "Opciones: unión limita a 99 archivos adicionales");
    CheckThrows<ArgumentException>(() => OperationOptionsValidator.Validate("relationship_graph", Options("""{"subject_numbers":["A","B"],"max_levels":4}""")),
        "Opciones: grafo limita los niveles a tres");

    OperationOptionsValidator.Validate("normalize_phones", Options("""{"national_country":"CU","assume_national":true,"fields":["origin","phone_extra"]}"""));
    Check(true, "Opciones: normalización acepta país ISO y campos personalizados");
    CheckThrows<ArgumentException>(() => OperationOptionsValidator.Validate("normalize_phones", Options("""{"assume_national":true}""")),
        "Opciones: exigir país al asumir formato nacional");
    CheckThrows<ArgumentException>(() => OperationOptionsValidator.Validate("normalize_phones", Options("""{"national_country":"US/CA"}""")),
        "Opciones: rechazar códigos nacionales ambiguos");
    CheckThrows<ArgumentException>(() => OperationOptionsValidator.Validate("normalize_phones", Options("""{"assume_national":"yes"}""")),
        "Opciones: asumir formato nacional requiere booleano");

    var csv = Path.Combine(root, "sample.csv");
    File.WriteAllText(csv,
        "Origen;Destino;Fecha;Duración\n" +
        "+12025550100;+12025550199;2026-12-30 10:30:00;65\n" +
        "+12025550100;+12025550199;2026-12-30 10:30:00;65\n");

    var records = FileReader.Read(csv);
    Check(records.Count == 2, "CSV: lectura de dos registros");
    Check(records[0].SourceRow == 2 && records[1].SourceRow == 3, "CSV: filas originales");
    Check(Path.GetFullPath(csv) == records[0].SourceFile, "CSV: ruta absoluta de procedencia");
    Check(records[0].Normalized.GetValueOrDefault("origin") == "+12025550100", "CSV: normalización de encabezados");

    // Encabezados CDR de operadores: alias inglés/español y campos geográficos no ambiguos.
    var operatorCsv = Path.Combine(root, "operator-cdr.csv");
    File.WriteAllText(operatorCsv,
        "Calling Party;Called Party;Start Date;Start Time;Duration;Cell Site;Localidad;Location;Province;Latitude;Longitude\n" +
        "+12025550100;+12025550199;2026-12-30;10:30:00;65;CELL-9;Centro;Zona Norte;Pinar;22.4;-83.7\n");
    var operatorRecords = FileReader.Read(operatorCsv);
    var operatorRecord = operatorRecords.Single();
    Check(operatorRecord.Normalized.GetValueOrDefault("origin") == "+12025550100" &&
          operatorRecord.Normalized.GetValueOrDefault("destination") == "+12025550199",
          "CSV CDR operador: reconocer Calling Party y Called Party");
    Check(operatorRecord.Normalized.GetValueOrDefault("antenna") == "CELL-9",
          "CSV CDR operador: reconocer Cell Site como antena");
    Check(operatorRecord.Normalized.GetValueOrDefault("municipality") == "Centro" &&
          operatorRecord.Normalized.GetValueOrDefault("location") == "Zona Norte",
          "CSV CDR operador: distinguir Localidad de Location");
    Check(operatorRecord.Normalized.GetValueOrDefault("province") == "Pinar" &&
          operatorRecord.Normalized.GetValueOrDefault("latitude") == "22.4" &&
          operatorRecord.Normalized.GetValueOrDefault("longitude") == "-83.7",
          "CSV CDR operador: normalizar provincia y coordenadas");
    var operatorSummary = JsonSerializer.SerializeToElement(Operations.Execute("summary_cdr", operatorCsv, null, null));
    Check(operatorSummary.GetProperty("valid_communications").GetInt32() == 1 &&
          operatorSummary.GetProperty("first_date").GetString() == "2026-12-30 10:30:00",
          "CSV CDR operador: combinar fecha/hora y producir estadística válida");

    var multiline = Path.Combine(root, "multiline.csv");
    File.WriteAllText(multiline, "id;nota\n1;\"primera línea\nsegunda línea\"\n2;normal\n", new UTF8Encoding(false));
    var multilineRecords = FileReader.Read(multiline);
    Check(multilineRecords.Count == 2, "CSV: campos entrecomillados multilínea");
    Check(multilineRecords[0].Values["nota"] == "primera línea\nsegunda línea", "CSV: conservar salto de línea dentro de campo");

    var phone = PhoneNormalization.Normalize("+1 202-555-0100");
    Check(phone.Normalized == "+12025550100", "Teléfonos: normalización internacional");
    Check(phone.ValidationStatus == "syntax_only", "Teléfonos: estado de validación");
    var usNational = PhoneNormalization.Normalize("202-555-0100", "US", true);
    Check(usNational.Normalized == "+12025550100" && usNational.Country == "US" && usNational.CountryCode == "1",
        "Teléfonos: resolver país nacional US con prefijo compartido +1");
    var caNational = PhoneNormalization.Normalize("416-555-0100", "CA", true);
    Check(caNational.Normalized == "+14165550100" && caNational.Country == "CA" && caNational.CountryCode == "1",
        "Teléfonos: resolver país nacional CA con prefijo compartido +1");
    var ruNational = PhoneNormalization.Normalize("4951234567", "RU", true);
    Check(ruNational.Normalized == "+74951234567" && ruNational.Country == "RU" && ruNational.CountryCode == "7",
        "Teléfonos: resolver país nacional RU con prefijo compartido +7");
    var kzNational = PhoneNormalization.Normalize("7172123456", "KZ", true);
    Check(kzNational.Normalized == "+77172123456" && kzNational.Country == "KZ" && kzNational.CountryCode == "7",
        "Teléfonos: resolver país nacional KZ con prefijo compartido +7");
    Check(PhoneNormalization.Normalize("12345", "ZZ", true).ValidationStatus == "review",
        "Teléfonos: marcar país ISO no incluido para revisión");
    Check(PhoneNormalization.Normalize("12A45").ValidationStatus == "ambiguous", "Teléfonos: rechazar letras y extensiones ambiguas");
    Check(OtisFunctions.NormalizePhone("+1 202-555-0100") == "+12025550100", "Excel-DNA: función OTIS.NORMALIZARTELEFONO");
    Check(OtisFunctions.PhoneStatus("+1 202-555-0100") == "syntax_only", "Excel-DNA: función OTIS.ESTADOTELEFONO");
    Check(OtisFunctions.PhoneCountry("+1 202-555-0100") == "US/CA", "Excel-DNA: función OTIS.PAISDETELEFONO");
    Check(OtisFunctions.PhoneComparisonKey("+1 202-555-0100") == "12025550100", "Excel-DNA: función OTIS.CLAVEDECOMPARACION");
    Check(OtisFunctions.Version() == "OTIS Excel Add-in 1.0.0", "Excel-DNA: función OTIS.VERSION");
    Check(OtisFunctions.NormalizePhone("202-555-0100") == "2025550100", "Excel-DNA: conservar número nacional sin asignar país");
    Check(OtisFunctions.PhoneStatus("202-555-0100") == "unassigned_national", "Excel-DNA: marcar número nacional sin contexto");
    Check(OtisFunctions.PhoneCountry("202-555-0100") == string.Empty, "Excel-DNA: no inventar país para número nacional");
    Check(OtisFunctions.NormalizePhone("") == string.Empty && OtisFunctions.PhoneStatus("") == "empty", "Excel-DNA: tratar teléfono vacío");
    Check(OtisFunctions.PhoneStatus("+999123456") == "unknown_country_code", "Excel-DNA: identificar código internacional desconocido");
    Check(OtisFunctions.PhoneCountry("+999123456") == string.Empty, "Excel-DNA: país vacío para código desconocido");
    Check(OtisFunctions.PhoneStatus("+53 1234567") == "review", "Excel-DNA: marcar longitud cubana que requiere revisión");
    Check(OtisFunctions.NormalizePhone("12A45") == string.Empty && OtisFunctions.PhoneStatus("12A45") == "ambiguous", "Excel-DNA: rechazar letras y extensiones ambiguas en funciones de hoja");

    var ribbonXml = new OtisRibbon().GetCustomUI("Microsoft.Excel.Workbook");
    var ribbonDocument = XDocument.Parse(ribbonXml);
    XNamespace ribbonNs = "http://schemas.microsoft.com/office/2009/07/customui";
    Check(ribbonDocument.Descendants(ribbonNs + "tab").Any(x => (string?)x.Attribute("label") == "OTIS"), "Excel-DNA: pestaña Ribbon OTIS");
    Check(ribbonDocument.Descendants(ribbonNs + "button").Count() == 17, "Excel-DNA: botones de inicio, ayuda y los 14 módulos");
    Check(ribbonDocument.Descendants(ribbonNs + "menu").Any(x => (string?)x.Attribute("id") == "menuOtisModules"), "Excel-DNA: menú de módulos en la cinta");
    Check(ribbonDocument.Descendants(ribbonNs + "button").Count(x => (string?)x.Attribute("onAction") == "OnLaunchModule") == 14, "Excel-DNA: callback para los 14 módulos");
    Check(ribbonDocument.Descendants(ribbonNs + "button").Any(x => (string?)x.Attribute("onAction") == "OnAnalyzeActiveWorkbook"), "Excel-DNA: acción para analizar el libro activo");
    Check(OtisRibbon.IsSupportedWorkbookPath(@"C:\datos\libro.xlsx"), "Excel-DNA: admitir libros XLSX");
    Check(OtisRibbon.IsSupportedWorkbookPath(@"C:\datos\libro.xlsm"), "Excel-DNA: admitir libros XLSM");
    Check(OtisRibbon.IsSupportedWorkbookPath(@"C:\datos\datos.csv"), "Excel-DNA: admitir archivos CSV desde Excel");
    Check(OtisRibbon.IsSupportedWorkbookPath(@"C:\datos\DATOS.CSV"), "Excel-DNA: admitir extensión CSV sin distinguir mayúsculas");
    Check(!OtisRibbon.IsSupportedWorkbookPath(@"C:\datos\libro.xls") &&
          !OtisRibbon.IsSupportedWorkbookPath(@"C:\datos\libro.xlsb") &&
          !OtisRibbon.IsSupportedWorkbookPath(@"C:\datos\libro.txt"),
          "Excel-DNA: rechazar formatos no admitidos");
    Check(!OtisRibbon.IsSupportedWorkbookPath(null) &&
          !OtisRibbon.IsSupportedWorkbookPath(string.Empty),
          "Excel-DNA: rechazar rutas vacías o nulas");

    var summary = JsonSerializer.SerializeToElement(Operations.Execute("summary_cdr", csv, null, null));
    Check(summary.GetProperty("valid_communications").GetInt32() == 2, "CDR: comunicaciones válidas");
    Check(summary.GetProperty("total_duration_seconds").GetInt64() == 130, "CDR: duración total");

    var ambiguousDatesCsv = Path.Combine(root, "ambiguous-dates.csv");
    File.WriteAllText(ambiguousDatesCsv,
        "Origen;Destino;Fecha;Duración\n" +
        "+12025550100;+12025550199;07/01/22;30\n" +
        "+12025550100;+12025550199;17/07/22;30\n");
    var ambiguousDateSummary = JsonSerializer.SerializeToElement(Operations.Execute("summary_cdr", ambiguousDatesCsv, null, null));
    Check(ambiguousDateSummary.GetProperty("invalid_or_unparseable_dates").GetInt32() == 1,
        "Fechas: rechazar fecha CSV ambigua con año de dos cifras");
    Check(ambiguousDateSummary.GetProperty("first_date").GetString() == "2022-07-17 00:00:00",
        "Fechas: conservar fecha de dos cifras no ambigua cuando el día supera 12");

    var validation = JsonSerializer.SerializeToElement(Operations.Execute("validate_records", csv, null, null));
    Check(validation.GetProperty("invalid_records").GetInt32() == 0, "Validación: registros correctos");

    var dedup = JsonSerializer.SerializeToElement(Operations.Execute("deduplicate_exact", csv, null, null));
    Check(dedup.GetProperty("kept_count").GetInt32() == 1, "Deduplicación: conservar un registro");
    Check(dedup.GetProperty("exact_duplicates_count").GetInt32() == 1, "Deduplicación: detectar duplicado exacto");


    // Cobertura sintética del contrato público de las 14 operaciones del motor.
    var operationsCsv = Path.Combine(root, "operations.csv");
    File.WriteAllText(operationsCsv,
        "Origen;Destino;Fecha;Duración;Tipo;Mensaje;Dirección;Número;Antena;Provincia;Municipio\n" +
        "+12025550100;+12025550199;2026-12-30 10:30:00;30;SMS;hola;outgoing;+12025550100;CELL-1;Pinar;Centro\n" +
        "+12025550101;+12025550199;2026-12-30 10:30:00;20;SMS;hola dos;incoming;+12025550101;CELL-1;Pinar;Centro\n" +
        "+12025550199;+12025550101;2026-12-30 10:30:00;10;CDR;;outgoing;+12025550199;CELL-2;Pinar;Centro\n");

    var compareLocationsCsv = Path.Combine(root, "compare_locations.csv");
    File.WriteAllText(compareLocationsCsv,
        "Origen;Destino;Fecha;Tipo;Antena\n" +
        "+12025550100;+12025550199;2026-12-30 10:00:00;CDR;CELL-A\n" +
        "+12025550100;+12025550199;2026-12-30 11:00:00;CDR;CELL-A\n" +
        "+12025550199;+12025550100;2026-12-30 10:30:00;CDR;CELL-A\n" +
        "+12025550199;+12025550100;2026-12-30 11:31:00;CDR;CELL-A\n" +
        "+12025550199;+12025550100;2026-12-30 10:00:00;CDR;CELL-B\n" +
        "+12025550199;+12025550100;2026-12-30T10:00:00Z;CDR;CELL-A\n");

    var locationMatches = JsonSerializer.SerializeToElement(LocationStatistics.Compare(
        FileReader.Read(compareLocationsCsv), "+12025550100", "+12025550199", 30));
    Check(locationMatches.GetProperty("coincidence_count").GetInt32() == 2,
        "Comparación de antenas: índice temporal, antena, ventana inclusiva y DateTimeKind");
    var matchRows = locationMatches.GetProperty("matches");
    Check(matchRows[0].GetProperty("number_a").GetProperty("source_row").GetInt32() == 2 &&
          matchRows[0].GetProperty("number_b").GetProperty("source_row").GetInt32() == 4 &&
          matchRows[1].GetProperty("number_a").GetProperty("source_row").GetInt32() == 3 &&
          matchRows[1].GetProperty("number_b").GetProperty("source_row").GetInt32() == 4,
        "Comparación de antenas: preservar orden y procedencia de cada par coincidente");


    var batchRead = JsonSerializer.SerializeToElement(Operations.ExecuteMany("read_records", new[] { csv, operationsCsv }, null, Options("{}")));
    Check(batchRead.GetProperty("input_file_count").GetInt32() == 2, "Lotes: registrar dos archivos de entrada");
    Check(batchRead.GetProperty("input_record_count").GetInt32() == 5 &&
          batchRead.GetProperty("row_count").GetInt32() == 5,
          "Lotes: leer y combinar registros de varios archivos sin perder filas");
    var importDiagnostics = batchRead.GetProperty("import_diagnostics");
    Check(importDiagnostics.GetArrayLength() == 2 &&
          importDiagnostics[0].GetProperty("record_count").GetInt32() == 2,
          "Diagnóstico de importación: informar conteo individual por archivo");
    Check(importDiagnostics[0].GetProperty("original_headers").GetArrayLength() == 4 &&
          importDiagnostics[0].GetProperty("recognized_fields").EnumerateArray().Any(x => x.GetString() == "origin") &&
          importDiagnostics[0].GetProperty("recognized_fields").EnumerateArray().Any(x => x.GetString() == "destination"),
          "Diagnóstico de importación: mostrar encabezados originales y campos reconocidos");
    var batchCompare = JsonSerializer.SerializeToElement(Operations.ExecuteMany("compare_files", new[] { csv, operationsCsv }, null, Options("{}")));
    Check(batchCompare.GetProperty("input_file_count").GetInt32() == 2,
        "Lotes: comparación de archivos toma ambos archivos de la cola sin parámetro adicional");
    var batchSummary = JsonSerializer.SerializeToElement(Operations.ExecuteMany("summary_cdr", new[] { csv, operationsCsv }, null, Options("{}")));
    Check(batchSummary.GetProperty("valid_communications").GetInt32() == 5,
          "Lotes: ejecutar estadísticas CDR sobre todos los archivos seleccionados");

    JsonElement Op(string name, string optionsJson = "{}") =>
        JsonSerializer.SerializeToElement(Operations.Execute(name, operationsCsv, null, Options(optionsJson)));

    var readOp = Op("read_records");
    Check(readOp.GetProperty("row_count").GetInt32() == 3, "Operaciones: read_records");
    var searchOp = Op("global_search", """{"query":"hola"}""");
    Check(searchOp.GetProperty("total_match_count").GetInt32() == 2, "Operaciones: global_search");
    var dedupOp = Op("deduplicate_exact");
    Check(dedupOp.GetProperty("kept_count").GetInt32() == 3, "Operaciones: deduplicate_exact conserva filas distintas");
    var cdrOp = Op("summary_cdr");
    Check(cdrOp.GetProperty("valid_communications").GetInt32() == 3, "Operaciones: summary_cdr");
    var smsOp = Op("summary_sms");
    Check(smsOp.GetProperty("total_sms").GetInt32() == 2, "Operaciones: summary_sms");
    var locationsOp = Op("summary_locations");
    Check(locationsOp.GetProperty("location_records").GetInt32() == 3, "Operaciones: summary_locations");
    var compareLocationsOp = Op("compare_locations", """{"number_a":"+12025550100","number_b":"+12025550101","window_minutes":0}""");
    Check(compareLocationsOp.GetProperty("coincidence_count").GetInt32() == 1, "Operaciones: compare_locations");
    var separateOp = Op("separate_communications", """{"selected_numbers":["+12025550100","+12025550199","+12025550101"]}""");
    Check(separateOp.GetProperty("record_count").GetInt32() == 3, "Operaciones: separate_communications");
    var validationOp = Op("validate_records");
    Check(validationOp.GetProperty("invalid_records").GetInt32() == 0, "Operaciones: validate_records");
    var normalizeOp = Op("normalize_phones", """{"fields":["origin"],"assume_national":false}""");
    Check(normalizeOp.GetProperty("phone_values_processed").GetInt32() == 3, "Operaciones: normalize_phones");
    var contactsOp = Op("common_contacts", """{"subject_numbers":["+12025550100","+12025550101"]}""");
    Check(contactsOp.GetProperty("counts").GetProperty("shared_contacts").GetInt32() == 1, "Operaciones: common_contacts");
    var graphOp = Op("relationship_graph", """{"subject_numbers":["+12025550100","+12025550101"],"max_levels":3}""");
    Check(graphOp.GetProperty("directed_edges").GetArrayLength() >= 2, "Operaciones: relationship_graph");

    var graphDatesCsv = Path.Combine(root, "graph_dates.csv");
    File.WriteAllText(graphDatesCsv,
        "Origen;Destino;Fecha\n" +
        "A;C;2026-12-30 10:00:00\n" +
        "A;C;2026-12-30 11:00:00\n" +
        "A;C;04/05/2026\n");
    var graphDates = JsonSerializer.SerializeToElement(RelationshipGraph.Analyze(
        FileReader.Read(graphDatesCsv), new[] { "A", "B" }));
    var graphDateEdge = graphDates.GetProperty("directed_edges").EnumerateArray()
        .Single(x => x.GetProperty("origin").GetString() == "A" && x.GetProperty("destination").GetString() == "C");
    Check(graphDateEdge.GetProperty("record_count").GetInt32() == 3 &&
          graphDateEdge.GetProperty("sources").GetArrayLength() == 3,
        "Grafo: conservar recuento y procedencia al calcular fechas incrementalmente");
    Check(graphDateEdge.GetProperty("first_seen").GetString() == "2026-12-30T10:00:00.0000000" &&
          graphDateEdge.GetProperty("last_seen").GetString() == "2026-12-30T11:00:00.0000000",
        "Grafo: calcular primera y última observación sin almacenar todos los eventos");

    var compareFilesOp = JsonSerializer.SerializeToElement(Operations.Execute("compare_files", operationsCsv, null,
        Options(JsonSerializer.Serialize(new Dictionary<string, string> { ["second_path"] = csv }))));
    Check(compareFilesOp.GetProperty("count_a").GetInt32() == 3, "Operaciones: compare_files");
    var mergeOp = JsonSerializer.SerializeToElement(Operations.Execute("merge_files", operationsCsv, null,
        Options(JsonSerializer.Serialize(new Dictionary<string, string[]> { ["paths"] = new[] { csv } }))));
    Check(mergeOp.GetProperty("record_count").GetInt32() == 5, "Operaciones: merge_files");

    var exportPath = Path.Combine(root, "OTIS_resultados.xlsx");
    XlsxExporter.Export(exportPath,
        new[] { "Teléfono", "Observación" },
        new IReadOnlyList<string>[] { new[] { "+12025550100", "texto\u0001 con & y β" } });
    using (var exportedArchive = ZipFile.OpenRead(exportPath))
    {
        var sheetEntry = exportedArchive.GetEntry("xl/worksheets/sheet1.xml")
            ?? throw new InvalidDataException("No se encontró la hoja exportada.");
        using var sheetStream = sheetEntry.Open();
        var exportedSheet = XDocument.Load(sheetStream);
        XNamespace sheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var pane = exportedSheet.Descendants(sheetNs + "pane").Single();
        Check((string?)pane.Attribute("ySplit") == "1" &&
              (string?)pane.Attribute("topLeftCell") == "A2" &&
              (string?)pane.Attribute("state") == "frozen",
              "XLSX exportado: congelar la primera fila");
        Check((string?)exportedSheet.Root?.Element(sheetNs + "autoFilter")?.Attribute("ref") == "A1:B2",
              "XLSX exportado: autofiltro sobre toda la tabla");
        var exportedColumns = exportedSheet.Root?.Element(sheetNs + "cols")?.Elements(sheetNs + "col").ToArray()
            ?? throw new InvalidDataException("No se encontraron anchos de columnas.");
        Check(exportedColumns.Length == 2 &&
              exportedColumns.All(x => (string?)x.Attribute("customWidth") == "1") &&
              double.Parse((string)exportedColumns[0].Attribute("width")!, CultureInfo.InvariantCulture) >= 10,
              "XLSX exportado: anchos de columna calculados automáticamente");
        var exportedText = string.Concat(exportedSheet.Descendants(sheetNs + "t").Select(x => x.Value));
        Check(exportedText.Contains("texto con & y β", StringComparison.Ordinal),
              "XLSX exportado: sanear caracteres XML sin perder texto Unicode");
    }

    var invalidRowsRejected = false;
    try
    {
        XlsxExporter.Export(Path.Combine(root, "invalid.xlsx"), new[] { "A", "B" },
            new IReadOnlyList<string>[] { new[] { "solo una columna" } });
    }
    catch (ArgumentException) { invalidRowsRejected = true; }
    Check(invalidRowsRejected, "XLSX exportado: rechazar filas con columnas inconsistentes");

    var multiSheetPath = Path.Combine(root, "OTIS_libro_completo.xlsx");
    XlsxExporter.ExportWorkbook(multiSheetPath,
    [
        new XlsxExporter.WorksheetData("Resumen", new[] { "Campo", "Valor" },
            new IReadOnlyList<string>[] { new[] { "Operación", "summary_cdr" } }),
        new XlsxExporter.WorksheetData("Resultados", new[] { "source_file", "source_sheet", "source_row" },
            new IReadOnlyList<string>[] { new[] { csv, "", "2" } }),
        new XlsxExporter.WorksheetData("Procedencia", new[] { "Archivo", "Hoja", "Fila" },
            new IReadOnlyList<string>[] { new[] { csv, "", "2" } })
    ]);
    using (var multiArchive = ZipFile.OpenRead(multiSheetPath))
    {
        var workbookEntry = multiArchive.GetEntry("xl/workbook.xml")
            ?? throw new InvalidDataException("No se encontró el manifiesto del libro.");
        using var workbookStream = workbookEntry.Open();
        var workbookXml = XDocument.Load(workbookStream);
        XNamespace workbookNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var sheetNames = workbookXml.Descendants(workbookNs + "sheet").Select(x => (string?)x.Attribute("name")).ToArray();
        Check(sheetNames.SequenceEqual(new[] { "Resumen", "Resultados", "Procedencia" }),
            "XLSX exportado: tres hojas ordenadas de resumen, resultados y procedencia");
        for (var index = 1; index <= 3; index++)
        {
            var entry = multiArchive.GetEntry($"xl/worksheets/sheet{index}.xml")
                ?? throw new InvalidDataException($"No se encontró la hoja {index}.");
            using var stream = entry.Open();
            var xml = XDocument.Load(stream);
            var pane = xml.Descendants(workbookNs + "pane").Single();
            Check((string?)pane.Attribute("state") == "frozen", $"XLSX exportado: encabezado congelado en hoja {index}");
            Check(xml.Root?.Element(workbookNs + "autoFilter") is not null, $"XLSX exportado: filtro disponible en hoja {index}");
        }
    }

    var roundTripSummary = FileReader.Read(multiSheetPath, "Resumen");
    Check(roundTripSummary.Count == 1, "XLSX multihoja: releer registro del resumen");
    Check(roundTripSummary[0].SourceSheet == "Resumen", "XLSX multihoja: conservar hoja Resumen");
    Check(roundTripSummary[0].Values.GetValueOrDefault("Valor") == "summary_cdr", "XLSX multihoja: conservar valor del resumen");

    var selectedSheetMerge = JsonSerializer.SerializeToElement(Operations.Execute("merge_files", multiSheetPath, "Resultados",
        Options(JsonSerializer.Serialize(new Dictionary<string, string[]> { ["paths"] = new[] { csv } }))));
    Check(selectedSheetMerge.GetProperty("record_count").GetInt32() == 3,
        "Operaciones: merge_files respeta la hoja seleccionada del archivo principal");
    var selectedSheetRows = selectedSheetMerge.GetProperty("records");
    Check(selectedSheetRows[0].GetProperty("source_sheet").GetString() == "Resultados",
        "Operaciones: merge_files conserva procedencia de la hoja seleccionada");

    var roundTripResults = FileReader.Read(multiSheetPath, "Resultados");
    Check(roundTripResults.Count == 1, "XLSX multihoja: releer resultados");
    Check(roundTripResults[0].Values.GetValueOrDefault("source_file") == Path.GetFullPath(csv), "XLSX multihoja: conservar ruta de origen");
    Check(roundTripResults[0].Values.GetValueOrDefault("source_row") == "2", "XLSX multihoja: conservar fila de origen");
    Check(roundTripResults[0].SourceSheet == "Resultados", "XLSX multihoja: conservar hoja de resultados");

    var roundTripProvenance = FileReader.Read(multiSheetPath, "Procedencia");
    Check(roundTripProvenance.Count == 1, "XLSX multihoja: releer procedencia");
    Check(roundTripProvenance[0].Values.GetValueOrDefault("Archivo") == Path.GetFullPath(csv), "XLSX multihoja: conservar archivo en procedencia");
    Check(roundTripProvenance[0].Values.GetValueOrDefault("Fila") == "2", "XLSX multihoja: conservar fila en procedencia");
    Check(roundTripProvenance[0].SourceSheet == "Procedencia", "XLSX multihoja: conservar hoja Procedencia");

    var sanitizedNamesPath = Path.Combine(root, "OTIS_nombres_hojas.xlsx");
    XlsxExporter.ExportWorkbook(sanitizedNamesPath,
    [
        new XlsxExporter.WorksheetData("", new[] { "Valor" }, Array.Empty<IReadOnlyList<string>>()),
        new XlsxExporter.WorksheetData("A/B", new[] { "Valor" }, Array.Empty<IReadOnlyList<string>>()),
        new XlsxExporter.WorksheetData("A?B", new[] { "Valor" }, Array.Empty<IReadOnlyList<string>>()),
        new XlsxExporter.WorksheetData("123456789012345678901234567890123456", new[] { "Valor" }, Array.Empty<IReadOnlyList<string>>()),
        new XlsxExporter.WorksheetData("A/B", new[] { "Valor" }, Array.Empty<IReadOnlyList<string>>())
    ]);
    using (var namesArchive = ZipFile.OpenRead(sanitizedNamesPath))
    {
        var entry = namesArchive.GetEntry("xl/workbook.xml")
            ?? throw new InvalidDataException("No se encontró el manifiesto de nombres de hojas.");
        using var stream = entry.Open();
        var workbook = XDocument.Load(stream);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var names = workbook.Descendants(ns + "sheet").Select(x => (string?)x.Attribute("name")).ToArray();
        Check(names[0] == "Resultados", "XLSX exportado: asignar nombre predeterminado a hojas vacías");
        Check(names[1] == "A_B" && names[2] == "A_B_2" && names[4] == "A_B_3",
            "XLSX exportado: sanear y desambiguar nombres de hojas duplicados");
        Check(names[3]?.Length == 31, "XLSX exportado: limitar nombres de hojas a 31 caracteres");
        Check(names.Distinct(StringComparer.OrdinalIgnoreCase).Count() == names.Length,
            "XLSX exportado: garantizar nombres de hojas únicos sin distinguir mayúsculas");
    }

    var xlsx = Path.Combine(root, "sample.xlsx");
    CreateMinimalXlsx(xlsx);
    var excelRecords = FileReader.Read(xlsx, "Datos");
    Check(excelRecords.Count == 1, "XLSX: lectura de hoja solicitada");
    Check(excelRecords[0].SourceSheet == "Datos", "XLSX: conservar nombre de hoja");
    Check(excelRecords[0].SourceRow == 8, "XLSX: conservar número real de fila");
    Check(excelRecords[0].Normalized.GetValueOrDefault("origin") == "+12025550100", "XLSX: leer cadenas compartidas y normalizar encabezados");
    Check(excelRecords[0].Normalized.GetValueOrDefault("date") == "2026-12-30", "XLSX: convertir fechas serializadas según el estilo de celda");
    Check(excelRecords[0].Values.GetValueOrDefault("Activo") == "TRUE", "XLSX: convertir celdas booleanas a texto legible");
    Check(excelRecords[0].Values.GetValueOrDefault("Error") == "#DIV/0!", "XLSX: conservar códigos de error de Excel");
    Check(excelRecords[0].Values.GetValueOrDefault("Calculado") == "2", "XLSX: leer el resultado almacenado de fórmulas sin ejecutarlas");
    Check(Path.GetFullPath(xlsx) == excelRecords[0].SourceFile, "XLSX: ruta absoluta de procedencia");

    var missingSheetThrown = false;
    try { _ = FileReader.Read(xlsx, "NoExiste"); }
    catch (InvalidDataException) { missingSheetThrown = true; }
    Check(missingSheetThrown, "XLSX: informar hoja inexistente");


    var provenanceCells = new[]
    {
        new KeyValuePair<string, string?>("source_file", "C:\\datos\\base.csv"),
        new KeyValuePair<string, string?>("source_sheet", "Datos"),
        new KeyValuePair<string, string?>("source_row", "8"),
        new KeyValuePair<string, string?>("merged_sources", """
        [
            {"source_file":"C:\\datos\\base.csv","source_sheet":"Datos","source_row":8},
            {"source_file":"C:\\datos\\otro.csv","source_sheet":"Hoja 2","source_row":12},
            {"source_file":"c:\\DATOS\\BASE.CSV","source_sheet":"datos","source_row":"8"},
            {"source_file":"C:\\datos\\tercero.csv","source_sheet":"Datos","source_row":""},
            null,
            42
        ]
        """)
    };
    var extractedProvenance = ProvenanceExtractor.Extract(provenanceCells);
    Check(extractedProvenance.Count == 2, "Procedencia: reunir referencias directas y múltiples fuentes eliminando duplicados sin distinguir mayúsculas");
    Check(extractedProvenance[0].File == "C:\\datos\\base.csv" &&
          extractedProvenance[0].Sheet == "Datos" && extractedProvenance[0].Row == "8",
          "Procedencia: conservar la referencia directa de archivo, hoja y fila");
    Check(extractedProvenance[1].File == "C:\\datos\\otro.csv" &&
          extractedProvenance[1].Sheet == "Hoja 2" && extractedProvenance[1].Row == "12",
          "Procedencia: extraer correctamente una fuente adicional");

    var malformedProvenance = ProvenanceExtractor.Extract(new[]
    {
        new KeyValuePair<string, string?>("source_file", "entrada.csv"),
        new KeyValuePair<string, string?>("source_row", "4"),
        new KeyValuePair<string, string?>("merged_sources", "{ JSON inválido"),
        new KeyValuePair<string, string?>("other_sources", """{"source_file":"ignorado.csv","source_row":2}""")
    });
    Check(malformedProvenance.Count == 1 && malformedProvenance[0].File == "entrada.csv",
        "Procedencia: tolerar JSON inválido y estructuras que no sean arrays");

    var separatorProvenance = ProvenanceExtractor.Extract(new[]
    {
        new KeyValuePair<string, string?>("source_file", "a\u001fb"),
        new KeyValuePair<string, string?>("source_sheet", "c"),
        new KeyValuePair<string, string?>("source_row", "1"),
        new KeyValuePair<string, string?>("extra_sources", """[{"source_file":"a","source_sheet":"b\u001fc","source_row":"1"}]""")
    });
    Check(separatorProvenance.Count == 2,
        "Procedencia: evitar colisiones de claves cuando los valores contienen separadores");

    Console.WriteLine("OTIS C# smoke tests: todas las comprobaciones aprobadas.");
}
finally
{
    try { Directory.Delete(root, recursive: true); } catch { }
}

static void CreateMinimalXlsx(string path)
{
    using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
    AddXml(archive, "xl/workbook.xml",
        """
        <?xml version="1.0" encoding="UTF-8"?>
        <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
          <sheets><sheet name="Datos" sheetId="1" r:id="rId1"/></sheets>
        </workbook>
        """);
    AddXml(archive, "xl/_rels/workbook.xml.rels",
        """
        <?xml version="1.0" encoding="UTF-8"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
        </Relationships>
        """);
    AddXml(archive, "xl/sharedStrings.xml",
        """
        <?xml version="1.0" encoding="UTF-8"?>
        <sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" count="8" uniqueCount="8">
          <si><t>Origen</t></si><si><t>Destino</t></si><si><t>Fecha</t></si>
          <si><t>Activo</t></si><si><t>Error</t></si><si><t>Calculado</t></si>
          <si><t>+12025550100</t></si><si><t>+12025550199</t></si>
        </sst>
        """);
    AddXml(archive, "xl/styles.xml",
        """
        <?xml version="1.0" encoding="UTF-8"?>
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <cellXfs count="2"><xf numFmtId="0" xfId="0"/><xf numFmtId="14" xfId="0" applyNumberFormat="1"/></cellXfs>
        </styleSheet>
        """);
    AddXml(archive, "xl/worksheets/sheet1.xml",
        """
        <?xml version="1.0" encoding="UTF-8"?>
        <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <sheetData>
            <row r="1"><c r="A1" t="s"><v>0</v></c><c r="B1" t="s"><v>1</v></c><c r="C1" t="s"><v>2</v></c><c r="D1" t="s"><v>3</v></c><c r="E1" t="s"><v>4</v></c><c r="F1" t="s"><v>5</v></c></row>
            <row r="8"><c r="A8" t="s"><v>6</v></c><c r="B8" t="s"><v>7</v></c><c r="C8" s="1"><v>46386</v></c><c r="D8" t="b"><v>1</v></c><c r="E8" t="e"><v>#DIV/0!</v></c><c r="F8"><f>1+1</f><v>2</v></c></row>
          </sheetData>
        </worksheet>
        """);
}

static void AddXml(ZipArchive archive, string path, string xml)
{
    var entry = archive.CreateEntry(path);
    using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
    writer.Write(xml);
}

static Dictionary<string, JsonElement> Options(string json)
{
    using var document = JsonDocument.Parse(json);
    return document.RootElement.EnumerateObject()
        .ToDictionary(x => x.Name, x => x.Value.Clone(), StringComparer.Ordinal);
}

static void CheckThrows<TException>(Action action, string name) where TException : Exception
{
    try { action(); }
    catch (TException) { Console.WriteLine("OK: " + name); return; }
    throw new InvalidOperationException("FALLO: " + name);
}

static void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("FALLO: " + name);
    Console.WriteLine("OK: " + name);
}

Attribute VB_Name = "modOTISMain"
Option Explicit

' OTIS Basic: operaciones disponibles desde la pestaña de Excel.
Public Sub OTIS_LeerHoja(control As IRibbonControl)
    OTIS_RunSheetOperation "read_records"
End Sub

Public Sub OTIS_ValidarDatos(control As IRibbonControl)
    OTIS_RunSheetOperation "validate_records"
End Sub

Public Sub OTIS_ResumenCDR(control As IRibbonControl)
    OTIS_RunSheetOperation "summary_cdr"
End Sub

Public Sub OTIS_ResumenSMS(control As IRibbonControl)
    OTIS_RunSheetOperation "summary_sms"
End Sub

Public Sub OTIS_ResumenAntenas(control As IRibbonControl)
    OTIS_RunSheetOperation "summary_locations"
End Sub

Public Sub OTIS_NormalizarTelefonos(control As IRibbonControl)
    OTIS_RunSheetOperation "normalize_phones"
End Sub

Public Sub OTIS_Deduplicar(control As IRibbonControl)
    OTIS_RunSheetOperation "deduplicate_exact"
End Sub

Public Sub OTIS_Buscar(control As IRibbonControl)
    OTIS_RunSheetOperation "global_search"
End Sub

Public Sub OTIS_SepararComunicaciones(control As IRibbonControl)
    OTIS_RunSheetOperation "separate_communications"
End Sub

Public Sub OTIS_ContactosComunes(control As IRibbonControl)
    OTIS_RunSheetOperation "common_contacts"
End Sub

Public Sub OTIS_GrafoRelaciones(control As IRibbonControl)
    OTIS_RunSheetOperation "relationship_graph"
End Sub

Public Sub OTIS_CompararUbicaciones(control As IRibbonControl)
    OTIS_RunSheetOperation "compare_locations"
End Sub

Public Sub OTIS_CompararArchivos(control As IRibbonControl)
    OTIS_RunFileOperation "compare_files"
End Sub

Public Sub OTIS_UnirArchivos(control As IRibbonControl)
    OTIS_RunFileOperation "merge_files"
End Sub

Private Sub OTIS_RunSheetOperation(ByVal operationName As String)
    Dim csvPath As String, exchangeDir As String, optionsJson As String
    Dim requestId As String, requestJson As String, responseJson As String, message As String
    On Error GoTo Failure
    If ActiveWorkbook Is Nothing Then Err.Raise vbObjectError + 720, "OTIS", "No hay un libro de trabajo activo."
    If ActiveWorkbook Is ThisWorkbook Then Err.Raise vbObjectError + 720, "OTIS", "Abra el libro con los registros antes de ejecutar OTIS."
    If ActiveSheet Is Nothing Then Err.Raise vbObjectError + 720, "OTIS", "No hay hoja activa."
    optionsJson = OTIS_CollectOptions(operationName)
    If Len(optionsJson) = 0 Then Exit Sub
    optionsJson = OTIS_AddSourceContext(optionsJson, ActiveWorkbook.FullName, ActiveSheet.Name)
    csvPath = OTIS_ExportActiveSheetCsv()
    requestId = "excel-" & OTIS_NewRunToken()
    exchangeDir = OTIS_GetTempDirectory() & Application.PathSeparator & "exchange_" & OTIS_NewRunToken()
    requestJson = "{""request_id"":""" & requestId & """,""operation"":""" & operationName & """," & _
                  """input"":{""path"":""" & OTIS_JsonEscape(csvPath) & """}," & _
                  """options"":" & OTIS_AddExchangeDir(optionsJson, exchangeDir) & "}"
    Application.StatusBar = "OTIS: procesando " & operationName & "..."
    responseJson = OTIS_RunEngine(requestJson)
    OTIS_VerifyResponse responseJson, requestId
    OTIS_ImportExchange exchangeDir, operationName
    Application.StatusBar = False
CleanExit:
    On Error Resume Next
    If Len(csvPath) > 0 And Len(Dir$(csvPath)) > 0 Then Kill csvPath
    OTIS_DeleteExchange exchangeDir
    On Error GoTo 0
    Exit Sub
Failure:
    message = Err.Description
    On Error Resume Next
    If Len(csvPath) > 0 And Len(Dir$(csvPath)) > 0 Then Kill csvPath
    OTIS_DeleteExchange exchangeDir
    Application.StatusBar = False
    On Error GoTo 0
    OTIS_ShowError message
End Sub

Private Sub OTIS_RunFileOperation(ByVal operationName As String)
    Dim pathsJson As String, exchangeDir As String, requestId As String
    Dim requestJson As String, responseJson As String, optionsJson As String, message As String
    On Error GoTo Failure
    If ActiveWorkbook Is Nothing Then Err.Raise vbObjectError + 720, "OTIS", "No hay un libro de trabajo activo."
    If ActiveWorkbook Is ThisWorkbook Then Err.Raise vbObjectError + 720, "OTIS", "Abra el libro con los registros antes de ejecutar OTIS."
    pathsJson = OTIS_SelectFilesJson(operationName = "merge_files")
    If Len(pathsJson) = 0 Then Exit Sub
    requestId = "excel-" & OTIS_NewRunToken()
    exchangeDir = OTIS_GetTempDirectory() & Application.PathSeparator & "exchange_" & OTIS_NewRunToken()
    optionsJson = OTIS_AddExchangeDir("{}", exchangeDir)
    requestJson = "{""request_id"":""" & requestId & """,""operation"":""" & operationName & """," & _
                  """input"":{""paths"":" & pathsJson & "},""options"":" & optionsJson & "}"
    Application.StatusBar = "OTIS: procesando archivos..."
    responseJson = OTIS_RunEngine(requestJson)
    OTIS_VerifyResponse responseJson, requestId
    OTIS_ImportExchange exchangeDir, operationName
    Application.StatusBar = False
CleanExit:
    OTIS_DeleteExchange exchangeDir
    Exit Sub
Failure:
    message = Err.Description
    On Error Resume Next
    OTIS_DeleteExchange exchangeDir
    Application.StatusBar = False
    On Error GoTo 0
    OTIS_ShowError message
End Sub


Private Function OTIS_AddSourceContext(ByVal optionsJson As String, ByVal sourceFile As String, ByVal sourceSheet As String) As String
    Dim prefix As String
    prefix = Left$(optionsJson, Len(optionsJson) - 1)
    If prefix <> "{" Then prefix = prefix & ","
    OTIS_AddSourceContext = prefix & """source_file"":""" & OTIS_JsonEscape(sourceFile) & """," & _
                            """source_sheet"":""" & OTIS_JsonEscape(sourceSheet) & """}"
End Function

Private Function OTIS_CollectOptions(ByVal operationName As String) As String
    Dim answer As String, target As String, second As String
    Select Case operationName
        Case "summary_cdr", "summary_sms", "summary_locations"
            target = InputBox("Número investigado (opcional). Déjelo vacío si desea estadísticas globales:", "OTIS — Parámetros")
            If Len(target) > 0 Then OTIS_CollectOptions = "{""subject_number"":""" & OTIS_JsonEscape(target) & """}"
            If Len(target) = 0 Then OTIS_CollectOptions = "{}"
        Case "separate_communications", "common_contacts", "relationship_graph"
            If operationName = "separate_communications" Then
                answer = InputBox("Introduzca al menos dos números a incluir, separados por punto y coma (;):", "OTIS — Selección de números")
            Else
                answer = InputBox("Introduzca al menos dos números, separados por punto y coma (;):", "OTIS — Sujetos")
            End If
            If Len(Trim$(answer)) = 0 Then Exit Function
            If OTIS_CountListItems(answer) < 2 Then Err.Raise vbObjectError + 730, "OTIS", "Debe indicar al menos dos números separados por punto y coma."
            If operationName <> "separate_communications" And OTIS_CountListItems(answer) > 20 Then _
                Err.Raise vbObjectError + 730, "OTIS", "Contactos y grafos admiten como máximo 20 números por ejecución."
            If operationName = "separate_communications" Then
                OTIS_CollectOptions = "{""selected_numbers"":" & OTIS_SemicolonListToJson(answer) & "}"
            Else
                OTIS_CollectOptions = "{""subject_numbers"":" & OTIS_SemicolonListToJson(answer) & "}"
            End If
        Case "global_search"
            answer = InputBox("Texto o número que desea buscar en los registros:", "OTIS — Búsqueda")
            If Len(Trim$(answer)) = 0 Then Exit Function
            OTIS_CollectOptions = "{""query"":""" & OTIS_JsonEscape(answer) & """,""limit"":5000}"
        Case "compare_locations"
            target = InputBox("Primer número:", "OTIS — Comparar ubicaciones")
            If Len(target) = 0 Then Exit Function
            second = InputBox("Segundo número:", "OTIS — Comparar ubicaciones")
            If Len(second) = 0 Then Exit Function
            answer = InputBox("Ventana temporal en minutos (0 a 1440):", "OTIS — Comparar ubicaciones", "60")
            If Len(answer) = 0 Then Exit Function
            If Not IsNumeric(answer) Then Err.Raise vbObjectError + 731, "OTIS", "La ventana debe ser un número entero entre 0 y 1440."
            If CDbl(answer) < 0 Or CDbl(answer) > 1440 Or CDbl(answer) <> Fix(CDbl(answer)) Then Err.Raise vbObjectError + 731, "OTIS", "La ventana debe ser un número entero entre 0 y 1440."
            OTIS_CollectOptions = "{""number_a"":""" & OTIS_JsonEscape(target) & """,""number_b"":""" & OTIS_JsonEscape(second) & """,""window_minutes"":" & CStr(CLng(CDbl(answer))) & "}"
        Case Else
            OTIS_CollectOptions = "{}"
    End Select
End Function

Private Function OTIS_CountListItems(ByVal value As String) As Long
    Dim parts As Variant, i As Long
    parts = Split(value, ";")
    For i = LBound(parts) To UBound(parts)
        If Len(Trim$(CStr(parts(i)))) > 0 Then OTIS_CountListItems = OTIS_CountListItems + 1
    Next i
End Function

Private Function OTIS_SemicolonListToJson(ByVal value As String) As String
    Dim parts As Variant, i As Long, item As String, result As String
    parts = Split(value, ";")
    result = "["
    For i = LBound(parts) To UBound(parts)
        item = Trim$(CStr(parts(i)))
        If Len(item) > 0 Then
            If result <> "[" Then result = result & ","
            result = result & """" & OTIS_JsonEscape(item) & """"
        End If
    Next i
    result = result & "]"
    If result = "[]" Then Err.Raise vbObjectError + 732, "OTIS", "La lista de números está vacía."
    OTIS_SemicolonListToJson = result
End Function

Private Function OTIS_AddExchangeDir(ByVal optionsJson As String, ByVal exchangeDir As String) As String
    If optionsJson = "{}" Then
        OTIS_AddExchangeDir = "{""exchange_dir"":""" & OTIS_JsonEscape(exchangeDir) & """}"
    Else
        OTIS_AddExchangeDir = Left$(optionsJson, Len(optionsJson) - 1) & ",""exchange_dir"":""" & OTIS_JsonEscape(exchangeDir) & """}"
    End If
End Function

Private Sub OTIS_ImportExchange(ByVal exchangeDir As String, ByVal operationName As String)
    Dim fileName As String, filePath As String, ws As Worksheet, qt As QueryTable
    Dim baseName As String, lastCell As Range, addedSheets As Collection, addedSheet As Worksheet
    Dim savedError As Long, savedDescription As String, oldAlerts As Boolean
    Set addedSheets = New Collection
    On Error GoTo ImportFailure
    If Len(Dir$(exchangeDir, vbDirectory)) = 0 Then Err.Raise vbObjectError + 736, "OTIS", "El motor no generó conjuntos de datos para incorporar al libro."
    fileName = Dir$(exchangeDir & Application.PathSeparator & "*.csv")
    If Len(fileName) = 0 Then Err.Raise vbObjectError + 736, "OTIS", "La operación no produjo tablas para Excel."
    Do While Len(fileName) > 0
        filePath = exchangeDir & Application.PathSeparator & fileName
        Set ws = ActiveWorkbook.Worksheets.Add(After:=ActiveWorkbook.Worksheets(ActiveWorkbook.Worksheets.Count))
        addedSheets.Add ws
        baseName = "OTIS_" & Left$(operationName, 10) & "_" & Left$(fileName, 12)
        ws.Name = OTIS_UniqueSheetName(baseName)
        Set qt = ws.QueryTables.Add(Connection:="TEXT;" & filePath, Destination:=ws.Range("A1"))
        With qt
            .TextFilePlatform = 65001
            .TextFileParseType = xlDelimited
            .TextFileCommaDelimiter = True
            .TextFileSemicolonDelimiter = False
            .TextFileTabDelimiter = False
            .TextFileTextQualifier = xlTextQualifierDoubleQuote
            .TextFileColumnDataTypes = OTIS_AllTextFieldInfo(16384)
            .AdjustColumnWidth = True
            .Refresh BackgroundQuery:=False
            .Delete
        End With
        Set lastCell = ws.Cells.Find(What:="*", After:=ws.Range("A1"), LookIn:=xlFormulas, _
                                     LookAt:=xlPart, SearchOrder:=xlByRows, SearchDirection:=xlPrevious)
        If Not lastCell Is Nothing Then
            ws.Range("A1", ws.Cells(lastCell.Row, ws.Cells(1, ws.Columns.Count).End(xlToLeft).Column)).AutoFilter
            ws.Rows(1).Font.Bold = True
            ws.Rows(1).Interior.Color = RGB(31, 78, 121)
            ws.Rows(1).Font.Color = RGB(255, 255, 255)
            ws.Rows(1).WrapText = True
            ws.Rows(1).RowHeight = 30
            ws.UsedRange.Columns.AutoFit
            ws.Activate
            ActiveWindow.FreezePanes = False
            ws.Range("A2").Select
            ActiveWindow.FreezePanes = True
        End If
        fileName = Dir$()
    Loop
    Exit Sub
ImportFailure:
    savedError = Err.Number
    savedDescription = Err.Description
    oldAlerts = Application.DisplayAlerts
    Application.DisplayAlerts = False
    On Error Resume Next
    For Each addedSheet In addedSheets
        addedSheet.Delete
    Next addedSheet
    Application.DisplayAlerts = oldAlerts
    On Error GoTo 0
    Err.Raise savedError, "OTIS_ImportExchange", savedDescription
End Sub

Private Function OTIS_AllTextFieldInfo(ByVal columnCount As Long) As Variant
    Dim result() As Variant, i As Long
    ReDim result(1 To columnCount)
    For i = 1 To columnCount
        result(i) = Array(i, xlTextFormat)
    Next i
    OTIS_AllTextFieldInfo = result
End Function

Private Function OTIS_UniqueSheetName(ByVal requestedName As String) As String
    Dim baseName As String, candidate As String, suffix As Long, ws As Worksheet
    Dim invalid As Variant, item As Variant
    baseName = requestedName
    invalid = Array("[", "]", ":", "*", "?", "/", "\")
    For Each item In invalid
        baseName = Replace$(baseName, CStr(item), "_")
    Next item
    baseName = Left$(baseName, 31)
    candidate = baseName
    suffix = 2
    Do While OTIS_SheetExists(candidate)
        candidate = Left$(baseName, 31 - Len(CStr(suffix)) - 1) & "_" & CStr(suffix)
        suffix = suffix + 1
    Loop
    OTIS_UniqueSheetName = candidate
End Function

Private Function OTIS_SheetExists(ByVal sheetName As String) As Boolean
    Dim ws As Worksheet
    On Error Resume Next
    Set ws = ActiveWorkbook.Worksheets(sheetName)
    OTIS_SheetExists = Not ws Is Nothing
    On Error GoTo 0
End Function

Private Sub OTIS_DeleteExchange(ByVal exchangeDir As String)
    Dim fileName As String
    On Error Resume Next
    If Len(exchangeDir) = 0 Then Exit Sub
    fileName = Dir$(exchangeDir & Application.PathSeparator & "*.*")
    Do While Len(fileName) > 0
        Kill exchangeDir & Application.PathSeparator & fileName
        fileName = Dir$()
    Loop
    RmDir exchangeDir
    On Error GoTo 0
End Sub

Private Function OTIS_SelectFilesJson(ByVal allowMultiple As Boolean) As String
    Dim picker As Object, i As Long, result As String
    Set picker = Application.FileDialog(3) ' msoFileDialogFilePicker
    With picker
        .Title = "OTIS — Seleccione archivos CSV o Excel"
        .AllowMultiSelect = True
        .Filters.Clear
        .Filters.Add "Archivos de datos", "*.csv;*.xlsx;*.xlsm"
        If .Show <> -1 Then Exit Function
        If Not allowMultiple And .SelectedItems.Count <> 2 Then Err.Raise vbObjectError + 733, "OTIS", "Seleccione exactamente dos archivos para comparar."
        If allowMultiple And .SelectedItems.Count < 1 Then Exit Function
        If Not allowMultiple And .SelectedItems.Count > 2 Then Err.Raise vbObjectError + 734, "OTIS", "Seleccione exactamente dos archivos."
        result = "["
        For i = 1 To .SelectedItems.Count
            If i > 1 Then result = result & ","
            result = result & """" & OTIS_JsonEscape(CStr(.SelectedItems(i))) & """"
        Next i
        OTIS_SelectFilesJson = result & "]"
    End With
End Function

Private Sub OTIS_VerifyResponse(ByVal responseJson As String, ByVal requestId As String)
    If InStr(1, responseJson, """request_id"":""" & requestId & """", vbTextCompare) = 0 And _
       InStr(1, responseJson, """request_id"": """ & requestId & """", vbTextCompare) = 0 Then _
        Err.Raise vbObjectError + 721, "OTIS", "La respuesta recibida no corresponde a la solicitud enviada."
    If InStr(1, responseJson, """status"": ""error""", vbTextCompare) > 0 Or _
       InStr(1, responseJson, """status"":""error""", vbTextCompare) > 0 Then _
        Err.Raise vbObjectError + 722, "OTIS", "El motor rechazó la operación. Revise los parámetros y el archivo de origen."
End Sub


Attribute VB_Name = "modOTISBridge"
Option Explicit

Public Function OTIS_ProjectRoot() As String
    OTIS_ProjectRoot = ThisWorkbook.Path
End Function

Public Function OTIS_GetTempDirectory() As String
    Dim basePath As String, appPath As String
    basePath = Environ$("TEMP")
    If Len(basePath) = 0 Then basePath = Environ$("TMP")
    If Len(basePath) = 0 Then Err.Raise vbObjectError + 699, "OTIS", "Windows no informó una carpeta temporal disponible."
    appPath = basePath & Application.PathSeparator & "OTIS_Analisis_Basic"
    If Dir$(appPath, vbDirectory) = vbNullString Then MkDir appPath
    OTIS_GetTempDirectory = appPath
End Function

Public Function OTIS_Quote(ByVal value As String) As String
    OTIS_Quote = Chr$(34) & Replace(value, Chr$(34), Chr$(34) & Chr$(34)) & Chr$(34)
End Function

Public Function OTIS_JsonEscape(ByVal value As String) As String
    value = Replace(value, "\", "\\")
    value = Replace(value, """", "\""")
    value = Replace(value, vbCrLf, "\n")
    value = Replace(value, vbCr, "\n")
    value = Replace(value, vbLf, "\n")
    value = Replace(value, vbTab, "\t")
    OTIS_JsonEscape = value
End Function

Public Function OTIS_ReadText(ByVal filePath As String) As String
    Dim stream As Object
    Set stream = CreateObject("ADODB.Stream")
    stream.Type = 2
    stream.Charset = "utf-8"
    stream.Open
    stream.LoadFromFile filePath
    OTIS_ReadText = stream.ReadText(-1)
    stream.Close
End Function

Public Sub OTIS_WriteUtf8(ByVal filePath As String, ByVal content As String)
    Dim stream As Object
    Set stream = CreateObject("ADODB.Stream")
    stream.Type = 2
    stream.Charset = "utf-8"
    stream.Open
    stream.WriteText content
    stream.SaveToFile filePath, 2
    stream.Close
End Sub

Public Function OTIS_NewRunToken() As String
    Dim token As String, candidate As String, tempDir As String, attempt As Long
    tempDir = OTIS_GetTempDirectory()
    token = Format$(Now, "yyyymmddhhnnss") & "_" & Replace$(Format$(Timer, "0.000"), ".", "") & "_" & CStr(Application.Hwnd)
    candidate = tempDir & Application.PathSeparator & "request_" & token & ".json"
    Do While Len(Dir$(candidate)) > 0 And attempt < 100
        attempt = attempt + 1
        candidate = tempDir & Application.PathSeparator & "request_" & token & "_" & CStr(attempt) & ".json"
    Loop
    If Len(Dir$(candidate)) > 0 Then Err.Raise vbObjectError + 700, "OTIS", "No se pudo reservar un archivo temporal único."
    OTIS_NewRunToken = Mid$(candidate, InStrRev(candidate, "request_") + 8)
    OTIS_NewRunToken = Replace$(OTIS_NewRunToken, ".json", vbNullString)
End Function

Public Function OTIS_RunEngine(ByVal requestJson As String) As String
    Dim root As String, tempDir As String, requestPath As String, responsePath As String
    Dim pythonExe As String, command As String, q As String, token As String
    Dim shell As Object, exitCode As Long, responseText As String
    Dim savedError As Long, savedDescription As String

    root = OTIS_ProjectRoot()
    If Len(root) = 0 Then Err.Raise vbObjectError + 701, "OTIS", "Guarde el libro/complemento en una carpeta antes de ejecutar OTIS."
    tempDir = OTIS_GetTempDirectory()
    token = OTIS_NewRunToken()
    requestPath = tempDir & Application.PathSeparator & "request_" & token & ".json"
    responsePath = tempDir & Application.PathSeparator & "response_" & token & ".json"
    pythonExe = Environ$("OTIS_PYTHON")
    If Len(pythonExe) = 0 Then pythonExe = "python"
    On Error GoTo RunFailure

    OTIS_WriteUtf8 requestPath, requestJson
    q = Chr$(34)
    command = "cmd.exe /d /s /c " & q & q & pythonExe & q & " -m Engine.otis_basic < " & q & requestPath & q & " > " & q & responsePath & q & q
    Set shell = CreateObject("WScript.Shell")
    shell.CurrentDirectory = root
    exitCode = shell.Run(command, 0, True)

    If Len(Dir$(responsePath)) = 0 Then
        On Error Resume Next
        Kill requestPath
        On Error GoTo 0
        Err.Raise vbObjectError + 702, "OTIS", "El motor no generó respuesta. Compruebe Python, la ruta configurada en OTIS_PYTHON y requirements.txt."
    End If
    responseText = OTIS_ReadText(responsePath)
    On Error Resume Next
    Kill requestPath
    Kill responsePath
    On Error GoTo 0
    If exitCode <> 0 Then Err.Raise vbObjectError + 703, "OTIS", "El proceso Python terminó con código " & CStr(exitCode) & "."
    If Len(responseText) = 0 Then Err.Raise vbObjectError + 704, "OTIS", "El motor devolvió una respuesta vacía."
    If InStr(1, responseText, """status"": ""error""", vbTextCompare) > 0 Or _
       InStr(1, responseText, """status"":""error""", vbTextCompare) > 0 Then _
        Err.Raise vbObjectError + 705, "OTIS", "El motor rechazó la operación: " & responseText
    OTIS_RunEngine = responseText
    Exit Function
RunFailure:
    savedError = Err.Number
    savedDescription = Err.Description
    On Error Resume Next
    If Len(Dir$(requestPath)) > 0 Then Kill requestPath
    If Len(Dir$(responsePath)) > 0 Then Kill responsePath
    On Error GoTo 0
    Err.Raise savedError, "OTIS_RunEngine", savedDescription
End Function

Public Function OTIS_ExportActiveSheetCsv() As String
    Dim ws As Worksheet, used As Range, rowIndex As Long, colIndex As Long
    Dim line As String, fieldValue As String, tempDir As String, filePath As String
    Dim stream As Object, cellValue As Variant, displayValue As String
    Dim savedError As Long, savedDescription As String

    Set ws = ActiveSheet
    Set used = ws.UsedRange
    If used Is Nothing Then Err.Raise vbObjectError + 710, "OTIS", "La hoja activa está vacía."
    If Application.WorksheetFunction.CountA(used) = 0 Then Err.Raise vbObjectError + 710, "OTIS", "La hoja activa está vacía."
    tempDir = OTIS_GetTempDirectory()
    filePath = tempDir & Application.PathSeparator & "active_sheet_" & OTIS_NewRunToken() & ".csv"
    On Error GoTo ExportFailure
    Set stream = CreateObject("ADODB.Stream")
    stream.Type = 2
    stream.Charset = "utf-8"
    stream.Open

    For rowIndex = 1 To used.Rows.Count
        line = vbNullString
        For colIndex = 1 To used.Columns.Count
            cellValue = used.Cells(rowIndex, colIndex).Value
            displayValue = CStr(used.Cells(rowIndex, colIndex).Text)
            fieldValue = OTIS_CsvField(cellValue, displayValue)
            If colIndex > 1 Then line = line & ","
            line = line & fieldValue
        Next colIndex
        ' Keep the true worksheet row even when UsedRange starts below row 1
        ' or a quoted cell contains embedded line breaks.
        If rowIndex = 1 Then
            line = line & "," & OTIS_CsvField("__OTIS_SOURCE_ROW__", vbNullString)
        ElseIf Application.WorksheetFunction.CountA(used.Rows(rowIndex)) > 0 Then
            line = line & "," & OTIS_CsvField(CStr(used.Row + rowIndex - 1), vbNullString)
        Else
            line = line & "," & OTIS_CsvField(vbNullString, vbNullString)
        End If
        stream.WriteText line & vbCrLf
    Next rowIndex
    stream.SaveToFile filePath, 2
    stream.Close
    OTIS_ExportActiveSheetCsv = filePath
    Exit Function

ExportFailure:
    savedError = Err.Number
    savedDescription = Err.Description
    On Error Resume Next
    If Not stream Is Nothing Then stream.Close
    If Len(Dir$(filePath)) > 0 Then Kill filePath
    On Error GoTo 0
    Err.Raise savedError, "OTIS_ExportActiveSheetCsv", savedDescription
End Function

Private Function OTIS_CsvField(ByVal value As Variant, ByVal displayValue As String) As String
    Dim textValue As String
    If IsError(value) Then
        textValue = displayValue
    ElseIf IsEmpty(value) Or IsNull(value) Then
        textValue = vbNullString
    ElseIf VarType(value) = vbDate Then
        textValue = Format$(CDate(value), "yyyy-mm-dd hh:nn:ss")
    ElseIf VarType(value) = vbByte Or VarType(value) = vbInteger Or VarType(value) = vbLong Or _
           VarType(value) = vbSingle Or VarType(value) = vbDouble Or VarType(value) = vbCurrency Or _
           VarType(value) = vbDecimal Then
        textValue = Replace(CStr(value), CStr(Application.International(3)), ".")
    Else
        textValue = CStr(value)
    End If
    ' Quote every field: commas, line breaks, quotes and locale decimals stay data.
    OTIS_CsvField = Chr$(34) & Replace(textValue, Chr$(34), Chr$(34) & Chr$(34)) & Chr$(34)
End Function

Imports System.IO
Imports System.Text

Public Module Diagnostics
    Public Function SaveCrashLog(ex As Exception) As String
        Try
            Dim dir = Path.Combine(AppContext.BaseDirectory, "logs")
            Directory.CreateDirectory(dir)
            Dim logPath = IO.Path.Combine(dir, $"crash-{DateTime.Now:yyyyMMdd-HHmmss}.log")
            File.WriteAllText(logPath,
                $"BoothSalesLedger crash {DateTime.Now:yyyy-MM-dd HH:mm:ss}{vbLf}{ex}{vbLf}",
                New UTF8Encoding(False))
            Return logPath
        Catch
            Return ""
        End Try
    End Function
End Module

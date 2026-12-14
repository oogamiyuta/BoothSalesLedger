Imports System.IO
Imports System.Text

''' <summary>
''' 依存ライブラリなしのCSVパーサー。
''' ダブルクォート囲み、クォート内のカンマ・改行・""エスケープに対応。
''' 文字コードは UTF-8(BOM有無どちらも)と Shift_JIS を自動判定する。
''' </summary>
Public Module CsvParser

    Public Function Parse(text As String) As List(Of String())
        Dim rows As New List(Of String())
        If String.IsNullOrEmpty(text) Then Return rows

        Dim fields As New List(Of String)
        Dim sb As New StringBuilder()
        Dim inQuotes As Boolean = False
        Dim i As Integer = 0
        Dim fieldStarted As Boolean = False

        While i < text.Length
            Dim c = text(i)
            If inQuotes Then
                If c = """"c Then
                    If i + 1 < text.Length AndAlso text(i + 1) = """"c Then
                        sb.Append(""""c)
                        i += 2
                        Continue While
                    Else
                        inQuotes = False
                        i += 1
                        Continue While
                    End If
                Else
                    sb.Append(c)
                    i += 1
                    Continue While
                End If
            Else
                Select Case c
                    Case """"c
                        If Not fieldStarted Then
                            inQuotes = True
                            fieldStarted = True
                        Else
                            sb.Append(c)
                        End If
                        i += 1
                    Case ","c
                        fields.Add(sb.ToString())
                        sb.Clear()
                        fieldStarted = False
                        i += 1
                    Case ControlChars.Cr, ControlChars.Lf
                        If c = ControlChars.Cr AndAlso i + 1 < text.Length AndAlso text(i + 1) = ControlChars.Lf Then
                            i += 1
                        End If
                        fields.Add(sb.ToString())
                        sb.Clear()
                        fieldStarted = False
                        rows.Add(fields.ToArray())
                        fields.Clear()
                        i += 1
                    Case Else
                        sb.Append(c)
                        fieldStarted = True
                        i += 1
                End Select
            End If
        End While

        If fieldStarted OrElse sb.Length > 0 OrElse fields.Count > 0 Then
            fields.Add(sb.ToString())
            rows.Add(fields.ToArray())
        End If

        ' 末尾の完全な空行を取り除く
        While rows.Count > 0 AndAlso rows(rows.Count - 1).All(Function(f) String.IsNullOrWhiteSpace(f))
            rows.RemoveAt(rows.Count - 1)
        End While
        Return rows
    End Function

    ''' <summary>ファイルを読んで文字列化する。UTF-8として不正なら Shift_JIS で読み直す。</summary>
    Public Function ReadFileText(path As String) As String
        Dim bytes = File.ReadAllBytes(path)
        ' BOM付きUTF-8
        If bytes.Length >= 3 AndAlso bytes(0) = &HEF AndAlso bytes(1) = &HBB AndAlso bytes(2) = &HBF Then
            Return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3)
        End If
        Try
            Dim strictUtf8 As New UTF8Encoding(False, True)
            Return strictUtf8.GetString(bytes)
        Catch ex As DecoderFallbackException
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)
            Return Encoding.GetEncoding("shift_jis").GetString(bytes)
        End Try
    End Function

    ''' <summary>CSVの1行分をエスケープして組み立てる。</summary>
    Public Function EscapeField(value As String) As String
        If value Is Nothing Then value = ""
        If value.Contains(",") OrElse value.Contains("""") OrElse
           value.Contains(ControlChars.Cr) OrElse value.Contains(ControlChars.Lf) Then
            Return """" & value.Replace("""", """""") & """"
        End If
        Return value
    End Function

    Public Function JoinRow(fields As IEnumerable(Of String)) As String
        Return String.Join(",", fields.Select(Function(f) EscapeField(f)))
    End Function
End Module

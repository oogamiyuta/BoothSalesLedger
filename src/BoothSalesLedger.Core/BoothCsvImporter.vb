Imports System.Globalization

Public Class ImportResult
    Public Property Sales As New List(Of SaleRecord)
    Public Property Warnings As New List(Of String)
    Public Property Headers As String() = Array.Empty(Of String)()
    Public Property Mapping As ColumnMapping
    Public Property SkippedRows As Integer
End Class

''' <summary>
''' BOOTHの売上/注文CSVを取り込む。完全ローカル動作(通信なし)。
''' 列名は ColumnMapper の自動判定+手動上書きで吸収する。
''' </summary>
Public Module BoothCsvImporter

    Public Function ImportText(csvText As String,
                               Optional manualMapping As ColumnMapping = Nothing) As ImportResult
        Dim result As New ImportResult()
        Dim rows = CsvParser.Parse(csvText)
        If rows.Count = 0 Then
            result.Warnings.Add("CSVが空です。")
            result.Mapping = If(manualMapping, New ColumnMapping())
            Return result
        End If

        result.Headers = rows(0)
        result.Mapping = If(manualMapping, ColumnMapper.AutoDetect(result.Headers))
        If Not result.Mapping.HasRequired Then
            result.Warnings.Add(
                "必須列が判定できませんでした: " &
                String.Join("、", result.Mapping.MissingRequiredNames()) &
                "。列の対応付けを確認してください。")
            Return result
        End If

        Dim m = result.Mapping
        For r = 1 To rows.Count - 1
            Dim row = rows(r)
            If row.All(Function(f) String.IsNullOrWhiteSpace(f)) Then Continue For

            Dim dateText = GetField(row, m.DateIndex)
            Dim orderDate As DateTime
            If Not TryParseDate(dateText, orderDate) Then
                result.SkippedRows += 1
                result.Warnings.Add($"{r + 1}行目: 日付を読み取れませんでした({dateText})。")
                Continue For
            End If

            Dim amount As Long
            If Not TryParseAmount(GetField(row, m.AmountIndex), amount) Then
                result.SkippedRows += 1
                result.Warnings.Add($"{r + 1}行目: 金額を読み取れませんでした({GetField(row, m.AmountIndex)})。")
                Continue For
            End If

            Dim sale As New SaleRecord With {
                .OrderId = GetField(row, m.OrderIdIndex).Trim(),
                .OrderDate = orderDate,
                .ProductName = If(String.IsNullOrWhiteSpace(GetField(row, m.ProductIndex)),
                                  "(商品名なし)", GetField(row, m.ProductIndex).Trim()),
                .Amount = amount,
                .Status = GetField(row, m.StatusIndex).Trim()
            }

            Dim qty As Integer
            If TryParseQuantity(GetField(row, m.QuantityIndex), qty) Then sale.Quantity = qty

            Dim boost As Long
            If TryParseAmount(GetField(row, m.BoostIndex), boost) Then sale.BoostAmount = boost

            Dim fee As Long
            If m.FeeIndex >= 0 AndAlso TryParseAmount(GetField(row, m.FeeIndex), fee) Then
                sale.ActualFee = fee
            End If

            Dim refund As Long
            If TryParseAmount(GetField(row, m.RefundIndex), refund) AndAlso refund <> 0 Then
                sale.RefundAmount = Math.Abs(refund)
            ElseIf sale.Status.Contains("返金") OrElse sale.Status.Contains("キャンセル") Then
                ' ステータスが返金/キャンセルで返金額列が無い場合は全額返金として扱う
                sale.RefundAmount = sale.GrossTotal
            End If

            result.Sales.Add(sale)
        Next
        Return result
    End Function

    Public Function ImportFile(path As String,
                               Optional manualMapping As ColumnMapping = Nothing) As ImportResult
        Return ImportText(CsvParser.ReadFileText(path), manualMapping)
    End Function

    Private Function GetField(row As String(), index As Integer) As String
        If index < 0 OrElse index >= row.Length Then Return ""
        Return If(row(index), "")
    End Function

    ''' <summary>"1,000円" "¥1,000" "-500" "(500)" 等の金額表記を吸収する。</summary>
    Public Function TryParseAmount(text As String, ByRef value As Long) As Boolean
        value = 0
        If String.IsNullOrWhiteSpace(text) Then Return False
        Dim s = text.Trim().
            Replace(",", "").Replace("¥", "").Replace("￥", "").
            Replace("円", "").Replace(" ", "").Replace("　", "")
        Dim negative As Boolean = False
        If s.StartsWith("(") AndAlso s.EndsWith(")") Then
            negative = True
            s = s.Substring(1, s.Length - 2)
        End If
        If s.StartsWith("-") OrElse s.StartsWith("▲") Then
            negative = True
            s = s.Substring(1)
        End If
        If s.StartsWith("+") Then s = s.Substring(1)
        Dim d As Decimal
        If Not Decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, d) Then
            Return False
        End If
        value = CLng(Math.Round(d, MidpointRounding.AwayFromZero))
        If negative Then value = -value
        Return True
    End Function

    Public Function TryParseQuantity(text As String, ByRef value As Integer) As Boolean
        value = 1
        If String.IsNullOrWhiteSpace(text) Then Return False
        Dim amount As Long
        If Not TryParseAmount(text, amount) Then Return False
        If amount <= 0 OrElse amount > Integer.MaxValue Then Return False
        value = CInt(amount)
        Return True
    End Function

    Private ReadOnly DateFormats As String() = {
        "yyyy/MM/dd HH:mm:ss", "yyyy/MM/dd HH:mm", "yyyy/MM/dd",
        "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd",
        "yyyy年M月d日 HH:mm", "yyyy年M月d日",
        "yyyyMMddHHmmss", "yyyyMMdd"
    }

    Public Function TryParseDate(text As String, ByRef value As DateTime) As Boolean
        value = DateTime.MinValue
        If String.IsNullOrWhiteSpace(text) Then Return False
        Dim s = text.Trim()
        If DateTime.TryParseExact(s, DateFormats, CultureInfo.InvariantCulture,
                                  DateTimeStyles.None, value) Then
            Return True
        End If
        Return DateTime.TryParse(s, CultureInfo.GetCultureInfo("ja-JP"),
                                 DateTimeStyles.None, value)
    End Function
End Module

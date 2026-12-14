''' <summary>月別・商品別集計と、副業20万円ライン判定(無料版の範囲)。</summary>
Public Module Aggregator

    Public Function MonthlySummary(sales As IEnumerable(Of SaleRecord)) As List(Of SummaryRow)
        Return GroupSummary(sales, Function(s) s.OrderDate.ToString("yyyy-MM"))
    End Function

    Public Function ProductSummary(sales As IEnumerable(Of SaleRecord)) As List(Of SummaryRow)
        Dim rows = GroupSummary(sales, Function(s) s.ProductName)
        Return rows.OrderByDescending(Function(r) r.NetTotal).ToList()
    End Function

    Private Function GroupSummary(sales As IEnumerable(Of SaleRecord),
                                 keySelector As Func(Of SaleRecord, String)) As List(Of SummaryRow)
        Dim dict As New Dictionary(Of String, SummaryRow)
        For Each sale In sales
            Dim key = keySelector(sale)
            Dim row As SummaryRow = Nothing
            If Not dict.TryGetValue(key, row) Then
                row = New SummaryRow With {.Key = key}
                dict(key) = row
            End If
            row.AddSale(sale)
        Next
        Return dict.Values.OrderBy(Function(r) r.Key, StringComparer.Ordinal).ToList()
    End Function

    Public Function TotalRow(sales As IEnumerable(Of SaleRecord), label As String) As SummaryRow
        Dim row As New SummaryRow With {.Key = label}
        For Each sale In sales
            row.AddSale(sale)
        Next
        Return row
    End Function

    ''' <summary>
    ''' 指定年の所得見込みと20万円ライン判定。
    ''' 無料版は経費を差し引かず、手取りをそのまま所得見込みとする目安表示。
    ''' </summary>
    Public Function IncomeLine(sales As IEnumerable(Of SaleRecord),
                               year As Integer) As IncomeLineResult
        Dim netSales = sales.Where(Function(s) s.OrderDate.Year = year).
                             Sum(Function(s) s.Net)
        Return New IncomeLineResult With {
            .Year = year,
            .NetSales = netSales,
            .EstimatedIncome = netSales
        }
    End Function
End Module

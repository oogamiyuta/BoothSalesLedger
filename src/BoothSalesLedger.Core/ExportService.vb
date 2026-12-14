Imports System.Text

''' <summary>
''' CSV書き出し(無料版の範囲: 月別・商品別集計)。
''' 税務助言ではなく、集計補助である旨の注意書きを共通で持つ。
''' </summary>
Public Module ExportService

    Public Const Disclaimer As String =
        "本ツールは集計補助であり、税務助言ではありません。申告の要否や区分は税務署・税理士等に確認してください。"

    Private Function SummaryCsv(rows As List(Of SummaryRow), keyHeader As String) As String
        Dim sb As New StringBuilder()
        sb.AppendLine(CsvParser.JoinRow({keyHeader, "件数", "売上合計", "BOOST内数", "手数料", "返金", "手取り"}))
        For Each r In rows
            sb.AppendLine(CsvParser.JoinRow({
                r.Key, r.Count.ToString(), r.GrossTotal.ToString(), r.BoostTotal.ToString(),
                r.FeeTotal.ToString(), r.RefundTotal.ToString(), r.NetTotal.ToString()}))
        Next
        Return sb.ToString()
    End Function

    Public Function MonthlyCsv(sales As IEnumerable(Of SaleRecord)) As String
        Return SummaryCsv(Aggregator.MonthlySummary(sales), "年月")
    End Function

    Public Function ProductCsv(sales As IEnumerable(Of SaleRecord)) As String
        Return SummaryCsv(Aggregator.ProductSummary(sales), "商品名")
    End Function
End Module

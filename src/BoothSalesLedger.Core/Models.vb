''' <summary>売上1件分。金額はすべて円(整数)。</summary>
Public Class SaleRecord
    Public Property OrderId As String = ""
    Public Property OrderDate As DateTime
    Public Property ProductName As String = ""
    ''' <summary>商品金額(BOOSTを含まない)。</summary>
    Public Property Amount As Long
    Public Property Quantity As Integer = 1
    ''' <summary>BOOST(応援)金額。商品金額とは別に加算する。</summary>
    Public Property BoostAmount As Long
    ''' <summary>CSVに実額の手数料列があった場合の値。無ければ Nothing で計算式を使う。</summary>
    Public Property ActualFee As Long?
    Public Property RefundAmount As Long
    Public Property Status As String = ""

    ''' <summary>売上合計 = 商品金額 + BOOST。</summary>
    Public ReadOnly Property GrossTotal As Long
        Get
            Return Amount + BoostAmount
        End Get
    End Property

    ''' <summary>手数料。実額があれば実額、無ければ 5.6%+45円 の計算値。</summary>
    Public ReadOnly Property Fee As Long
        Get
            If ActualFee.HasValue Then Return ActualFee.Value
            Return FeeCalculator.Calculate(GrossTotal)
        End Get
    End Property

    ''' <summary>手取り = 売上合計 - 手数料 - 返金額。</summary>
    Public ReadOnly Property Net As Long
        Get
            Return GrossTotal - Fee - RefundAmount
        End Get
    End Property
End Class

''' <summary>月別・商品別などで共通の集計行。</summary>
Public Class SummaryRow
    Public Property Key As String = ""
    Public Property Count As Integer
    Public Property GrossTotal As Long
    Public Property BoostTotal As Long
    Public Property FeeTotal As Long
    Public Property RefundTotal As Long
    Public Property NetTotal As Long

    Public Sub AddSale(sale As SaleRecord)
        Count += 1
        GrossTotal += sale.GrossTotal
        BoostTotal += sale.BoostAmount
        FeeTotal += sale.Fee
        RefundTotal += sale.RefundAmount
        NetTotal += sale.Net
    End Sub
End Class

''' <summary>副業20万円ラインの判定結果(無料版は経費を差し引かない目安)。</summary>
Public Class IncomeLineResult
    Public Property Year As Integer
    Public Property NetSales As Long
    ''' <summary>所得見込み。無料版では手取りそのまま(経費は差し引かない)。</summary>
    Public Property EstimatedIncome As Long
    Public Const LineAmount As Long = 200000
    Public ReadOnly Property RemainingToLine As Long
        Get
            Return LineAmount - EstimatedIncome
        End Get
    End Property
    Public ReadOnly Property IsOverLine As Boolean
        Get
            Return EstimatedIncome > LineAmount
        End Get
    End Property
    ''' <summary>ラインに対する到達率(0.0-)。表示用。</summary>
    Public ReadOnly Property Ratio As Double
        Get
            If LineAmount = 0 Then Return 0
            Return EstimatedIncome / CDbl(LineAmount)
        End Get
    End Property
End Class

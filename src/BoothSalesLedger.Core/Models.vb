''' <summary>売上1件分。金額はすべて円(整数)。</summary>
Public Class SaleRecord
    Public Property OrderId As String = ""
    Public Property OrderDate As DateTime
    Public Property ProductName As String = ""
    ''' <summary>商品金額(BOOSTと送料を含まない)。</summary>
    Public Property Amount As Long
    Public Property Quantity As Integer = 1
    ''' <summary>BOOST(応援)金額。商品金額とは別に加算する。</summary>
    Public Property BoostAmount As Long
    ''' <summary>自宅発送の送料など、売上に含める送料。注文単位の場合は先頭行だけに入る。</summary>
    Public Property ShippingAmount As Long
    ''' <summary>販路列があるCSVの販路名。列が無ければ BOOTH。</summary>
    Public Property Channel As String = "BOOTH"
    ''' <summary>CSVに実額の手数料列があった場合の値。無ければ Nothing で計算式を使う。</summary>
    Public Property ActualFee As Long?
    Public Property RefundAmount As Long
    ''' <summary>公認販売手数料や製造・配送費など、サービス利用料以外の控除。</summary>
    Public Property OtherDeductions As Long
    ''' <summary>CSVの受取金額(注文単位)。無ければ Nothing。</summary>
    Public Property ActualReceipt As Long?
    Public Property Status As String = ""

    ''' <summary>売上合計 = 商品金額 + BOOST + 売上に含める送料。</summary>
    Public ReadOnly Property GrossTotal As Long
        Get
            Return Amount + BoostAmount + ShippingAmount
        End Get
    End Property

    ''' <summary>
    ''' 手数料。実額があれば絶対値(BOOTH実CSVでは負数で出力される)、
    ''' 無ければ注文日時時点の料率による計算値。
    ''' </summary>
    Public ReadOnly Property Fee As Long
        Get
            If ActualFee.HasValue Then Return Math.Abs(ActualFee.Value)
            Return FeeCalculator.Calculate(GrossTotal, OrderDate)
        End Get
    End Property

    ''' <summary>手数料とその他控除の合計。集計表の「手数料」に表示する。</summary>
    Public ReadOnly Property TotalDeductions As Long
        Get
            Return Fee + OtherDeductions
        End Get
    End Property

    ''' <summary>手取り = 売上合計 - 手数料 - その他控除 - 返金額。</summary>
    Public ReadOnly Property Net As Long
        Get
            Return GrossTotal - TotalDeductions - RefundAmount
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
        FeeTotal += sale.TotalDeductions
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

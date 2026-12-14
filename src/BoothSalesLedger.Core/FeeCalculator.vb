''' <summary>
''' BOOTHの手数料計算: 売上合計の5.6% + 45円。
''' 割合部分の1円未満は切り捨てとして扱う(明細に実額列がある場合は実額を優先する)。
''' 実際の請求額と異なる場合は、CSVの手数料列を取り込むことで実額に合わせられる。
''' </summary>
Public Module FeeCalculator

    Public Const FeeRate As Double = 0.056
    Public Const FixedFee As Long = 45

    Public Function Calculate(grossTotal As Long) As Long
        If grossTotal <= 0 Then Return 0
        Dim percentPart = CLng(Math.Floor(grossTotal * FeeRate))
        Return percentPart + FixedFee
    End Function
End Module

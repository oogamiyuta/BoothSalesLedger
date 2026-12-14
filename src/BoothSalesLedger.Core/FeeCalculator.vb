''' <summary>
''' BOOTHのサービス利用料計算: 対象金額の5.6%(1円未満切り上げ)+固定額。
''' 固定額は2025-10-28 13:00の改定前が22円、改定後が45円。
''' CSVに実額列がある場合は実額を優先するため、これは実額が無い場合の推定に使う。
''' </summary>
Public Module FeeCalculator

    Public Const CurrentFixedFee As Long = 45
    Public Const LegacyFixedFee As Long = 22
    Public ReadOnly FixedFeeRevisionDate As New DateTime(2025, 10, 28, 13, 0, 0)

    ''' <summary>現在の固定額で計算する。</summary>
    Public Function Calculate(grossTotal As Long) As Long
        Return Calculate(grossTotal, DateTime.MaxValue)
    End Function

    ''' <summary>注文日時時点の固定額で計算する。</summary>
    Public Function Calculate(grossTotal As Long, orderDate As DateTime) As Long
        If grossTotal <= 0 Then Return 0
        ' 5.6% = 56/1000。浮動小数点の誤差を避けて整数演算で切り上げる。
        Dim percentPart = (grossTotal * 56 + 999) \ 1000
        Dim fixedFee = If(orderDate < FixedFeeRevisionDate,
                          LegacyFixedFee, CurrentFixedFee)
        Return percentPart + fixedFee
    End Function
End Module

''' <summary>
''' BOOTH CSVの列名マッピング。
''' 正確な列名が仕様として保証されていないため、候補名リストによる自動判定を基本とし、
''' 判定できない必須列は手動対応付け(ColumnMapping の上書き)で吸収する。
''' </summary>
Public Class ColumnMapping
    ' 各項目に対応する列インデックス。-1 は未対応。
    Public Property OrderIdIndex As Integer = -1
    Public Property DateIndex As Integer = -1
    Public Property ProductIndex As Integer = -1
    Public Property AmountIndex As Integer = -1
    Public Property QuantityIndex As Integer = -1
    Public Property FeeIndex As Integer = -1
    Public Property BoostIndex As Integer = -1
    Public Property RefundIndex As Integer = -1
    Public Property StatusIndex As Integer = -1
    Public Property ShippingIndex As Integer = -1
    Public Property ReceiptIndex As Integer = -1
    Public Property ChannelIndex As Integer = -1

    ''' <summary>必須列(日付・金額)が揃っているか。</summary>
    Public ReadOnly Property HasRequired As Boolean
        Get
            Return DateIndex >= 0 AndAlso AmountIndex >= 0
        End Get
    End Property

    Public Function MissingRequiredNames() As List(Of String)
        Dim missing As New List(Of String)
        If DateIndex < 0 Then missing.Add("注文日時")
        If AmountIndex < 0 Then missing.Add("金額")
        Return missing
    End Function
End Class

Public Module ColumnMapper

    ' 項目ごとの候補列名(小文字化・空白除去して比較する)
    Private ReadOnly Candidates As New Dictionary(Of String, String()) From {
        {"orderid", {"注文番号", "注文id", "注文no", "orderid", "order_id", "注文コード"}},
        {"date", {"注文日時", "注文日", "購入日時", "購入日", "売上日時", "取引日時", "決済日時", "日付", "date", "ordered_at", "created_at"}},
        {"product", {"商品名", "商品", "アイテム名", "品名", "product", "product_name", "item_name"}},
        {"amount", {"金額", "売上金額", "合計金額", "販売価格", "価格", "小計", "amount", "total", "price", "売上"}},
        {"quantity", {"数量", "個数", "quantity", "qty"}},
        {"fee", {"サービス利用料・倉庫発送手数料", "手数料", "決済手数料", "サービス利用料", "販売手数料", "倉庫発送手数料", "fee", "commission"}},
        {"boost", {"boost", "ブースト", "boost金額", "応援金額", "応援"}},
        {"refund", {"返金額", "返金", "refund", "refund_amount"}},
        {"status", {"注文状況", "ステータス", "状態", "注文ステータス", "status"}},
        {"shipping", {"送料（自宅）", "送料(自宅)", "自宅送料", "shipping_home"}},
        {"receipt", {"受取金額", "receipt", "net_amount"}},
        {"channel", {"販路", "ショップ名", "店舗名", "channel", "shop_name"}}
    }

    Private Function Normalize(header As String) As String
        If header Is Nothing Then Return ""
        Return header.Trim().Replace(" ", "").Replace("　", "").ToLowerInvariant()
    End Function

    ''' <summary>ヘッダー行から自動判定する。同じ列を複数項目に割り当てない。</summary>
    Public Function AutoDetect(headers As String()) As ColumnMapping
        Dim mapping As New ColumnMapping()
        Dim used As New HashSet(Of Integer)
        Dim normalized = headers.Select(Function(h) Normalize(h)).ToArray()

        ' 必須列を先に確定させるため、優先順に判定する
        Dim order = {"date", "amount", "product", "orderid", "quantity", "fee", "boost", "refund", "status", "shipping", "receipt", "channel"}
        For Each key In order
            Dim idx = FindColumn(normalized, Candidates(key), used)
            If idx >= 0 Then used.Add(idx)
            Select Case key
                Case "orderid" : mapping.OrderIdIndex = idx
                Case "date" : mapping.DateIndex = idx
                Case "product" : mapping.ProductIndex = idx
                Case "amount" : mapping.AmountIndex = idx
                Case "quantity" : mapping.QuantityIndex = idx
                Case "fee" : mapping.FeeIndex = idx
                Case "boost" : mapping.BoostIndex = idx
                Case "refund" : mapping.RefundIndex = idx
                Case "status" : mapping.StatusIndex = idx
                Case "shipping" : mapping.ShippingIndex = idx
                Case "receipt" : mapping.ReceiptIndex = idx
                Case "channel" : mapping.ChannelIndex = idx
            End Select
        Next
        Return mapping
    End Function

    Private Function FindColumn(normalizedHeaders As String(), candidates As String(),
                                used As HashSet(Of Integer)) As Integer
        ' 完全一致を優先
        For Each cand In candidates
            Dim c = Normalize(cand)
            For i = 0 To normalizedHeaders.Length - 1
                If Not used.Contains(i) AndAlso normalizedHeaders(i) = c Then Return i
            Next
        Next
        ' 次に部分一致(候補を含む列名)。ただし短すぎる候補は誤判定しやすいので除く
        For Each cand In candidates
            Dim c = Normalize(cand)
            If c.Length < 2 Then Continue For
            For i = 0 To normalizedHeaders.Length - 1
                If Not used.Contains(i) AndAlso normalizedHeaders(i).Contains(c) Then Return i
            Next
        Next
        Return -1
    End Function
End Module

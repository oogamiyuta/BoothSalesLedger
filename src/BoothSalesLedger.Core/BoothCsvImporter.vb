Imports System.Globalization
Imports System.IO

''' <summary>取り込めなかった行のプレビュー用情報(行番号・理由・元の行)。</summary>
Public Class ImportRowError
    ''' <summary>エラー行の出典ファイル名(複数CSV取込時の特定用)。</summary>
    Public Property SourceName As String = ""
    Public Property RowNumber As Integer
    Public Property Reason As String = ""
    Public Property RawText As String = ""
End Class

Public Class ImportResult
    Public Property Sales As New List(Of SaleRecord)
    Public Property Warnings As New List(Of String)
    ''' <summary>エラー行プレビュー(decision111)。Warningsと対応する構造化情報。</summary>
    Public Property ErrorRows As New List(Of ImportRowError)
    Public Property Headers As String() = Array.Empty(Of String)()
    Public Property Mapping As ColumnMapping
    Public Property SkippedRows As Integer
    Public Property DuplicateRows As Integer
End Class

''' <summary>
''' BOOTHの売上/注文CSVを取り込む。完全ローカル動作(通信なし)。
''' 列名は ColumnMapper の自動判定+手動上書きで吸収する。
''' BOOTH売上管理CSVでは、1注文で複数バリエーションが買われると同じ注文番号が
''' 複数行になり、注文日時・送料・手数料・受取金額などの注文単位の値は
''' 先頭行だけに入る。そのため2行目以降は注文番号で日時と注文状況を引き継ぎ、
''' 注文単位の金額は先頭行だけに計上する。
''' </summary>
Public Module BoothCsvImporter

    Private Class OrderContext
        Public Property OrderDate As DateTime
        Public Property HasDate As Boolean
        Public Property Status As String = ""
        Public Property Channel As String = "BOOTH"
        Public Property SeenRows As Integer
    End Class

    ' サービス利用料以外の控除として扱うBOOTH実CSVの列。
    Private ReadOnly OtherDeductionHeaders As String() = {
        "公認販売手数料", "pixivfactory製造・配送費", "pixivfactory製造配送費"
    }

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
        Dim otherDeductionIndexes = FindOtherDeductionIndexes(result.Headers, m)
        Dim contexts As New Dictionary(Of String, OrderContext)(StringComparer.Ordinal)

        For r = 1 To rows.Count - 1
            Dim row = rows(r)
            If row.All(Function(f) String.IsNullOrWhiteSpace(f)) Then Continue For

            Dim orderId = GetField(row, m.OrderIdIndex).Trim()
            Dim context As OrderContext = Nothing
            Dim isContinuation As Boolean = False
            If orderId <> "" Then
                If contexts.TryGetValue(orderId, context) Then
                    isContinuation = context.SeenRows > 0
                Else
                    context = New OrderContext()
                    contexts(orderId) = context
                End If
            End If

            Dim dateText = GetField(row, m.DateIndex)
            Dim orderDate As DateTime
            If TryParseDate(dateText, orderDate) Then
                If context IsNot Nothing Then
                    context.OrderDate = orderDate
                    context.HasDate = True
                End If
            ElseIf context IsNot Nothing AndAlso context.HasDate Then
                ' 注文単位の日時が先頭行だけにある複数行注文の2行目以降。
                orderDate = context.OrderDate
            Else
                result.SkippedRows += 1
                result.Warnings.Add($"{r + 1}行目: 日付を読み取れませんでした({dateText})。")
                result.ErrorRows.Add(New ImportRowError With {
                    .RowNumber = r + 1,
                    .Reason = $"日付を読み取れませんでした({dateText})",
                    .RawText = CsvParser.JoinRow(row)})
                Continue For
            End If

            Dim amount As Long
            If Not TryParseAmount(GetField(row, m.AmountIndex), amount) Then
                result.SkippedRows += 1
                result.Warnings.Add($"{r + 1}行目: 金額を読み取れませんでした({GetField(row, m.AmountIndex)})。")
                result.ErrorRows.Add(New ImportRowError With {
                    .RowNumber = r + 1,
                    .Reason = $"金額を読み取れませんでした({GetField(row, m.AmountIndex)})",
                    .RawText = CsvParser.JoinRow(row)})
                Continue For
            End If

            Dim status = GetField(row, m.StatusIndex).Trim()
            If status = "" AndAlso context IsNot Nothing Then status = context.Status
            If context IsNot Nothing AndAlso status <> "" Then context.Status = status

            Dim channel = GetField(row, m.ChannelIndex).Trim()
            If channel = "" AndAlso context IsNot Nothing Then channel = context.Channel
            If channel = "" Then channel = "BOOTH"
            If context IsNot Nothing Then context.Channel = channel

            Dim sale As New SaleRecord With {
                .OrderId = orderId,
                .OrderDate = orderDate,
                .ProductName = If(String.IsNullOrWhiteSpace(GetField(row, m.ProductIndex)),
                                  "(商品名なし)", GetField(row, m.ProductIndex).Trim()),
                .Amount = amount,
                .Channel = channel,
                .Status = status
            }

            Dim qty As Integer
            If TryParseQuantity(GetField(row, m.QuantityIndex), qty) Then sale.Quantity = qty

            Dim boost As Long
            If TryParseAmount(GetField(row, m.BoostIndex), boost) Then sale.BoostAmount = boost

            ' 送料・手数料・受取金額・その他控除は注文単位の値なので、
            ' 同じ注文の2行目以降では空欄を推定計算で埋めず、0として扱う。
            Dim shipping As Long
            If TryParseAmount(GetField(row, m.ShippingIndex), shipping) Then
                sale.ShippingAmount = shipping
            End If

            Dim fee As Long
            If m.FeeIndex >= 0 AndAlso TryParseAmount(GetField(row, m.FeeIndex), fee) Then
                ' BOOTH実CSVの手数料は負数で出力される。
                sale.ActualFee = Math.Abs(fee)
            ElseIf isContinuation AndAlso m.FeeIndex >= 0 Then
                sale.ActualFee = 0
            End If

            For Each idx In otherDeductionIndexes
                Dim deduction As Long
                If TryParseAmount(GetField(row, idx), deduction) Then
                    sale.OtherDeductions += Math.Abs(deduction)
                End If
            Next

            Dim receipt As Long
            If TryParseAmount(GetField(row, m.ReceiptIndex), receipt) Then
                sale.ActualReceipt = receipt
            End If

            Dim refund As Long
            If TryParseAmount(GetField(row, m.RefundIndex), refund) AndAlso refund <> 0 Then
                sale.RefundAmount = Math.Abs(refund)
            ElseIf sale.Status.Contains("返金") OrElse sale.Status.Contains("キャンセル") Then
                ' ステータスが返金/キャンセルで返金額列が無い場合は全額返金として扱う。
                ' 返金時に手数料が戻るかは実データ未確認のため、手数料は控除したままにする。
                sale.RefundAmount = sale.GrossTotal
            End If

            result.Sales.Add(sale)
            If context IsNot Nothing Then context.SeenRows += 1
        Next

        ReconcileReceipts(result.Sales)
        Return result
    End Function

    Public Function ImportFile(path As String,
                               Optional manualMapping As ColumnMapping = Nothing) As ImportResult
        Dim result = ImportText(CsvParser.ReadFileText(path), manualMapping)
        For Each errRow In result.ErrorRows
            errRow.SourceName = IO.Path.GetFileName(path)
        Next
        Return result
    End Function

    ''' <summary>
    ''' 月別に分かれた複数CSVを取り込み、同じ明細の重複を除いて1つの結果にまとめる。
    ''' BOOTH売上管理CSVは1回の発行が最大31日分のため、年次集計にはこの経路を使う。
    ''' </summary>
    Public Function ImportFiles(paths As IEnumerable(Of String)) As ImportResult
        Dim merged As New ImportResult With {.Mapping = New ColumnMapping()}
        For Each path In paths
            Dim one = ImportFile(path)
            merged.Warnings.AddRange(one.Warnings)
            merged.ErrorRows.AddRange(one.ErrorRows)
            merged.SkippedRows += one.SkippedRows
            merged.DuplicateRows += MergeSales(merged.Sales, one.Sales)
            If merged.Headers.Length = 0 Then merged.Headers = one.Headers
            If one.Mapping IsNot Nothing AndAlso one.Mapping.HasRequired Then
                merged.Mapping = one.Mapping
            End If
        Next
        Return merged
    End Function

    ''' <summary>
    ''' 既存明細へ追加し、重複として除いた件数を返す(decision94: 冪等な取込)。
    ''' 同一内容の明細が複数ある正当なケース(1注文に同額・同商品が複数行など)を
    ''' 潰さないよう、キーごとの件数(多重集合)で照合する。既存に2件ある明細を
    ''' 再取込しても2件とも重複として除き、3件目が来れば新規として1件だけ追加する。
    ''' 期間が重なるCSVを何度取り込んでも二重計上しない。
    ''' 重複と判定した明細については、後から取り込んだCSVにだけある
    ''' 手数料実額・受取金額・送料・BOOSTなどの付加情報を既存明細へ補完する。
    ''' </summary>
    Public Function MergeSales(existing As List(Of SaleRecord),
                               incoming As IEnumerable(Of SaleRecord)) As Integer
        Dim unmatched As New Dictionary(Of String, Queue(Of SaleRecord))(StringComparer.Ordinal)
        For Each sale In existing
            Dim key = SaleKey(sale)
            Dim queue As Queue(Of SaleRecord) = Nothing
            If Not unmatched.TryGetValue(key, queue) Then
                queue = New Queue(Of SaleRecord)()
                unmatched(key) = queue
            End If
            queue.Enqueue(sale)
        Next

        Dim duplicates As Integer = 0
        For Each sale In incoming
            Dim key = SaleKey(sale)
            Dim queue As Queue(Of SaleRecord) = Nothing
            If unmatched.TryGetValue(key, queue) AndAlso queue.Count > 0 Then
                EnrichSale(queue.Dequeue(), sale)
                duplicates += 1
                Continue For
            End If
            existing.Add(sale)
        Next
        Return duplicates
    End Function

    ''' <summary>重複明細の付加情報を、値がある側で補完する(上書きはしない)。</summary>
    Private Sub EnrichSale(target As SaleRecord, source As SaleRecord)
        If target.BoostAmount = 0 AndAlso source.BoostAmount <> 0 Then
            target.BoostAmount = source.BoostAmount
        End If
        If target.ShippingAmount = 0 AndAlso source.ShippingAmount <> 0 Then
            target.ShippingAmount = source.ShippingAmount
        End If
        If Not target.ActualFee.HasValue AndAlso source.ActualFee.HasValue Then
            target.ActualFee = source.ActualFee
        End If
        If target.OtherDeductions = 0 AndAlso source.OtherDeductions <> 0 Then
            target.OtherDeductions = source.OtherDeductions
        End If
        If Not target.ActualReceipt.HasValue AndAlso source.ActualReceipt.HasValue Then
            target.ActualReceipt = source.ActualReceipt
        End If
    End Sub

    ''' <summary>
    ''' 明細の同一性キー。注文番号が無いCSVでも期間重なりの再取込を
    ''' 二重計上しないよう項目からキーを作る(注文番号は空文字として含む)。
    ''' BOOST・送料・手数料実額・その他控除・受取金額は、列の有無が違う
    ''' CSV同士でも同一明細として扱えるようキーに含めない(任意の付加情報)。
    ''' 項目境界が曖昧にならないよう長さ付きで符号化する。
    ''' </summary>
    Private Function SaleKey(sale As SaleRecord) As String
        Dim fields = {
            If(sale.OrderId, "").Trim(),
            sale.OrderDate.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            If(sale.ProductName, "").Trim(),
            sale.Amount.ToString(CultureInfo.InvariantCulture),
            sale.Quantity.ToString(CultureInfo.InvariantCulture),
            sale.RefundAmount.ToString(CultureInfo.InvariantCulture),
            If(sale.Status, "").Trim(),
            If(sale.Channel, "").Trim()}
        Return String.Join("|", fields.Select(
            Function(f) f.Length.ToString(CultureInfo.InvariantCulture) & ":" & f))
    End Function

    Private Function FindOtherDeductionIndexes(headers As String(),
                                               mapping As ColumnMapping) As List(Of Integer)
        Dim indexes As New List(Of Integer)
        For i = 0 To headers.Length - 1
            If i = mapping.FeeIndex Then Continue For
            Dim normalized = If(headers(i), "").Trim().
                Replace(" ", "").Replace("　", "").ToLowerInvariant()
            If OtherDeductionHeaders.Contains(normalized) Then indexes.Add(i)
        Next
        Return indexes
    End Function

    ''' <summary>
    ''' 受取金額がある注文は、明細から計算した手取りとの差額をその他控除へ寄せて
    ''' 受取金額と一致させる。匿名配送の差額など、列として拾い切れない控除を吸収する。
    ''' 返金・キャンセル注文は受取金額の意味が通常注文と異なる可能性があるため対象外。
    ''' </summary>
    Private Sub ReconcileReceipts(sales As List(Of SaleRecord))
        Dim groups = sales.
            Where(Function(s) s.OrderId <> "").
            GroupBy(Function(s) s.OrderId)
        For Each group In groups
            Dim receiptSale = group.FirstOrDefault(Function(s) s.ActualReceipt.HasValue)
            If receiptSale Is Nothing Then Continue For
            If group.Any(Function(s) s.RefundAmount <> 0 OrElse
                                     s.Status.Contains("返金") OrElse
                                     s.Status.Contains("キャンセル")) Then Continue For
            Dim difference = group.Sum(Function(s) s.Net) - receiptSale.ActualReceipt.Value
            If difference <> 0 Then receiptSale.OtherDeductions += difference
        Next

        ' 注文番号が無い単独行でも、受取金額があれば同じ調整を行う。
        For Each sale In sales.Where(Function(s) s.OrderId = "" AndAlso
                                                 s.ActualReceipt.HasValue AndAlso
                                                 s.RefundAmount = 0 AndAlso
                                                 Not s.Status.Contains("返金") AndAlso
                                                 Not s.Status.Contains("キャンセル"))
            Dim difference = sale.Net - sale.ActualReceipt.Value
            If difference <> 0 Then sale.OtherDeductions += difference
        Next
    End Sub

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

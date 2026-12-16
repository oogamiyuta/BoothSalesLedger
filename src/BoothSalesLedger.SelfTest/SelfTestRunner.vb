Imports System.IO
Imports System.Text

''' <summary>自動検証の結果記録(無料版・有料版で共通)。</summary>
Public Class SelfTestHarness

    Public Class Result
        Public Name As String
        Public Passed As Boolean
        Public Detail As String
    End Class

    Public ReadOnly Results As New List(Of Result)

    Public Sub Record(name As String, passed As Boolean, detail As String)
        Results.Add(New Result With {.Name = name, .Passed = passed, .Detail = detail})
    End Sub

    Public Sub Check(name As String, actual As Object, expected As Object)
        Dim ok = Object.Equals(actual, expected)
        Record(name, ok, $"期待={expected} 実際={actual}")
    End Sub

    Public Sub CheckTrue(name As String, condition As Boolean, detail As String)
        Record(name, condition, detail)
    End Sub
End Class

''' <summary>
''' 自動検証(--selftest)。期待値との一致まで機械判定する。
''' 全合格なら終了コード0、1件でも不合格なら1。実データは使わず合成データのみ。
''' 無料版は無料範囲のみを検証し、有料版は extraChecks で有料範囲を追加する。
''' </summary>
Public Module SelfTestRunner

    Public Const SampleCsv As String =
"注文番号,注文日時,商品名,金額,数量,BOOST,手数料,返金額,ステータス" & vbLf &
"A001,2026/01/05 10:00,サンプル商品A,1000,1,0,,0,完了" & vbLf &
"A002,2026/01/20 12:00,サンプル商品B,500,1,100,,0,完了" & vbLf &
"A003,2026/02/03 09:00,サンプル商品A,1000,1,0,101,0,完了" & vbLf &
"A004,2026/02/10 15:00,サンプル商品C,2000,1,0,,2000,返金" & vbLf &
"A005,2025/12/25 20:00,サンプル商品B,500,1,0,,0,完了" & vbLf

    Public Function Run(outputDir As String,
                        Optional extraChecks As Action(Of SelfTestHarness, String) = Nothing,
                        Optional editionLabel As String = "無料版") As Integer
        Dim fullOutputDir = Path.GetFullPath(outputDir)
        Directory.CreateDirectory(fullOutputDir)
        Dim harness As New SelfTestHarness()

        Try
            TestFeeCalculator(harness)
            TestCsvParser(harness)
            TestAmountAndDateParsing(harness)
            TestColumnMapping(harness)
            TestImportAndAggregation(harness)
            TestRefundByStatus(harness)
            TestBoothRealCsvFormat(harness)
            TestMergeSales(harness)
            TestIdempotentImport(harness)
            TestMappingPreviewAndErrorRows(harness)
            TestInvalidRows(harness)
            TestIncomeLine(harness)
            WriteSampleOutputs(harness, fullOutputDir)
            If extraChecks IsNot Nothing Then extraChecks(harness, fullOutputDir)
        Catch ex As Exception
            harness.Record("selftest全体の実行", False,
                           $"予期しない例外: {ex.GetType().Name}: {ex.Message}")
        End Try

        Dim passed = harness.Results.Where(Function(r) r.Passed).Count()
        Dim failed = harness.Results.Count - passed
        Dim sb As New StringBuilder()
        sb.AppendLine($"BOOTH売上台帳 selftest({editionLabel}) {DateTime.Now:yyyy-MM-dd HH:mm:ss}")
        sb.AppendLine($"出力先: {fullOutputDir}")
        sb.AppendLine(New String("-"c, 60))
        For Each r In harness.Results
            sb.AppendLine($"{If(r.Passed, "[OK]", "[NG]")} {r.Name} - {r.Detail}")
        Next
        sb.AppendLine(New String("-"c, 60))
        sb.AppendLine($"合格 {passed} / {harness.Results.Count} 件(不合格 {failed} 件)")
        Dim log = sb.ToString()
        File.WriteAllText(Path.Combine(fullOutputDir, "selftest.log"), log, New UTF8Encoding(False))
        Console.WriteLine(log)
        Return If(failed = 0, 0, 1)
    End Function

    Private Sub TestFeeCalculator(h As SelfTestHarness)
        h.Check("手数料 1000円", FeeCalculator.Calculate(1000), 101L)   ' 56+45
        h.Check("手数料 500円", FeeCalculator.Calculate(500), 73L)     ' 28+45
        h.Check("手数料 600円(BOOST込み)", FeeCalculator.Calculate(600), 79L) ' 切り上げ34+45
        h.Check("手数料 2000円", FeeCalculator.Calculate(2000), 157L)  ' 112+45
        h.Check("手数料 1円", FeeCalculator.Calculate(1), 46L) ' 切り上げ1+45
        h.Check("手数料 0円", FeeCalculator.Calculate(0), 0L)
        h.Check("手数料 負数", FeeCalculator.Calculate(-100), 0L)
        h.Check("手数料 10000円", FeeCalculator.Calculate(10000), 605L) ' 560+45
    End Sub

    Private Sub TestCsvParser(h As SelfTestHarness)
        Dim rows = CsvParser.Parse("a,b,c" & vbLf & """x,y"",""q""""z"",w" & vbLf)
        h.Check("CSV行数", rows.Count, 2)
        h.Check("CSVクォート内カンマ", rows(1)(0), "x,y")
        h.Check("CSVクォートエスケープ", rows(1)(1), "q""z")
        Dim rows2 = CsvParser.Parse("a,b" & vbCrLf & """line1" & vbLf & "line2"",2" & vbCrLf)
        h.Check("CSVクォート内改行", rows2(1)(0), "line1" & vbLf & "line2")
        h.Check("CSV空文字", CsvParser.Parse("").Count, 0)
        h.Check("CSV末尾空行除去", CsvParser.Parse("a,b" & vbLf & vbLf).Count, 1)
        h.Check("CSV書き出しエスケープ", CsvParser.JoinRow({"a,b", "c"}), """a,b"",c")
    End Sub

    Private Sub TestAmountAndDateParsing(h As SelfTestHarness)
        Dim v As Long
        h.CheckTrue("金額 1,000円", BoothCsvImporter.TryParseAmount("1,000円", v) AndAlso v = 1000, v.ToString())
        h.CheckTrue("金額 ¥500", BoothCsvImporter.TryParseAmount("¥500", v) AndAlso v = 500, v.ToString())
        h.CheckTrue("金額 -300", BoothCsvImporter.TryParseAmount("-300", v) AndAlso v = -300, v.ToString())
        h.CheckTrue("金額 (300)", BoothCsvImporter.TryParseAmount("(300)", v) AndAlso v = -300, v.ToString())
        h.CheckTrue("金額 空は失敗", Not BoothCsvImporter.TryParseAmount("", v), "")
        h.CheckTrue("金額 文字は失敗", Not BoothCsvImporter.TryParseAmount("abc", v), "")
        Dim d As DateTime
        h.CheckTrue("日付 yyyy/MM/dd HH:mm",
                    BoothCsvImporter.TryParseDate("2026/01/05 10:00", d) AndAlso
                    d = New DateTime(2026, 1, 5, 10, 0, 0), d.ToString())
        h.CheckTrue("日付 yyyy-MM-dd",
                    BoothCsvImporter.TryParseDate("2026-02-03", d) AndAlso
                    d = New DateTime(2026, 2, 3), d.ToString())
        h.CheckTrue("日付 不正は失敗", Not BoothCsvImporter.TryParseDate("not-a-date", d), "")
    End Sub

    Private Sub TestColumnMapping(h As SelfTestHarness)
        Dim m = ColumnMapper.AutoDetect({"注文番号", "注文日時", "商品名", "金額", "数量", "BOOST", "手数料", "返金額", "ステータス"})
        h.CheckTrue("列判定 必須列あり", m.HasRequired, "")
        h.Check("列判定 日付", m.DateIndex, 1)
        h.Check("列判定 金額", m.AmountIndex, 3)
        h.Check("列判定 BOOST", m.BoostIndex, 5)
        h.Check("列判定 手数料", m.FeeIndex, 6)
        h.Check("列判定 返金", m.RefundIndex, 7)

        Dim m2 = ColumnMapper.AutoDetect({"order_id", "ordered_at", "product_name", "total", "fee"})
        h.CheckTrue("列判定 英語ヘッダー", m2.HasRequired AndAlso m2.DateIndex = 1 AndAlso m2.AmountIndex = 3,
                    $"date={m2.DateIndex} amount={m2.AmountIndex}")

        Dim m3 = ColumnMapper.AutoDetect({"foo", "bar"})
        h.CheckTrue("列判定 不明ヘッダーは必須列なし", Not m3.HasRequired,
                    String.Join(",", m3.MissingRequiredNames()))

        ' 手動対応付け: 列名が未知でも手動マッピングで取り込める
        Dim manual As New ColumnMapping With {.DateIndex = 0, .ProductIndex = 1, .AmountIndex = 2}
        Dim imported = BoothCsvImporter.ImportText(
            "x,y,z" & vbLf & "2026/03/01,手動商品,800" & vbLf, manual)
        h.Check("手動対応付け 件数", imported.Sales.Count, 1)
        h.Check("手動対応付け 金額", imported.Sales(0).Amount, 800L)
        h.Check("手動対応付け 手数料計算", imported.Sales(0).Fee, 90L) ' 切り上げ45+45
    End Sub

    Private Sub TestImportAndAggregation(h As SelfTestHarness)
        Dim imported = BoothCsvImporter.ImportText(SampleCsv)
        h.Check("取込 件数", imported.Sales.Count, 5)
        h.Check("取込 スキップ0", imported.SkippedRows, 0)
        h.Check("取込 A001手取り", imported.Sales(0).Net, 899L)
        h.Check("取込 A002売上合計(BOOST込み)", imported.Sales(1).GrossTotal, 600L)
        h.Check("取込 A002手取り", imported.Sales(1).Net, 521L)
        h.Check("取込 A003実額手数料優先", imported.Sales(2).Fee, 101L)
        h.Check("取込 A004返金手取り", imported.Sales(3).Net, -157L)

        Dim monthly = Aggregator.MonthlySummary(imported.Sales)
        h.Check("月別 行数", monthly.Count, 3)
        Dim jan = monthly.First(Function(r) r.Key = "2026-01")
        h.Check("月別 2026-01件数", jan.Count, 2)
        h.Check("月別 2026-01売上", jan.GrossTotal, 1600L)
        h.Check("月別 2026-01BOOST", jan.BoostTotal, 100L)
        h.Check("月別 2026-01手数料", jan.FeeTotal, 180L)
        h.Check("月別 2026-01手取り", jan.NetTotal, 1420L)
        Dim feb = monthly.First(Function(r) r.Key = "2026-02")
        h.Check("月別 2026-02売上", feb.GrossTotal, 3000L)
        h.Check("月別 2026-02返金", feb.RefundTotal, 2000L)
        h.Check("月別 2026-02手取り", feb.NetTotal, 742L)

        Dim products = Aggregator.ProductSummary(imported.Sales)
        Dim prodA = products.First(Function(r) r.Key = "サンプル商品A")
        h.Check("商品別 A手取り", prodA.NetTotal, 1798L)
        Dim prodB = products.First(Function(r) r.Key = "サンプル商品B")
        h.Check("商品別 B売上", prodB.GrossTotal, 1100L)
        h.Check("商品別 B手取り", prodB.NetTotal, 948L)
        Dim prodC = products.First(Function(r) r.Key = "サンプル商品C")
        h.Check("商品別 C手取り", prodC.NetTotal, -157L)
        h.Check("商品別 手取り降順先頭", products(0).Key, "サンプル商品A")

        Dim monthlyCsv = ExportService.MonthlyCsv(imported.Sales)
        h.CheckTrue("月別CSV書き出し 2026-01行",
                    monthlyCsv.Contains("2026-01,2,1600,100,180,0,1420"),
                    monthlyCsv.Replace(vbLf, " / "))
    End Sub

    Private Sub TestRefundByStatus(h As SelfTestHarness)
        Dim csv = "注文日時,商品名,金額,ステータス" & vbLf &
                  "2026/04/01,返金商品,1000,返金済み" & vbLf &
                  "2026/04/02,通常商品,1000,完了" & vbLf
        Dim imported = BoothCsvImporter.ImportText(csv)
        h.Check("返金ステータス 全額返金", imported.Sales(0).RefundAmount, 1000L)
        h.Check("返金ステータス 手取り", imported.Sales(0).Net, -101L)
        h.Check("通常ステータス 返金なし", imported.Sales(1).RefundAmount, 0L)
    End Sub


    Private Sub TestBoothRealCsvFormat(h As SelfTestHarness)
        ' BOOTH売上管理CSVの実列名・符号・複数行注文を合成データで再現する。
        Dim csv =
"注文番号,商品名,単価,数量,BOOST,小計,公認販売手数料,送料（自宅）,送料（倉庫）,サービス利用料・倉庫発送手数料,受取金額,注文状況,注文日時,サービス利用料,倉庫発送手数料" & vbLf &
"B001,合成商品A,200,1,0,200,0,0,0,-57,143,発送完了,2026/04/24 02:01:21,-57,0" & vbLf &
"B002,合成商品B,300,1,0,300,0,0,0,-39,261,発送完了,2024/12/19 09:09:44,-39,0" & vbLf &
"B003,合成商品C,1000,1,0,1000,0,0,0,-129,1371,発送完了,2026/05/01 10:00:00,-129,0" & vbLf &
"B003,合成商品D,500,1,0,500,0,,,,,,," & vbLf &
"B004,合成商品E,1000,1,0,1000,0,250,0,-115,1135,発送完了,2026/05/02 10:00:00,-115,0" & vbLf
        Dim imported = BoothCsvImporter.ImportText(csv)
        h.Check("実CSV形式 件数", imported.Sales.Count, 5)
        h.Check("実CSV形式 スキップ0", imported.SkippedRows, 0)
        h.Check("実CSV形式 列判定 金額は小計", imported.Mapping.AmountIndex, 5)
        h.Check("実CSV形式 列判定 手数料は合算列", imported.Mapping.FeeIndex, 9)
        h.Check("実CSV形式 列判定 注文状況", imported.Mapping.StatusIndex, 11)
        h.Check("実CSV形式 列判定 送料(自宅)", imported.Mapping.ShippingIndex, 7)
        h.Check("実CSV形式 負数手数料の絶対値", imported.Sales(0).Fee, 57L)
        h.Check("実CSV形式 受取金額と手取り一致", imported.Sales(0).Net, 143L)
        h.Check("実CSV形式 旧固定額期の手取り", imported.Sales(1).Net, 261L)
        h.Check("実CSV形式 複数行注文の日時引継ぎ",
                imported.Sales(3).OrderDate, New DateTime(2026, 5, 1, 10, 0, 0))
        h.Check("実CSV形式 複数行注文の状況引継ぎ", imported.Sales(3).Status, "発送完了")
        h.Check("実CSV形式 複数行注文の手数料二重計上なし",
                imported.Sales(2).Fee + imported.Sales(3).Fee, 129L)
        h.Check("実CSV形式 複数行注文の手取り合計",
                imported.Sales(2).Net + imported.Sales(3).Net, 1371L)
        h.Check("実CSV形式 自宅送料込み売上", imported.Sales(4).GrossTotal, 1250L)
        h.Check("実CSV形式 自宅送料込み手取り", imported.Sales(4).Net, 1135L)

        Dim monthly = Aggregator.MonthlySummary(imported.Sales)
        Dim apr = monthly.First(Function(r) r.Key = "2026-04")
        h.Check("実CSV形式 月別2026-04手取り", apr.NetTotal, 143L)
        Dim may = monthly.First(Function(r) r.Key = "2026-05")
        h.Check("実CSV形式 月別2026-05件数", may.Count, 3)
        h.Check("実CSV形式 月別2026-05手取り", may.NetTotal, 2506L)

        ' 実額列が無い場合の推定も、改定前後と切り上げを再現する。
        h.Check("手数料推定 改定前300円",
                FeeCalculator.Calculate(300, New DateTime(2024, 12, 19)), 39L)
        h.Check("手数料推定 改定後200円",
                FeeCalculator.Calculate(200, New DateTime(2026, 4, 24)), 57L)
    End Sub

    Private Sub TestMergeSales(h As SelfTestHarness)
        Dim first = BoothCsvImporter.ImportText(SampleCsv)
        Dim second = BoothCsvImporter.ImportText(SampleCsv)
        Dim merged As New List(Of SaleRecord)(first.Sales)
        Dim duplicates = BoothCsvImporter.MergeSales(merged, second.Sales)
        h.Check("複数CSV 重複明細を除外", duplicates, 5)
        h.Check("複数CSV 重複追加後の件数", merged.Count, 5)
    End Sub

    Private Sub TestIdempotentImport(h As SelfTestHarness)
        ' decision94: 期間が重なるCSVを再取込しても二重計上しない
        Dim jan = BoothCsvImporter.ImportText(
            "注文番号,注文日時,商品名,金額" & vbLf &
            "C001,2026/01/10,商品A,1000" & vbLf &
            "C002,2026/01/20,商品B,500" & vbLf)
        Dim janFeb = BoothCsvImporter.ImportText(
            "注文番号,注文日時,商品名,金額" & vbLf &
            "C001,2026/01/10,商品A,1000" & vbLf &
            "C002,2026/01/20,商品B,500" & vbLf &
            "C003,2026/02/05,商品A,1000" & vbLf)
        Dim ledger As New List(Of SaleRecord)(jan.Sales)
        Dim dup = BoothCsvImporter.MergeSales(ledger, janFeb.Sales)
        h.Check("冪等取込 重なり分は重複", dup, 2)
        h.Check("冪等取込 新規分だけ追加", ledger.Count, 3)
        Dim dupAgain = BoothCsvImporter.MergeSales(ledger, janFeb.Sales)
        h.Check("冪等取込 再々取込も全件重複", dupAgain, 3)
        h.Check("冪等取込 件数不変", ledger.Count, 3)
        h.Check("冪等取込 手取り不変",
                Aggregator.TotalRow(ledger, "合計").NetTotal,
                899L + 427L + 899L)

        ' 同一内容が複数ある正当な明細は潰さない(多重集合照合)
        Dim twins = BoothCsvImporter.ImportText(
            "注文番号,注文日時,商品名,金額,数量" & vbLf &
            "C010,2026/03/01,同額商品,500,1" & vbLf &
            "C010,2026/03/01,同額商品,500,1" & vbLf)
        Dim twinLedger As New List(Of SaleRecord)()
        h.Check("冪等取込 同一明細2件は両方入る",
                BoothCsvImporter.MergeSales(twinLedger, twins.Sales), 0)
        h.Check("冪等取込 同一明細の件数", twinLedger.Count, 2)
        h.Check("冪等取込 同一明細の再取込は2件重複",
                BoothCsvImporter.MergeSales(twinLedger, twins.Sales), 2)
        h.Check("冪等取込 同一明細の件数不変", twinLedger.Count, 2)

        ' 注文番号が無いCSVでも重なりを二重計上しない
        Dim noId = BoothCsvImporter.ImportText(
            "注文日時,商品名,金額" & vbLf & "2026/04/01,商品X,1000" & vbLf)
        Dim noIdLedger As New List(Of SaleRecord)(noId.Sales)
        h.Check("冪等取込 注文番号なし再取込",
                BoothCsvImporter.MergeSales(noIdLedger, noId.Sales), 1)
        h.Check("冪等取込 注文番号なし件数不変", noIdLedger.Count, 1)

        ' 列構成が違うCSV(受取金額・手数料列の有無)でも同一明細として扱う
        Dim withReceipt = BoothCsvImporter.ImportText(
            "注文番号,注文日時,商品名,金額,手数料,受取金額" & vbLf &
            "C020,2026/04/02,商品Y,1000,-101,899" & vbLf)
        Dim withoutReceipt = BoothCsvImporter.ImportText(
            "注文番号,注文日時,商品名,金額" & vbLf &
            "C020,2026/04/02,商品Y,1000" & vbLf)
        Dim schemaLedger As New List(Of SaleRecord)(withReceipt.Sales)
        h.Check("冪等取込 列構成違いでも重複",
                BoothCsvImporter.MergeSales(schemaLedger, withoutReceipt.Sales), 1)
        h.Check("冪等取込 列構成違いで件数不変", schemaLedger.Count, 1)

        ' 商品名に区切り文字が含まれても別明細と衝突しない
        Dim tricky1 As New SaleRecord With {
            .OrderDate = New DateTime(2026, 4, 3), .ProductName = "A|2",
            .Amount = 5, .Quantity = 1, .BoostAmount = 0}
        Dim tricky2 As New SaleRecord With {
            .OrderDate = New DateTime(2026, 4, 3), .ProductName = "A",
            .Amount = 2, .Quantity = 5, .BoostAmount = 1}
        Dim trickyLedger As New List(Of SaleRecord) From {tricky1}
        h.Check("冪等取込 区切り文字入り商品名は別明細",
                BoothCsvImporter.MergeSales(trickyLedger, {tricky2}), 0)
        h.Check("冪等取込 区切り文字入りでも両方入る", trickyLedger.Count, 2)

        ' 疎なCSVの後に詳細なCSVを取り込むと、付加情報が補完される
        Dim sparse = BoothCsvImporter.ImportText(
            "注文番号,注文日時,商品名,金額" & vbLf &
            "C030,2026/04/04,商品Z,1000" & vbLf)
        Dim rich = BoothCsvImporter.ImportText(
            "注文番号,注文日時,商品名,金額,BOOST,送料(自宅),手数料,受取金額" & vbLf &
            "C030,2026/04/04,商品Z,1000,100,250,-120,1230" & vbLf)
        Dim enrichLedger As New List(Of SaleRecord)(sparse.Sales)
        h.Check("冪等取込 送料列ありでも重複",
                BoothCsvImporter.MergeSales(enrichLedger, rich.Sales), 1)
        h.Check("冪等取込 補完後も件数不変", enrichLedger.Count, 1)
        h.Check("冪等取込 BOOST補完", enrichLedger(0).BoostAmount, 100L)
        h.Check("冪等取込 送料補完", enrichLedger(0).ShippingAmount, 250L)
        h.Check("冪等取込 手数料実額補完", enrichLedger(0).Fee, 120L)
        h.Check("冪等取込 受取金額補完", enrichLedger(0).ActualReceipt.Value, 1230L)
    End Sub

    Private Sub TestMappingPreviewAndErrorRows(h As SelfTestHarness)
        ' decision111: 列名ベースの対応付け表示とエラー行プレビュー
        Dim csv = "注文日時,商品名,金額,送料(自宅),販路" & vbLf &
                  "2026/05/01,正常商品,1000,250,BOOTH" & vbLf &
                  "not-a-date,不正日付,1000,0,BOOTH" & vbLf &
                  "2026/05/03,不正金額,abc,0,BOOTH" & vbLf
        Dim imported = BoothCsvImporter.ImportText(csv)
        h.Check("エラー行プレビュー 正常分", imported.Sales.Count, 1)
        h.Check("エラー行プレビュー 件数", imported.ErrorRows.Count, 2)
        h.Check("エラー行プレビュー 行番号", imported.ErrorRows(0).RowNumber, 3)
        h.CheckTrue("エラー行プレビュー 理由",
                    imported.ErrorRows(0).Reason.Contains("日付"), imported.ErrorRows(0).Reason)
        h.CheckTrue("エラー行プレビュー 元の行",
                    imported.ErrorRows(1).RawText.Contains("不正金額"),
                    imported.ErrorRows(1).RawText)
        Dim describe = imported.Mapping.Describe(imported.Headers)
        h.CheckTrue("マッピング表示 送料(自宅)",
                    describe.Any(Function(r) r.Label = "送料(自宅)" AndAlso
                                             r.ColumnName.Contains("送料(自宅)")),
                    String.Join(" / ", describe.Select(Function(r) r.Label & "=" & r.ColumnName)))
        h.CheckTrue("マッピング表示 販路",
                    describe.Any(Function(r) r.Label = "販路" AndAlso
                                             r.ColumnName.Contains("販路")), "")
        Dim duplicated As New ColumnMapping With {.DateIndex = 0, .AmountIndex = 0}
        h.Check("マッピング表示 重複列を検出",
                duplicated.DuplicateColumnProblems().Count, 1)
        h.Check("マッピング表示 正常時は重複なし",
                imported.Mapping.DuplicateColumnProblems().Count, 0)
    End Sub

    Private Sub TestInvalidRows(h As SelfTestHarness)
        Dim csv = "注文日時,商品名,金額" & vbLf &
                  "not-a-date,不正日付,1000" & vbLf &
                  "2026/05/01,不正金額,abc" & vbLf &
                  "2026/05/02,正常,1000" & vbLf
        Dim imported = BoothCsvImporter.ImportText(csv)
        h.Check("不正行 正常分のみ取込", imported.Sales.Count, 1)
        h.Check("不正行 スキップ数", imported.SkippedRows, 2)
        h.CheckTrue("不正行 警告あり", imported.Warnings.Count >= 2,
                    imported.Warnings.Count.ToString())
    End Sub

    Private Sub TestIncomeLine(h As SelfTestHarness)
        ' 無料版は経費を差し引かず、手取りを所得見込みとする
        Dim imported = BoothCsvImporter.ImportText(SampleCsv)
        Dim line = Aggregator.IncomeLine(imported.Sales, 2026)
        h.Check("20万円ライン 手取り", line.NetSales, 2162L)
        h.Check("20万円ライン 所得見込み(経費なし)", line.EstimatedIncome, 2162L)
        h.CheckTrue("20万円ライン 以内", Not line.IsOverLine, "")

        ' ライン超過ケース: 手取りが20万円を超える売上
        Dim bigSales As New List(Of SaleRecord) From {
            New SaleRecord With {.OrderDate = New DateTime(2026, 6, 1),
                .ProductName = "大口商品", .Amount = 300000}
        }
        Dim bigLine = Aggregator.IncomeLine(bigSales, 2026)
        h.Check("20万円ライン 超過時手取り", bigLine.NetSales, 300000L - 16845L) ' 手数料16800+45
        h.CheckTrue("20万円ライン 超過判定", bigLine.IsOverLine, bigLine.EstimatedIncome.ToString())
        h.Check("20万円ライン 残り(超過で負)", bigLine.RemainingToLine, 200000L - 283155L)
    End Sub

    Private Sub WriteSampleOutputs(h As SelfTestHarness, outputDir As String)
        Dim imported = BoothCsvImporter.ImportText(SampleCsv)
        File.WriteAllText(Path.Combine(outputDir, "sample_monthly.csv"),
                          ExportService.MonthlyCsv(imported.Sales), New UTF8Encoding(False))
        File.WriteAllText(Path.Combine(outputDir, "sample_product.csv"),
                          ExportService.ProductCsv(imported.Sales), New UTF8Encoding(False))
        h.Record("サンプル出力書き出し", True, "sample_monthly.csv / sample_product.csv")
    End Sub
End Module

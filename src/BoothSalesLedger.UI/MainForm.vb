Imports System.Drawing
Imports System.IO
Imports System.Text
Imports System.Windows.Forms

''' <summary>
''' メイン画面(無料版の範囲: CSV取り込みと月別・商品別集計)。
''' 有料機能は IMainFormExtension 経由で別アセンブリから追加される。
''' 拡張が無い無料版では、有料版の案内タブだけを表示する。
''' </summary>
Public Class MainForm
    Inherits Form

    Private ReadOnly _extension As IMainFormExtension
    Private ReadOnly _sales As New List(Of SaleRecord)
    Private _monthlyGrid As DataGridView
    Private _productGrid As DataGridView
    Private _statusLabel As Label
    Private _incomeLabel As Label
    Private _incomeBar As ProgressBar
    Private _yearBox As NumericUpDown

    ''' <summary>取り込み済みの売上(拡張向け)。</summary>
    Public ReadOnly Property Sales As List(Of SaleRecord)
        Get
            Return _sales
        End Get
    End Property

    ''' <summary>対象年(拡張向け)。</summary>
    Public ReadOnly Property SelectedYear As Integer
        Get
            Return CInt(_yearBox.Value)
        End Get
    End Property

    Public Sub New(Optional extension As IMainFormExtension = Nothing)
        _extension = extension
        Dim edition = If(_extension Is Nothing, "無料版", _extension.EditionLabel)
        Text = $"BOOTH売上台帳 - {edition}"
        Size = New Size(980, 680)
        MinimumSize = New Size(820, 560)
        Font = New Font("Yu Gothic UI", 9.5F)
        BuildLayout()
        RefreshAll()
    End Sub

    Private Sub BuildLayout()
        Dim topPanel As New FlowLayoutPanel With {
            .Dock = DockStyle.Top, .Height = 44, .Padding = New Padding(8),
            .FlowDirection = FlowDirection.LeftToRight}
        Dim importButton As New Button With {.Text = "CSVを取り込む", .AutoSize = True}
        AddHandler importButton.Click, AddressOf OnImportClick
        Dim mappingImportButton As New Button With {
            .Text = "列対応付けして取り込む", .AutoSize = True}
        AddHandler mappingImportButton.Click,
            Sub() OnImportClick(mappingImportButton, EventArgs.Empty, True)
        Dim monthlyExportButton As New Button With {.Text = "月別CSVを書き出す", .AutoSize = True}
        AddHandler monthlyExportButton.Click, AddressOf OnMonthlyExportClick
        _yearBox = New NumericUpDown With {
            .Minimum = 2000, .Maximum = 2100, .Value = DateTime.Now.Year, .Width = 70}
        AddHandler _yearBox.ValueChanged, Sub() RefreshAll()
        Dim resetButton As New Button With {.Text = "取込をリセット", .AutoSize = True}
        AddHandler resetButton.Click, AddressOf OnResetClick
        topPanel.Controls.Add(importButton)
        topPanel.Controls.Add(mappingImportButton)
        topPanel.Controls.Add(resetButton)
        topPanel.Controls.Add(monthlyExportButton)
        topPanel.Controls.Add(New Label With {.Text = "対象年:", .AutoSize = True,
                                              .Margin = New Padding(16, 6, 2, 0)})
        topPanel.Controls.Add(_yearBox)
        Controls.Add(topPanel)

        _incomeLabel = New Label With {.Dock = DockStyle.Top, .Height = 24,
                                       .Padding = New Padding(10, 2, 0, 0)}
        _incomeBar = New ProgressBar With {.Dock = DockStyle.Top, .Height = 16,
                                           .Minimum = 0, .Maximum = 100}
        Controls.Add(_incomeBar)
        Controls.Add(_incomeLabel)

        Dim tabs As New TabControl With {.Dock = DockStyle.Fill}
        _monthlyGrid = CreateGrid()
        _productGrid = CreateGrid()
        tabs.TabPages.Add(CreateTab("月別集計", _monthlyGrid))
        tabs.TabPages.Add(CreateTab("商品別集計", _productGrid))
        If _extension Is Nothing Then
            tabs.TabPages.Add(CreateProInfoTab())
        Else
            _extension.AddTabs(Me, tabs)
        End If
        Controls.Add(tabs)
        tabs.BringToFront()

        _statusLabel = New Label With {
            .Dock = DockStyle.Bottom, .Height = 40, .Padding = New Padding(10, 2, 10, 2),
            .Text = ExportService.Disclaimer}
        Controls.Add(_statusLabel)
    End Sub

    ''' <summary>無料版での有料版案内(案内表示のみで、機能の実装は含まない)。</summary>
    Private Function CreateProInfoTab() As TabPage
        Dim text As New TextBox With {
            .Multiline = True, .ReadOnly = True, .Dock = DockStyle.Fill,
            .ScrollBars = ScrollBars.Vertical,
            .Text =
"有料版のご案内" & vbCrLf & vbCrLf &
"BOOTH売上台帳の有料版(1,480円、BOOTHで販売)では、次の機能が使えます。" & vbCrLf & vbCrLf &
"・経費入力と家事按分(按分率%指定、ローカル保存)、領収書添付" & vbCrLf &
"・複数販路の集計(販路列があるCSVに対応)、商品名の名寄せ統合集計" & vbCrLf &
"・確定申告の転記用一覧とCSV書き出し、会計ソフト向け月次/仕訳CSV(科目マッピング付き)" & vbCrLf &
"・年次比較(前年差・前年比)と販路別・月別ドリルダウン" & vbCrLf &
"・販路別・月次の入金照合(手数料差額の警告表示)" & vbCrLf & vbCrLf &
"無料版では、CSV取り込みと月別・商品別集計、月別集計CSVの書き出し、" &
"副業20万円ラインの目安表示(経費なし)が使えます。" & vbCrLf & vbCrLf &
ExportService.Disclaimer}
        Return CreateTab("有料版のご案内", text)
    End Function

    ''' <summary>タブを作る(拡張向け)。</summary>
    Public Function CreateTab(title As String, content As Control) As TabPage
        Dim page As New TabPage(title)
        content.Dock = DockStyle.Fill
        page.Controls.Add(content)
        Return page
    End Function

    ''' <summary>集計用グリッドを作る(拡張向け)。</summary>
    Public Function CreateGrid() As DataGridView
        Return New DataGridView With {
            .ReadOnly = True, .AllowUserToAddRows = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .RowHeadersVisible = False, .SelectionMode = DataGridViewSelectionMode.FullRowSelect}
    End Function

    Private Sub OnImportClick(sender As Object, e As EventArgs,
                              Optional alwaysShowMapping As Boolean = False)
        Using dialog As New OpenFileDialog With {
            .Filter = "CSVファイル (*.csv)|*.csv|すべてのファイル (*.*)|*.*",
            .Title = "BOOTHの売上/注文CSVを選んでください(月別CSVは複数選択できます)",
            .Multiselect = True}
            If dialog.ShowDialog() <> DialogResult.OK Then Return
            ImportCsvFiles(dialog.FileNames, alwaysShowMapping)
        End Using
    End Sub

    Private Sub ImportCsvFiles(paths As String(),
                               Optional alwaysShowMapping As Boolean = False)
        Try
            Dim merged As New ImportResult With {.Mapping = New ColumnMapping()}
            Dim importedFiles As Integer = 0
            Dim previewHeaders As String() = Nothing
            Dim previewMapping As ColumnMapping = Nothing
            For Each path In paths
                Dim result = BoothCsvImporter.ImportFile(path)
                If alwaysShowMapping OrElse Not result.Mapping.HasRequired Then
                    ' 自動判定できないファイルは手動対応付けを促す。
                    ' 中止した場合はそのファイルだけを飛ばし、残りは取り込む。
                    Using mappingForm As New MappingForm(result.Headers, result.Mapping)
                        If mappingForm.ShowDialog() <> DialogResult.OK Then Continue For
                        result = BoothCsvImporter.ImportFile(path, mappingForm.Mapping)
                    End Using
                End If
                merged.Warnings.AddRange(result.Warnings)
                merged.ErrorRows.AddRange(result.ErrorRows)
                merged.SkippedRows += result.SkippedRows
                merged.DuplicateRows += BoothCsvImporter.MergeSales(merged.Sales, result.Sales)
                ' プレビューでは同じファイルのヘッダーと対応付けを組で表示する
                If previewHeaders Is Nothing OrElse result.ErrorRows.Count > 0 Then
                    If previewHeaders Is Nothing OrElse
                       merged.ErrorRows.Count = result.ErrorRows.Count Then
                        previewHeaders = result.Headers
                        previewMapping = result.Mapping
                    End If
                End If
                importedFiles += 1
            Next
            If previewHeaders IsNot Nothing Then
                merged.Headers = previewHeaders
                merged.Mapping = previewMapping
            End If
            If importedFiles = 0 Then
                _statusLabel.Text = "取り込みを中止しました。"
                Return
            End If
            ' decision94: 既存明細へ冪等にマージする。期間が重なるCSVを
            ' 再取込しても重複明細は除外され、二重計上しない。
            Dim beforeCount = _sales.Count
            Dim existingDuplicates = BoothCsvImporter.MergeSales(_sales, merged.Sales)
            merged.DuplicateRows += existingDuplicates
            Dim addedCount = _sales.Count - beforeCount
            If _extension IsNot Nothing Then
                _extension.OnImported(Me, paths(0), merged)
            End If
            RefreshAll()
            Dim warn = If(merged.Warnings.Count > 0,
                          $" 警告{merged.Warnings.Count}件: {merged.Warnings(0)}", "")
            Dim dup = If(merged.DuplicateRows > 0,
                         $" 重複明細{merged.DuplicateRows}件を除外しました。", "")
            _statusLabel.Text =
                $"{importedFiles}ファイルから新規{addedCount}件を追加しました(合計{_sales.Count}件)。{dup}{warn}{vbLf}{ExportService.Disclaimer}"
            If merged.ErrorRows.Count > 0 Then
                Using preview As New ImportPreviewForm(merged)
                    preview.ShowDialog(Me)
                End Using
            End If
        Catch ex As Exception
            MessageBox.Show($"取り込みに失敗しました。{vbLf}{ex.Message}", "エラー",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub OnResetClick(sender As Object, e As EventArgs)
        If _sales.Count = 0 Then Return
        If MessageBox.Show($"取り込み済みの{_sales.Count}件をすべて消して最初から取り込み直しますか?",
                           "取込のリセット", MessageBoxButtons.OKCancel,
                           MessageBoxIcon.Question) <> DialogResult.OK Then Return
        _sales.Clear()
        If _extension IsNot Nothing Then
            _extension.OnImported(Me, "", New ImportResult())
        End If
        RefreshAll()
        _statusLabel.Text = "取り込みをリセットしました。" & vbLf & ExportService.Disclaimer
    End Sub

    Private Sub OnMonthlyExportClick(sender As Object, e As EventArgs)
        SaveTextFile("monthly.csv", ExportService.MonthlyCsv(_sales))
    End Sub

    ''' <summary>テキストをCSVとして保存する(拡張向け)。</summary>
    Public Sub SaveTextFile(defaultName As String, content As String)
        Using dialog As New SaveFileDialog With {
            .Filter = "CSVファイル (*.csv)|*.csv", .FileName = defaultName}
            If dialog.ShowDialog() <> DialogResult.OK Then Return
            ' Excelで文字化けしないようBOM付きUTF-8で書く
            File.WriteAllText(dialog.FileName, content, New UTF8Encoding(True))
            _statusLabel.Text = $"書き出しました: {dialog.FileName}"
        End Using
    End Sub

    ''' <summary>全表示を更新する(拡張向け)。</summary>
    Public Sub RefreshAll()
        FillSummaryGrid(_monthlyGrid, Aggregator.MonthlySummary(_sales), "年月")
        FillSummaryGrid(_productGrid, Aggregator.ProductSummary(_sales), "商品名")
        If _extension IsNot Nothing Then _extension.OnRefresh(Me)
        RefreshIncomeLine()
    End Sub

    ''' <summary>集計行をグリッドへ表示する(拡張向け)。合計行は取り込み済み売上全体。</summary>
    Public Sub FillSummaryGrid(grid As DataGridView, rows As List(Of SummaryRow), keyHeader As String)
        grid.Columns.Clear()
        grid.Rows.Clear()
        For Each header In {keyHeader, "件数", "売上合計", "BOOST内数", "手数料", "返金", "手取り"}
            grid.Columns.Add(header, header)
        Next
        For Each r In rows
            grid.Rows.Add(r.Key, r.Count, r.GrossTotal, r.BoostTotal,
                          r.FeeTotal, r.RefundTotal, r.NetTotal)
        Next
        Dim total = Aggregator.TotalRow(_sales, "合計")
        grid.Rows.Add(total.Key, total.Count, total.GrossTotal, total.BoostTotal,
                      total.FeeTotal, total.RefundTotal, total.NetTotal)
    End Sub

    Private Sub RefreshIncomeLine()
        Dim year = CInt(_yearBox.Value)
        Dim display As IncomeDisplay = Nothing
        If _extension IsNot Nothing Then display = _extension.GetIncomeDisplay(Me, year)
        If display Is Nothing Then
            Dim line = Aggregator.IncomeLine(_sales, year)
            display = New IncomeDisplay With {
                .LabelText =
                    $"{year}年 所得見込み {line.EstimatedIncome:N0}円" &
                    $"(手取り {line.NetSales:N0}円 / 経費は有料版で入力できます / " &
                    $"20万円ラインまで {line.RemainingToLine:N0}円" &
                    $"{If(line.IsOverLine, " / ライン超過", "")})",
                .Ratio = line.Ratio}
        End If
        _incomeLabel.Text = display.LabelText
        _incomeBar.Value = Math.Max(0, Math.Min(100, CInt(display.Ratio * 100)))
    End Sub
End Class

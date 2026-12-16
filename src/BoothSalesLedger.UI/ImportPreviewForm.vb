Imports System.Drawing
Imports System.Windows.Forms

''' <summary>
''' 取込結果のプレビュー(decision111)。
''' 列名ベースの対応付けと、取り込めなかったエラー行(行番号・理由・元の行)を表示する。
''' </summary>
Public Class ImportPreviewForm
    Inherits Form

    Public Sub New(result As ImportResult)
        Text = "取込プレビュー(列対応付けとエラー行)"
        Size = New Size(860, 560)
        MinimumSize = New Size(640, 420)
        Font = New Font("Yu Gothic UI", 9.5F)

        Dim tabs As New TabControl With {.Dock = DockStyle.Fill}

        Dim mappingGrid As New DataGridView With {
            .ReadOnly = True, .AllowUserToAddRows = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .RowHeadersVisible = False}
        mappingGrid.Columns.Add("項目", "項目")
        mappingGrid.Columns.Add("対応付けた列", "対応付けた列")
        If result.Mapping IsNot Nothing Then
            For Each row In result.Mapping.Describe(result.Headers)
                mappingGrid.Rows.Add(row.Label, row.ColumnName)
            Next
        End If
        Dim mappingPage As New TabPage("列の対応付け")
        mappingGrid.Dock = DockStyle.Fill
        mappingPage.Controls.Add(mappingGrid)
        tabs.TabPages.Add(mappingPage)

        Dim errorGrid As New DataGridView With {
            .ReadOnly = True, .AllowUserToAddRows = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .RowHeadersVisible = False}
        errorGrid.Columns.Add("ファイル", "ファイル")
        errorGrid.Columns.Add("行番号", "行番号")
        errorGrid.Columns.Add("理由", "理由")
        errorGrid.Columns.Add("元の行", "元の行")
        For Each errRow In result.ErrorRows
            errorGrid.Rows.Add(errRow.SourceName, errRow.RowNumber, errRow.Reason, errRow.RawText)
        Next
        Dim errorPage As New TabPage($"エラー行({result.ErrorRows.Count}件)")
        errorGrid.Dock = DockStyle.Fill
        errorPage.Controls.Add(errorGrid)
        tabs.TabPages.Add(errorPage)
        If result.ErrorRows.Count > 0 Then tabs.SelectedTab = errorPage

        Dim closeButton As New Button With {
            .Text = "閉じる", .AutoSize = True, .DialogResult = DialogResult.OK}
        Dim buttons As New FlowLayoutPanel With {
            .Dock = DockStyle.Bottom, .Height = 44,
            .FlowDirection = FlowDirection.RightToLeft, .Padding = New Padding(8)}
        buttons.Controls.Add(closeButton)

        Controls.Add(tabs)
        Controls.Add(buttons)
        AcceptButton = closeButton
    End Sub
End Class

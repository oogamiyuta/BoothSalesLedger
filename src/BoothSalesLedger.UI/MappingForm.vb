Imports System.Drawing
Imports System.Windows.Forms

''' <summary>
''' 列の手動対応付け画面。自動判定できなかった項目を利用者が選ぶ土台。
''' </summary>
Public Class MappingForm
    Inherits Form

    <System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Mapping As ColumnMapping
    Private ReadOnly _headers As String()
    Private ReadOnly _combos As New Dictionary(Of String, ComboBox)

    ' 項目一覧はCoreの定義を共有する(送料・受取金額・販路を含む、decision111)
    Private Shared ReadOnly Items As (Key As String, Label As String)() =
        ColumnMapping.ItemLabels

    Public Sub New(headers As String(), initial As ColumnMapping)
        _headers = headers
        Mapping = initial
        Text = "CSV列の対応付け"
        Size = New Size(480, 620)
        Font = New Font("Yu Gothic UI", 9.5F)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False

        Dim panel As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 2, .Padding = New Padding(12)}
        panel.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 140))
        panel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))

        For Each item In Items
            panel.RowStyles.Add(New RowStyle(SizeType.Absolute, 34))
            panel.Controls.Add(New Label With {.Text = item.Label, .AutoSize = True,
                                               .Margin = New Padding(0, 6, 0, 0)})
            Dim combo As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList,
                                            .Dock = DockStyle.Fill}
            combo.Items.Add("(使わない)")
            For i = 0 To headers.Length - 1
                combo.Items.Add($"{i + 1}列目: {headers(i)}")
            Next
            combo.SelectedIndex = GetIndex(initial, item.Key) + 1
            _combos(item.Key) = combo
            panel.Controls.Add(combo)
        Next

        Dim okButton As New Button With {.Text = "この対応付けで取り込む", .AutoSize = True,
                                         .DialogResult = DialogResult.OK}
        AddHandler okButton.Click, AddressOf OnOkClick
        Dim cancelButton As New Button With {.Text = "中止", .AutoSize = True,
                                             .DialogResult = DialogResult.Cancel}
        Dim buttons As New FlowLayoutPanel With {.Dock = DockStyle.Bottom, .Height = 44,
                                                 .FlowDirection = FlowDirection.RightToLeft,
                                                 .Padding = New Padding(8)}
        buttons.Controls.Add(cancelButton)
        buttons.Controls.Add(okButton)
        Controls.Add(panel)
        Controls.Add(buttons)
        AcceptButton = okButton
        CancelButton = cancelButton
    End Sub

    Private Function GetIndex(mapping As ColumnMapping, key As String) As Integer
        Return mapping.GetIndex(key)
    End Function

    Private Sub OnOkClick(sender As Object, e As EventArgs)
        Dim m As New ColumnMapping()
        For Each item In Items
            m.SetIndex(item.Key, _combos(item.Key).SelectedIndex - 1)
        Next
        If Not m.HasRequired Then
            MessageBox.Show("注文日時と金額の列は必須です。", "確認",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            DialogResult = DialogResult.None
            Return
        End If
        Dim problems = m.DuplicateColumnProblems()
        If problems.Count > 0 Then
            MessageBox.Show(String.Join(vbLf, problems), "列の重複",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            DialogResult = DialogResult.None
            Return
        End If
        Mapping = m
    End Sub
End Class

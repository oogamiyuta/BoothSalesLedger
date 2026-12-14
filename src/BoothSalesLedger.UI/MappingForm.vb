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

    Private Shared ReadOnly Items As (Key As String, Label As String)() = {
        ("date", "注文日時(必須)"), ("amount", "金額(必須)"), ("product", "商品名"),
        ("orderid", "注文番号"), ("quantity", "数量"), ("fee", "手数料"),
        ("boost", "BOOST"), ("refund", "返金額"), ("status", "ステータス")
    }

    Public Sub New(headers As String(), initial As ColumnMapping)
        _headers = headers
        Mapping = initial
        Text = "CSV列の対応付け"
        Size = New Size(460, 520)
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
        Select Case key
            Case "date" : Return mapping.DateIndex
            Case "amount" : Return mapping.AmountIndex
            Case "product" : Return mapping.ProductIndex
            Case "orderid" : Return mapping.OrderIdIndex
            Case "quantity" : Return mapping.QuantityIndex
            Case "fee" : Return mapping.FeeIndex
            Case "boost" : Return mapping.BoostIndex
            Case "refund" : Return mapping.RefundIndex
            Case "status" : Return mapping.StatusIndex
            Case Else : Return -1
        End Select
    End Function

    Private Sub OnOkClick(sender As Object, e As EventArgs)
        Dim m As New ColumnMapping With {
            .DateIndex = _combos("date").SelectedIndex - 1,
            .AmountIndex = _combos("amount").SelectedIndex - 1,
            .ProductIndex = _combos("product").SelectedIndex - 1,
            .OrderIdIndex = _combos("orderid").SelectedIndex - 1,
            .QuantityIndex = _combos("quantity").SelectedIndex - 1,
            .FeeIndex = _combos("fee").SelectedIndex - 1,
            .BoostIndex = _combos("boost").SelectedIndex - 1,
            .RefundIndex = _combos("refund").SelectedIndex - 1,
            .StatusIndex = _combos("status").SelectedIndex - 1
        }
        If Not m.HasRequired Then
            MessageBox.Show("注文日時と金額の列は必須です。", "確認",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            DialogResult = DialogResult.None
            Return
        End If
        Mapping = m
    End Sub
End Class

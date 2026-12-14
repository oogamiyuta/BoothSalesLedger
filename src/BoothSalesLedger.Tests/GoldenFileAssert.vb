' GoldenFileAssert.vb テンプレート (テスト/セルフテスト共通ヘルパーの骨子)
' 使い方: 期待値を TestData/<ケース名>.verified.txt に置き、実出力と比較する。
' 不一致時は .received.txt を出して失敗する。.received.txt はコミットしない。
' 期待ファイルの更新は差分を目視確認した上で行い、コミットメッセージに理由を書く。
Public Module GoldenFileAssert
    Public Sub AssertMatchesGolden(actual As String, name As String)
        Dim normalized = Normalize(actual)
        Dim path = IO.Path.Combine(AppContext.BaseDirectory, "TestData", name & ".verified.txt")
        If Not IO.File.Exists(path) Then
            IO.File.WriteAllText(path & ".received.txt", normalized)
            Throw New Exception($"期待ファイルが無い: {name} (.received.txtを確認して意図どおりなら .verified.txt にリネーム)")
        End If
        Dim expected = Normalize(IO.File.ReadAllText(path))
        If normalized <> expected Then
            IO.File.WriteAllText(path & ".received.txt", normalized)
            Throw New Exception($"ゴールデン不一致: {name} (.received.txt と差分確認)")
        End If
    End Sub

    Private Function Normalize(s As String) As String
        Dim t = s.Replace(vbCrLf, vbLf)
        ' TODO(製品ごと): 正規表現で日時・GUID・一時パス・バージョン文字列を <DATE> 等に置換する
        Return t.TrimEnd()
    End Function
End Module

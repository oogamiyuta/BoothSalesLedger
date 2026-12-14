Imports Microsoft.VisualStudio.TestTools.UnitTesting

''' <summary>
''' 既存セルフテスト全件をMSTest + Microsoft.Testing.Platformから実行する橋渡し。
''' 既存の--selftest経路はそのまま残す。
''' </summary>
<TestClass>
Public Class SelfTestBridgeTests
    <TestMethod>
    Public Sub SelfTestAllPassed()
        Dim outputDir = IO.Path.Combine(IO.Path.GetTempPath(), "booth-selftest-" & Guid.NewGuid().ToString("N"))
        IO.Directory.CreateDirectory(outputDir)
        Try
            Dim exitCode = SelfTestRunner.Run(outputDir)
            Assert.AreEqual(0, exitCode, "セルフテストに不合格がある。詳細はselftest.logを確認: " & outputDir)
        Finally
            Try : IO.Directory.Delete(outputDir, True) : Catch : End Try
        End Try
    End Sub

    <TestMethod>
    Public Sub FeeCalculatorGolden()
        Dim actual = "1000円: " & FeeCalculator.Calculate(1000) & vbLf &
                     "500円: " & FeeCalculator.Calculate(500) & vbLf &
                     "10000円: " & FeeCalculator.Calculate(10000)
        GoldenFileAssert.AssertMatchesGolden(actual, "fee-calculator")
    End Sub
End Class

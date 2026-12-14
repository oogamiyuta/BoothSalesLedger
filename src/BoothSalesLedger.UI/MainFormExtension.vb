Imports System.Windows.Forms

''' <summary>所得見込み表示の差し替え結果。</summary>
Public Class IncomeDisplay
    Public Property LabelText As String = ""
    ''' <summary>20万円ラインに対する到達率(0.0-)。</summary>
    Public Property Ratio As Double
End Class

''' <summary>
''' メイン画面への拡張ポイント。
''' 無料版は拡張なしで起動し、有料版の案内タブだけを表示する。
''' 有料版の実装はこのインターフェースを実装する別アセンブリ側に置き、
''' 無料版(公開)側には有料機能のコードを含めない。
''' </summary>
Public Interface IMainFormExtension
    ''' <summary>タイトルに表示する版名(例: 有料版)。</summary>
    ReadOnly Property EditionLabel As String
    ''' <summary>追加タブを登録する。</summary>
    Sub AddTabs(form As MainForm, tabs As TabControl)
    ''' <summary>CSV取り込み直後(再描画前)に呼ばれる。</summary>
    Sub OnImported(form As MainForm, path As String, result As ImportResult)
    ''' <summary>再描画のたびに呼ばれる。</summary>
    Sub OnRefresh(form As MainForm)
    ''' <summary>
    ''' 所得見込み表示を差し替える。Nothing を返すと無料版の既定表示になる。
    ''' </summary>
    Function GetIncomeDisplay(form As MainForm, year As Integer) As IncomeDisplay
End Interface

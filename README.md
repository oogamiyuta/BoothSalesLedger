# BOOTH売上台帳

BOOTHの売上/注文CSVを取り込んで、月別・商品別の売上、手数料、BOOST、返金を自動集計するWindowsツールです。完全ローカル動作で、通信は一切しません。

このリポジトリは無料版です。有料版の実装は含まず、有料機能はアプリ内の案内表示のみです。

> 本ツールは集計補助であり、税務助言ではありません。申告の要否や区分(雑所得/事業所得など)は税務署・税理士等に確認してください。副業20万円ラインの表示も目安であり、他の所得や条件によって扱いが変わります。

## 機能

### 無料版(このリポジトリ)
- BOOTH売上/注文CSVの取り込み(列名の自動判定+手動対応付け、UTF-8/Shift_JIS自動判定)
- 月別集計・商品別集計(件数、売上合計、BOOST内数、手数料、返金、手取り)
- 月別集計CSVの書き出し
- 副業20万円ラインの目安表示(経費なし)

### 有料版(1,480円、BOOTHで販売)
- 経費入力と家事按分(按分率%指定、ローカル保存)
- 複数販路の集計(販路列があるCSVに対応)
- 確定申告の転記用一覧とCSV書き出し(収入金額・必要経費・所得見込み・月別内訳)
- 年次比較(前年差・前年比)
- 無料版の全機能

有料版は非公開リポジトリで開発し、本リポジトリをサブモジュール(Common)として参照します。

## 動作環境

- Windows 10/11 (64bit)
- .NET 10 デスクトップランタイム (x64)
- インストーラーを使う場合は上記ランタイムが前提条件として案内されます

## 集計の仕様

- 売上合計 = 商品金額 + BOOST
- 手数料 = CSVに実額列があれば実額、無ければ「売上合計の5.6%(1円未満切り捨て)+45円」
- 返金額 = CSVの返金列。列が無くステータスが「返金」「キャンセル」を含む場合は全額返金として扱う
- 手取り = 売上合計 - 手数料 - 返金額
- 所得見込み(無料版) = 年間手取り(経費は差し引かない目安)

手数料の計算式や返金時の扱いは明細の実額と異なる場合があります。CSVに手数料の実額列を含めて取り込むと実額が優先されます。

## CSVの列名について

BOOTH CSVの正確な列名は仕様として保証されていないため、候補名による自動判定を行います(注文日時/注文日/購入日時、金額/売上金額/合計金額、商品名、BOOST、手数料、返金額、ステータスなど)。必須列(日時・金額)が判定できない場合は、列の対応付け画面で手動指定できます。文字コードはUTF-8とShift_JISを自動判定します。金額の「1,000円」「¥1,000」表記も読み取れます。

サンプルは `samples/sample_booth_sales.csv`(合成データ)です。

## ビルド

- VB.NET / net10.0-windows / WinForms。NuGet依存はありません
- ロジック(Core)・画面(UI)・自動検証(SelfTest)・実行ファイルに分離しています

```
dotnet build BoothSalesLedger.slnx -c Release
```

自動検証(無料範囲):

```
src\BoothSalesLedger\bin\Release\net10.0-windows\BoothSalesLedger.exe --selftest selftest-output
```

全合格で終了コード0、結果は `selftest-output\selftest.log` に出力されます。

## 配布(publishとインストーラー)

1. publish(単一ファイル、フレームワーク依存):
   ```
   dotnet publish src\BoothSalesLedger\BoothSalesLedger.vbproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
   ```
   出力: `src\BoothSalesLedger\bin\Release\net10.0-windows\win-x64\publish\BoothSalesLedger.exe`
   (発行プロファイル `Properties\PublishProfiles\win-x64.pubxml` でも同じ設定です)
2. インストーラーはVisual StudioのSetup Project(vdproj)です: `Installer\BoothSalesLedgerSetup.vdproj`
   - publish後にVisual Studioで開いてReleaseビルドしてください
   - vdprojはVisual Studio上でのみビルドでき、コマンドラインのdotnetではビルドできません
   - 詳細は `Installer\README.md` を参照してください

## ライセンス

無料版はGPL-3.0です(`LICENSE` に全文)。有料版は別ライセンス(EULA)であり、GPL-3.0は適用されません。

外部コントリビューションを受け付ける場合は、有料版への取り込み可否を含め、権利関係の確認が必要になります。

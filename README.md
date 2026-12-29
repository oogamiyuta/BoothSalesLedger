# BOOTH売上台帳

BOOTHの売上/注文CSVを取り込んで、月別・商品別の売上、手数料、BOOST、返金を自動集計するWindowsツールです。完全ローカル動作で、通信は一切しません。

このリポジトリは無料版です。有料版の実装は含まず、有料機能はアプリ内の案内表示のみです。

> 本ツールは集計補助であり、税務助言ではありません。申告の要否や区分(雑所得/事業所得など)は税務署・税理士等に確認してください。副業20万円ラインの表示も目安であり、他の所得や条件によって扱いが変わります。

## 機能

### 無料版(このリポジトリ)
- BOOTH売上/注文CSVの取り込み(列名の自動判定+手動対応付け、UTF-8/Shift_JIS自動判定、月別CSVの複数選択)
- 冪等な取込: 期間が重なるCSVを再取込しても重複明細を除外し、二重計上しません(同一内容の明細が複数ある場合は件数まで照合します。最初から取り込み直す場合は「取込をリセット」)
- 取込エラー行プレビュー: 取り込めなかった行を行番号・理由・元の行で表示し、列の対応付けも確認できます
- 月別集計・商品別集計(件数、売上合計、BOOST内数、手数料、返金、手取り)
- 月別集計CSVの書き出し
- 副業20万円ラインの目安表示(経費なし)

### 有料版(1,480円、BOOTHで販売)
- 経費入力と家事按分(按分率%指定、ローカル保存)、領収書添付
- 複数販路の集計(販路列があるCSVに対応)、商品名の名寄せ統合集計
- 確定申告の転記用一覧とCSV書き出し、会計ソフト向け月次/仕訳CSV(科目マッピング付き)
- 年次比較(前年差・前年比)と販路別・月別ドリルダウン
- 販路別・月次の入金照合(手数料差額の警告表示)
- 無料版の全機能

有料版は非公開リポジトリで開発し、本リポジトリをサブモジュール(Common)として参照します。

## 動作環境

- Windows 10/11 (64bit)
- .NET 10 デスクトップランタイム (x64)
- インストーラーを使う場合は上記ランタイムが前提条件として案内されます

## 集計の仕様

- 売上合計 = 商品金額(小計) + BOOST + 送料(自宅)
- 手数料 = CSVに実額列があれば実額(BOOTH実CSVの負数表示は絶対値として扱う)、無ければ「売上合計の5.6%(1円未満切り上げ)+45円」で推定する。2025-10-28 13:00より前の注文は固定額22円で推定する
- 公認販売手数料、pixivFACTORY製造・配送費などサービス利用料以外の控除も手数料へ含める。受取金額列がある通常注文は、計算した手取りとの差額をその他控除へ寄せて受取金額に一致させる
- 1注文が複数行になるCSVでは、注文日時と注文状況を2行目以降へ引き継ぎ、送料・手数料・受取金額などの注文単位の金額は先頭行だけに計上する
- 返金額 = CSVの返金列。列が無く注文状況が「返金」「キャンセル」を含む場合は全額返金として扱う
- 手取り = 売上合計 - 手数料 - 返金額
- 所得見込み(無料版) = 年間手取り(経費は差し引かない目安)

手数料の推定式や返金時の扱いは明細の実額と異なる場合があります。CSVに手数料の実額列を含めて取り込むと実額が優先されます。返金時に手数料が戻るかどうかは実データで未確認のため、返金注文では手数料を控除したまま集計します。

## CSVの列名について

BOOTH売上管理CSVの実列名(注文番号、商品名、BOOST、小計、送料(自宅)、サービス利用料・倉庫発送手数料、受取金額、注文状況、注文日時など)に対応しています。その他のCSVでも候補名による自動判定を行います。必須列(日時・金額)が判定できない場合は、列の対応付け画面で手動指定できます。文字コードはUTF-8とShift_JISを自動判定します。金額の「1,000円」「¥1,000」表記も読み取れます。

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

## 有料版・セット（BOOTH）

- 有料版（1,480円）: https://booth.pm/ja/items/9391998?utm_source=github&utm_medium=readme&utm_campaign=salesledger
- 販売者・自宅サーバーセット（自宅サーバー構築パックStep1〜3＋外付けHDD索引台帳＋BOOTH売上台帳、単品合計3,940円→2,980円、2027年1月5日まで）: https://booth.pm/ja/items/9402110?utm_source=github&utm_medium=readme&utm_campaign=set20270105

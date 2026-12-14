# インストーラーについて(無料版)

`BoothSalesLedgerSetup.vdproj` はVisual Studio Setup Projectです。
製品名は「BOOTH売上台帳(無料版)」、ProductVersion 1.0.0 です。

## ビルド手順(Visual Studio上)
1. 先に本体をpublishする(単一ファイル、.NET 10デスクトップランタイム前提):
   `dotnet publish ..\src\BoothSalesLedger\BoothSalesLedger.vbproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true`
   出力先: `..\src\BoothSalesLedger\bin\Release\net10.0-windows\win-x64\publish\BoothSalesLedger.exe`
   (vdprojはこのpublish出力をApplication Folderへ配置する設定です)
2. Visual Studioで `BoothSalesLedgerSetup.vdproj` を開く(Setup Project拡張機能が必要)。
3. Releaseでビルドし、生成されたSetup.exe/msiを実機で確認する。

vdprojはコマンドラインの `dotnet build` ではビルドできません(Visual Studio上のみ)。
前提条件として .NET デスクトップランタイム 10.0 (x64) を設定しています。

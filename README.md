# Migemo.Fluent.Plugin

A [Fluent Search](https://fluentsearch.net) plugin for finding Japanese file names, app names and browser tabs by typing romaji (migemo search).

ローマ字のまま日本語のファイル名、アプリ名、ブラウザのタブを検索する Fluent Search 用プラグインです。日本語入力に切り替える必要はありません。

| 入力 | 見つかる名前の例 |
|---|---|
| `tegami` | 手紙.txt、てがみ.txt、テガミ.txt |
| `dentaku` | 電卓 |
| `ekusupuro` | エクスプローラーのオプション |
| `suizokukan` | 「水族館の営業時間」というタイトルのタブ |

## 使い方

検索欄に3文字以上のローマ字を入力します。空白で区切ると、すべての語を含む名前に絞り込みます（例：`kintai 2026`）。`migemo` タグを付けると、このプラグインの結果のみを表示します。

- ファイル検索には Fluent Search の内蔵インデックスを使用します。インデックスサービスを有効にしてください。
- Fluent Search の設定で除外したフォルダーは検索されません。
- 開いているタブを選択すると、そのタブに切り替わります。動作を確認したブラウザは Microsoft Edge です。Chrome、Brave、Vivaldi も対象にしていますが、動作は未確認です。
- タブの一覧は UI オートメーションで取得し、3秒間使い回します。
- 履歴、ブックマーク、Windows の設定項目には対応していません。

## 必要なもの

- Fluent Search 1.5.0.14（動作を確認したバージョン。標準の場所 `C:\Program Files\Fluent Search` にインストールされていること）
- .NET 11 SDK
- [C/Migemo 1.8.0](https://github.com/koron/cmigemo/releases/tag/v1.8.0) の `cmigemo-1.8.0-windows-msvc-amd64.zip`

C/Migemo の DLL と辞書はこのリポジトリに含まれていません。zip を展開し、次のように配置してください。

| zip 内のファイル | 配置先 |
|---|---|
| `bin\migemo.dll` | `Migemo.Fluent.Plugin\migemo\migemo.dll` |
| `share\cmigemo\utf-8\` の中身 | `Migemo.Fluent.Plugin\migemo\dict\` |

## ビルドと導入

```powershell
dotnet build Migemo.Fluent.Plugin -c Release
pwsh -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

`install.ps1` は Fluent Search の設定を `~\FluentSearch-settings-backup` にバックアップした後、Fluent Search を終了し、プラグインをコピーして起動し直します。

インストール済みの Fluent Search の DLL を直接参照しているため、Fluent Search の更新後に動作しなくなった場合は再ビルドが必要です。

削除するときは Fluent Search を終了し、`%APPDATA%\Blast\FluentSearchPlugins\Migemo1.0.0.0` を削除してください。

## テスト

`samples` フォルダーが Fluent Search のインデックスに登録されている状態で実行します。

```powershell
dotnet run --project Migemo.Tests -c Release -- Migemo.Fluent.Plugin\migemo
```

## C/Migemo のライセンス

C/Migemo は MIT License、配布されている辞書は SKK-JISYO.L をもとにしているため GPL で提供されています。

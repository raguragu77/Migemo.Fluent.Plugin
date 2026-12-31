# Migemo.Fluent.Plugin

A [Fluent Search](https://fluentsearch.net) plugin for finding Japanese file names, app names and browser tabs by typing romaji (migemo search).

ローマ字のまま日本語のファイル名、アプリ名、ブラウザのタブを検索する Fluent Search 用プラグインです。日本語入力に切り替える必要はありません。

| 入力 | 見つかる名前の例 |
|---|---|
| `tegami` | 手紙.txt、てがみ.txt、テガミ.txt |
| `dentaku` | 電卓 |
| `ekusupuro` | エクスプローラーのオプション |
| `suizokukan` | 「水族館の営業時間」というタイトルのタブ |
| `isekaitensei` | 「異世界転生」を含むファイルやタブ |

## 使い方

検索欄に3文字以上のローマ字を入力します。空白で区切ると、すべての語を含む名前に絞り込みます（例：`kintai 2026`）。`migemo` タグを付けると、このプラグインの結果のみを表示します。`tab` タグを付けると、このプラグインはタブのみを最大50件表示します（タグなしでは最大8件）。

- ファイル検索には Fluent Search の内蔵インデックスを使用します。インデックスサービスを有効にしてください。
- Fluent Search の設定で除外したフォルダーは検索されません。
- rclone などの FUSE ドライブとネットワークドライブのファイルには、サムネイルの代わりに標準のアイコンを表示します。サムネイルの作成に伴うダウンロードで、結果の表示が遅れるのを防ぐためです。
- 開いているタブを選択すると、そのタブに切り替わります。動作を確認したブラウザは Microsoft Edge です。Chrome、Brave、Vivaldi も対象にしていますが、動作は未確認です。
- 続けて入力したローマ字は、3語まで自動で区切って検索します（1語は3文字以上、入力は24文字まで）。ファイルは、区切らない検索の結果が30件に満たないときに区切って検索し、その結果を下に表示します。アプリ名は区切らないため、空白を入れてください。
- タブは、日本語（2文字以上）や英語（3文字以上）をそのまま入力しても検索できます。
- タブの一覧は UI オートメーションで取得し、3秒間使い回します。
- 履歴、ブックマーク、Windows の設定項目には対応していません。

## インストール

Fluent Search 1.5.0.14（x64）で動作を確認しています。Fluent Search は標準の場所 `C:\Program Files\Fluent Search` にインストールされている必要があります。C/Migemo の DLL には [Visual C++ 再頒布可能パッケージ（x64）](https://aka.ms/vs/17/release/vc_redist.x64.exe)が必要です。

1. [Releases](https://github.com/raguragu77/Migemo.Fluent.Plugin/releases) から `Migemo.Fluent.Plugin-<バージョン>.zip` をダウンロードし、展開します。
2. 展開したフォルダーで次のコマンドを実行します。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

`install.ps1` は次の処理を行います。

- [C/Migemo 1.8.0](https://github.com/koron/cmigemo/releases/tag/v1.8.0) の DLL と辞書を公式の配布元から取得し、SHA256 を照合します。
- Fluent Search の設定を `~\FluentSearch-settings-backup` にバックアップします。
- Fluent Search を終了し、プラグインをコピーして起動し直します。1.0.1 以前のフォルダー（`Migemo1.0.0.0`）が残っている場合は削除します。

Fluent Search の更新後に動作しなくなった場合は、新しいバージョンに合わせた再ビルドが必要です。

削除するときは Fluent Search を終了し、`%APPDATA%\Blast\FluentSearchPlugins\Migemo` を削除してください。

## ソースからビルドする

必要なもの：

- Fluent Search（インストール済みの DLL を直接参照します）
- .NET 11 SDK

```powershell
dotnet build Migemo.Fluent.Plugin -c Release
pwsh -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

配布用の zip は `pwsh -File .\package.ps1` で `dist` フォルダーに作成されます。

## テスト

`samples` フォルダーが Fluent Search のインデックスに登録されている状態で実行します。引数には、`migemo.dll` と `dict` フォルダーを置いたフォルダーを指定します。導入済みの場合は次のとおりです。

```powershell
dotnet run --project Migemo.Tests -c Release -- "$env:APPDATA\Blast\FluentSearchPlugins\Migemo\migemo"
```

## C/Migemo のライセンス

C/Migemo は MIT License、配布されている辞書は SKK-JISYO.L をもとにしているため GPL で提供されています。

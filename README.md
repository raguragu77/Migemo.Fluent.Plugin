# Migemo.Fluent.Plugin

[日本語](#日本語) | [English](#english)

## 日本語

ローマ字のまま日本語のファイル名、アプリ名、ブラウザのタブを検索する Fluent Search 用プラグインです。日本語入力に切り替える必要はありません。

| 入力 | 見つかる名前の例 |
|---|---|
| `tegami` | 手紙.txt、てがみ.txt、テガミ.txt |
| `dentaku` | 電卓 |
| `ekusupuro` | エクスプローラーのオプション |
| `suizokukan` | 「水族館の営業時間」というタイトルのタブ |
| `isekaitensei` | 「異世界転生」を含むファイルやタブ |

### 使い方

検索欄に3文字以上のローマ字を入力します。空白で区切ると、すべての語を含む名前に絞り込みます（例：`kintai 2026`）。`migemo` タグを付けると、このプラグインの結果のみを表示します。`tab` タグを付けると、このプラグインはタブのみを最大50件表示します（タグなしでは最大8件）。

- ファイル検索には Fluent Search の内蔵インデックスを使用します。インデックスサービスを有効にしてください。
- Fluent Search の設定で除外したフォルダーは検索されません。
- rclone などの FUSE ドライブとネットワークドライブのファイルには、サムネイルの代わりに標準のアイコンを表示します。サムネイルの作成に伴うダウンロードで、結果の表示が遅れるのを防ぐためです。
- 開いているタブを選択すると、そのタブに切り替わります。動作を確認したブラウザは Microsoft Edge です。Chrome、Brave、Vivaldi も対象にしていますが、動作は未確認です。
- 複数の語を続けたローマ字でも、辞書の語をつなげて検索します。ファイルは、1語としての検索結果が30件に満たないときに検索し、下に表示します。アプリ名は対象外のため、空白を入れてください。
- タブは、日本語（2文字以上）や英語（3文字以上）をそのまま入力しても検索できます。
- タブの一覧は UI オートメーションで取得し、3秒間使い回します。
- 履歴、ブックマーク、Windows の設定項目には対応していません。

### インストール

Fluent Search 1.5.0.14（x64）で動作を確認しています。Fluent Search は標準の場所 `C:\Program Files\Fluent Search` にインストールされている必要があります。

1. [Releases](https://github.com/raguragu77/Migemo.Fluent.Plugin/releases) から `Migemo.Fluent.Plugin-<バージョン>.zip` をダウンロードし、展開します。
2. 展開したフォルダーで次のコマンドを実行します。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

`install.ps1` は次の処理を行います。

- Fluent Search の設定を `~\FluentSearch-settings-backup` にバックアップします。
- Fluent Search を終了し、プラグインをコピーして起動し直します。以前のバージョンのフォルダー（`Migemo1.0.0.0`）と C/Migemo（`migemo`）が残っている場合は削除します。

Fluent Search の更新後に動作しなくなった場合は、新しいバージョンに合わせた再ビルドが必要です。

削除するときは Fluent Search を終了し、`%APPDATA%\Blast\FluentSearchPlugins\Migemo` を削除してください。

### ソースからビルドする

必要なもの：

- Fluent Search（インストール済みの DLL を直接参照します）
- .NET 11 SDK

辞書はリポジトリに含まれないため、最初に `build-dict.ps1` で作成します。素材を約195MBダウンロードします。配布用の zip の `plugin\dict\dictionary.txt` を `Migemo.Fluent.Plugin\dict` にコピーしても構いません。

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\build-dict.ps1
dotnet build Migemo.Fluent.Plugin -c Release
pwsh -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

配布用の zip は `pwsh -File .\package.ps1` で `dist` フォルダーに作成されます。

### テスト

`samples` フォルダーが Fluent Search のインデックスに登録されている状態で実行します。引数には辞書のファイルを指定します。

```powershell
dotnet run --project Migemo.Tests -c Release -- Migemo.Fluent.Plugin\dict\dictionary.txt
```

### 検索のしくみと辞書

C/Migemo は使用せず、独自の照合で migemo 検索を行います。ローマ字をひらがなの読みに直し、名前の中の「かな」や「辞書の語」で読みを最後まで進められるかを調べます。

辞書は UniDic、Mozc、SudachiDict から作成しています。出典は [SOURCES.md](Migemo.Fluent.Plugin/dict/SOURCES.md)（配布用の zip では `plugin\dict`）を参照してください。

### ライセンス

プログラムは [MIT License](LICENSE) で提供します。辞書には各素材のライセンスが適用されます。条文は SOURCES.md と同じフォルダーにあります。

## English

A [Fluent Search](https://fluentsearch.net) plugin for finding Japanese file names, app names and browser tabs by typing romaji (Japanese written in Latin letters). You don't have to switch to a Japanese input method. This kind of search is known as "migemo" in Japan.

| Type | Examples of what it finds |
|---|---|
| `tegami` | 手紙.txt, てがみ.txt, テガミ.txt ("letter" in kanji, hiragana and katakana) |
| `dentaku` | 電卓 (Calculator) |
| `ekusupuro` | エクスプローラーのオプション (File Explorer Options) |
| `suizokukan` | A tab with the title 水族館の営業時間 ("Aquarium opening hours") |
| `isekaitensei` | Files and tabs with 異世界転生 ("reincarnation in another world") in their name |

### Usage

Type at least 3 letters of romaji in the search box. Separate words with spaces to find names that contain all of them, for example `kintai 2026`. Use the `migemo` search tag to see only the results of this plugin. With the `tab` search tag, this plugin only shows tabs, up to 50 of them (up to 8 without the tag).

- Files are searched with the built-in index of Fluent Search, so its index service must be enabled.
- Folders that are excluded in the settings of Fluent Search are not searched.
- Files on network drives and FUSE drives such as rclone have a standard icon instead of a thumbnail. Creating thumbnails would download parts of the files and delay the results.
- Selecting an open tab switches to it. This has been tested with Microsoft Edge. Chrome, Brave and Vivaldi are supported as well, but have not been tested.
- Several words can be typed without spaces if they are in the dictionary. For files, this is only done if there are fewer than 30 results for a single word, and the results are listed below those. It doesn't work for app names, so use spaces for them.
- Tabs can also be found by typing Japanese (at least 2 characters) or English (at least 3 letters) as it is.
- The list of tabs is read with UI Automation and reused for 3 seconds.
- Browser history, bookmarks and Windows settings are not supported.

The settings and search results are in Japanese if Fluent Search is displayed in Japanese, and in English for all other languages.

### Installation

Tested with Fluent Search 1.5.0.14 (x64). Fluent Search must be installed in its default location, `C:\Program Files\Fluent Search`.

1. Download `Migemo.Fluent.Plugin-<version>.zip` from [Releases](https://github.com/raguragu77/Migemo.Fluent.Plugin/releases) and extract it.
2. Run this in the extracted folder:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

`install.ps1` does the following:

- It backs up the settings of Fluent Search to `~\FluentSearch-settings-backup`.
- It quits Fluent Search, copies the plugin and starts Fluent Search again. If the folders of an earlier version (`Migemo1.0.0.0`) and C/Migemo (`migemo`) are still there, it deletes them.

If the plugin stops working after an update of Fluent Search, it has to be rebuilt for the new version.

To uninstall, quit Fluent Search and delete `%APPDATA%\Blast\FluentSearchPlugins\Migemo`.

### Building

You need:

- Fluent Search (the project references its installed DLLs directly)
- .NET 11 SDK

The dictionary is not in the repository, so create it with `build-dict.ps1` first. This downloads about 195 MB of source data. You can also copy `plugin\dict\dictionary.txt` from the release zip to `Migemo.Fluent.Plugin\dict` instead.

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\build-dict.ps1
dotnet build Migemo.Fluent.Plugin -c Release
pwsh -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

`pwsh -File .\package.ps1` creates the release zip in the `dist` folder.

### Tests

The `samples` folder must be in the index of Fluent Search. The argument is the dictionary file.

```powershell
dotnet run --project Migemo.Tests -c Release -- Migemo.Fluent.Plugin\dict\dictionary.txt
```

### How it works

The plugin doesn't use C/Migemo, but its own matching. It converts the romaji to a reading in hiragana, and checks whether the kana and dictionary words in a name can spell this reading to its end.

The dictionary was created from UniDic, Mozc and SudachiDict. See [SOURCES.md](Migemo.Fluent.Plugin/dict/SOURCES.md) for the sources (in Japanese; in the release zip, it is in `plugin\dict`).

### License

The code is available under the [MIT License](LICENSE). The licenses of the source data apply to the dictionary. They are in the same folder as SOURCES.md.

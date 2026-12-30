using Blast.FileSearchApp.Core.Interfaces;
using Blast.FileSearchApp.WindowsSearcher.FileIndex;

namespace Migemo.Fluent.Plugin;

/// <summary>Fluent Search 内蔵のファイルインデックスを、独自の照合で検索する。</summary>
public sealed class FluentIndex
{
    private const int MaxCandidates = 1000;
    private readonly object _refreshLock = new();
    private readonly FileIndexCatalog _catalog = new(new[]
    {
        // インデックスサービスが作るドライブ全体の一覧
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Fluent Search", "IndexerData", "FileIndex"),
        // 本体が作るネットワークフォルダーなどの一覧
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Blast", "FileIndex")
    });

    /// <summary>一致度の高い順、同じなら更新日時の新しい順。ローマ字を含まない入力なら空。</summary>
    public List<(IFileResult File, double Score)> Search(string text, Func<string, string> migemo, int max, CancellationToken token)
    {
        // 本体は濁点・半濁点を取り除いた名前を照合に渡してくる。それで候補を拾い、後で本来の名前と照合する
        NameMatcher? loose = NameMatcher.Create(text, migemo, ignoreVoicing: true);
        NameMatcher? strict = NameMatcher.Create(text, migemo);
        if (loose == null || strict == null) return [];

        lock (_refreshLock) _catalog.Refresh(); // 変更がなければすぐ戻る
        var views = _catalog.Acquire();
        try
        {
            var searcher = new FileIndexSearcher((name, _) => loose.Score(name));
            var request = new FileSearchRequest { Search = text, MaxFilesToProcess = MaxCandidates, Recursive = true, UseParallelism = true };
            return searcher.Search(views, request, token)
                .Select(f => (File: f, Score: strict.Score(f.FileName))).Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score).ThenByDescending(x => x.File.DateModified).Take(max).ToList();
        }
        finally { FileIndexCatalog.Release(views); }
    }
}

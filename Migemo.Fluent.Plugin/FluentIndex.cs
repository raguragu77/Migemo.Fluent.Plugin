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

    /// <summary>
    /// 一致度の高い順、同じなら更新日時の新しい順。ローマ字を含まない入力なら空。
    /// max 件に満たないときだけ、複数の語を続けた読みでも探し、後ろに加える。
    /// </summary>
    public List<(IFileResult File, double Score)> Search(string text, ReadingDictionary dictionary, int max, CancellationToken token)
    {
        if (NameMatcher.Create(text, dictionary) is not { } strict) return [];

        lock (_refreshLock) _catalog.Refresh(); // 変更がなければすぐ戻る
        var views = _catalog.Acquire();
        try
        {
            var found = Find(strict, false).Take(max).ToList();
            if (found.Count < max && !token.IsCancellationRequested && NameMatcher.Create(text, dictionary, combine: true) is { } combined)
            {
                var known = found.Select(x => x.File.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
                found.AddRange(Find(combined, true).Where(x => !known.Contains(x.File.FullPath)).Take(max - found.Count));
            }
            return found;
        }
        finally { FileIndexCatalog.Release(views); }

        IEnumerable<(IFileResult File, double Score)> Find(NameMatcher matcher, bool combine)
        {
            // 本体は濁点・半濁点を取り除いた名前を照合に渡してくる。それで候補を拾い、後で本来の名前と照合する
            NameMatcher loose = NameMatcher.Create(text, dictionary, ignoreVoicing: true, combine) ?? matcher;
            var searcher = new FileIndexSearcher((name, _) => loose.Score(name));
            var request = new FileSearchRequest { Search = text, MaxFilesToProcess = MaxCandidates, Recursive = true, UseParallelism = true };
            return searcher.Search(views, request, token)
                .Select(f => (File: f, Score: matcher.Score(f.FileName))).Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score).ThenByDescending(x => x.File.DateModified);
        }
    }
}

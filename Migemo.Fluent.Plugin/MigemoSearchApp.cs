using System.Diagnostics;
using System.Runtime.CompilerServices;
using Blast.AppsSearchApp;
using Blast.Core.Interfaces;
using Blast.Core.Objects;
using Blast.Core.Results;
using Blast.FileSearchApp;
using Blast.FileSearchApp.Core.Interfaces;

namespace Migemo.Fluent.Plugin;

public sealed class MigemoSearchApp : ISearchApplication
{
    private const string Tag = "migemo";
    private const int MaxResults = 30;
    private const int MaxApps = 8;
    private const int MaxTabs = 8;
    private const int MaxTaggedTabs = 50;
    // 標準のファイル検索は名前の点数を1.6倍し、更新日時などの分を加える。飛び飛びの一致より上に出るよう、それに合わせる
    internal const double FileScale = 1.6;
    internal const double FileBonus = 3;
    private readonly SearchApplicationInfo _info;
    private readonly MigemoSettings _settings;
    private ReadingDictionary? _dictionary;
    private FluentIndex? _index;

    public MigemoSearchApp()
    {
        _info = new SearchApplicationInfo("Migemo", Language.Pick("Find Japanese file names, app names and browser tabs by typing romaji",
            "ローマ字で日本語のファイル名・アプリ名・ブラウザのタブを検索します"), new List<ISearchOperation>())
        {
            MinimumSearchLength = TitleMatcher.MinLength, // ファイルとアプリは3文字以上のローマ字だけを検索する
            MinimumTagSearchLength = TitleMatcher.MinLength,
            IsProcessSearchEnabled = false,
            ApplicationIconGlyph = "\uE721",
            SearchAllTime = ApplicationSearchTime.Moderate,
            DefaultSearchTags = new List<SearchTag> { new() { Name = Tag }, new() { Name = TabSearch.Tag } }
        };
        _settings = new MigemoSettings(_info);
        _info.SettingsPage = _settings;
    }

    public SearchApplicationInfo GetApplicationInfo() => _info;

    public ValueTask LoadSearchApplicationAsync()
    {
        _settings.Translate();
        string dir = Path.GetDirectoryName(typeof(MigemoSearchApp).Assembly.Location)!;
        _dictionary = new ReadingDictionary(Path.Combine(dir, "dict", "dictionary.txt"));
        _index = new FluentIndex();
        return ValueTask.CompletedTask;
    }

    // ファイルは標準のファイル結果なので、操作も標準のファイル検索に任せる
    public ValueTask<IHandleResult> HandleSearchResult(ISearchResult searchResult) =>
        searchResult switch
        {
            AppSearchResult app => AppSearch.Handle(app),
            TabSearchResult tab => ValueTask.FromResult(TabSearch.Handle(tab)),
            _ => FileSearchApp.Instance.HandleSearchResult(searchResult)
        };

    public async IAsyncEnumerable<ISearchResult> SearchAsync(SearchRequest request, [EnumeratorCancellation] CancellationToken token)
    {
        if (_dictionary == null || _index == null) yield break;
        bool tabsOnly = TabSearch.Tag.Equals(request.SearchedTag, StringComparison.OrdinalIgnoreCase);
        if (!tabsOnly && !string.IsNullOrEmpty(request.SearchedTag) && !request.SearchedTag.Equals(Tag, StringComparison.OrdinalIgnoreCase)) yield break;
        string text = request.SearchedText ?? "";
        if (tabsOnly)
        {
            foreach (TabSearchResult tab in await SearchTabs(text, MaxTaggedTabs, token)) yield return tab;
            yield break;
        }
        List<AppSearchResult> apps = [];
        try { apps = await Task.Run(() => AppSearch.Search(text, _dictionary, MaxApps, token), token); }
        catch (OperationCanceledException) { yield break; }
        catch (Exception e) { Trace.TraceError($"Migemo: アプリ検索に失敗: {e}"); } // ファイル検索は続ける
        foreach (AppSearchResult app in apps) yield return app;

        List<(IFileResult File, double Score)> found;
        try { found = await Task.Run(() => _index.Search(text, _dictionary, MaxResults, token), token); }
        catch (OperationCanceledException) { yield break; }

        foreach (var (file, score) in found)
        {
            if (token.IsCancellationRequested) yield break;
            FileSearchResult result = FileSearchApp.CreateFromFileResult(file);
            result.Score = score * FileScale + FileBonus;
            // 画像を先に入れておくと、本体はサムネイルを作らない
            if (SlowDriveIcon.IsSlow(file.FullPath) && SlowDriveIcon.Get(file.FileName, file.IsDirectory) is { } icon)
                result.PreviewImage = new BitmapImageResult(icon);
            yield return result;
        }

        // ファイルの表示を遅らせないよう、タブは最後に検索する
        foreach (TabSearchResult tab in await SearchTabs(text, MaxTabs, token)) yield return tab;
    }

    private async Task<List<TabSearchResult>> SearchTabs(string text, int max, CancellationToken token)
    {
        try { return await Task.Run(() => TabSearch.Search(text, _dictionary!, max, token), token); }
        catch (OperationCanceledException) { }
        catch (Exception e) { Trace.TraceError($"Migemo: タブ検索に失敗: {e}"); }
        return [];
    }
}
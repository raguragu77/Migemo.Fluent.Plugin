using System.Diagnostics;
using Blast.API.Core.FileSystem;
using Blast.API.FileSystem;
using Blast.AppsSearchApp;
using Blast.Core;
using Blast.Core.Interfaces;
using Blast.Core.Results;

namespace Migemo.Fluent.Plugin;

/// <summary>日本語名のインストール済みアプリを検索し、標準のアプリ結果として返す。</summary>
public static class AppSearch
{
    // 名前が一致したアプリは、同じ一致度のファイルより上に出す
    private const double AppBonus = 2;
    private static readonly SearchTag[] Tags = [new SearchTag { Name = "apps" }];

    public static List<AppSearchResult> Search(string text, ReadingDictionary dictionary, int max, CancellationToken token)
    {
        NameMatcher? matcher = NameMatcher.Create(text, dictionary);
        if (matcher == null || DirectoryFinder.DirectoryFinderInstance is not { } finder) return [];
        token.ThrowIfCancellationRequested();
        return finder.GetInstalledApps()
            .Where(a => !a.IsUninstalled)
            .Select(a => (App: a, Score: matcher.Score(Name(a)))).Where(x => x.Score > 0)
            .DistinctBy(x => x.App.UniqueAppId).OrderByDescending(x => x.Score).Take(max)
            .Select(x => new AppSearchResult(text, x.Score + AppBonus, Operations(x.App), Tags, x.App, x.App.UniqueAppId, Name(x.App), Name(x.App)))
            .ToList();
    }

    private static string Name(ApplicationInfo app) => string.IsNullOrEmpty(app.DisplayAppName) ? app.AppName ?? "" : app.DisplayAppName;

    /// <summary>標準の操作のうち、開く・管理者として開く・場所を開くだけを使う。</summary>
    private static List<ISearchOperation> Operations(ApplicationInfo app)
    {
        bool hasFile = !app.IsPackaged && File.Exists(app.AppFilePath);
        return AppSearchOperation.SupportedOperations.OfType<AppSearchOperation>()
            .Where(o => o.AppSearchOperationType == AppSearchOperations.OpenApp
                        || o.AppSearchOperationType == AppSearchOperations.OpenDirectory && hasFile)
            .ToList<ISearchOperation>();
    }
    public static async ValueTask<IHandleResult> Handle(AppSearchResult result)
    {
        if (result.SelectedOperation is not AppSearchOperation op) return new HandleResult(false, false);
        ApplicationInfo app = result.ApplicationInfo;
        switch (op.AppSearchOperationType)
        {
            case AppSearchOperations.OpenApp:
                return new HandleResult(await app.LaunchApp(op.RunProcessOptions), false);
            case AppSearchOperations.OpenDirectory:
                using (Process.Start("explorer.exe", $"/select,\"{app.AppFilePath}\"")) { }
                return new HandleResult(true, false);
            default:
                return new HandleResult(false, false);
        }
    }
}

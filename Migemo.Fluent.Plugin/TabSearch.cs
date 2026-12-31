using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Blast.Core.Interfaces;
using Blast.Core.Results;
using Interop.UIAutomationClient;

namespace Migemo.Fluent.Plugin;

/// <summary>
/// 開いているブラウザのタブを日本語のタイトルから検索する。
/// 本体のタブ検索は、日本語版ブラウザのウィンドウ名（「および他 1 ページ」など）と名前付きウィンドウを
/// 認識できないため、UI オートメーションでタブを取得する。
/// </summary>
public static partial class TabSearch
{
    // 同じ一致度なら、アプリの下、ファイルの上に出す
    private const double TabBonus = MigemoSearchApp.FileBonus + 1;
    public const string Tag = "tab";
    // 1文字入力するたびにブラウザへ問い合わせないよう、一覧を短時間だけ使い回す
    private static readonly TimeSpan CacheTime = TimeSpan.FromSeconds(3);
    private static readonly HashSet<string> Browsers = new(StringComparer.OrdinalIgnoreCase) { "msedge", "chrome", "brave", "vivaldi" };
    private static readonly SearchTag[] Tags = [new SearchTag { Name = Tag }];
    private static readonly Lock Gate = new();
    private static List<BrowserTab> _tabs = [];
    private static long _loadedAt;

    public sealed record BrowserTab(string Title, string Browser, IUIAutomationElement Element, nint Window);

    public static List<TabSearchResult> Search(string text, ReadingDictionary dictionary, int max, CancellationToken token)
    {
        TitleMatcher? matcher = TitleMatcher.Create(text, dictionary);
        if (matcher == null) return [];
        token.ThrowIfCancellationRequested();
        return GetTabs()
            .Select(t => (Tab: t, Score: matcher.Score(t.Title))).Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score).Take(max)
            .Select(x => new TabSearchResult(x.Tab, text, x.Score * MigemoSearchApp.FileScale + TabBonus, Tags)).ToList();
    }

    public static IHandleResult Handle(TabSearchResult result)
    {
        try
        {
            ((IUIAutomationSelectionItemPattern)result.Tab.Element.GetCurrentPattern(UIA_PatternIds.UIA_SelectionItemPatternId)).Select();
        }
        catch (Exception e) when (e is COMException or InvalidCastException or NullReferenceException)
        {
            lock (Gate) _loadedAt = 0; // 閉じられたタブなので、次の検索で一覧を取り直す
            return new HandleResult(false, true);
        }
        if (IsIconic(result.Tab.Window)) ShowWindow(result.Tab.Window, SwRestore);
        return new HandleResult(SetForegroundWindow(result.Tab.Window), false);
    }

    private static List<BrowserTab> GetTabs()
    {
        lock (Gate)
        {
            if (_loadedAt != 0 && Stopwatch.GetElapsedTime(_loadedAt) < CacheTime) return _tabs;
            var tabs = new List<BrowserTab>();
            IUIAutomation automation = new CUIAutomation();
            IUIAutomationElementArray windows = automation.GetRootElement().FindAll(TreeScope.TreeScope_Children,
                automation.CreatePropertyCondition(UIA_PropertyIds.UIA_ClassNamePropertyId, "Chrome_WidgetWin_1"));
            for (int i = 0; i < windows.Length; i++)
            {
                try { AddTabs(automation, windows.GetElement(i), tabs); }
                catch (Exception e) when (e is COMException or ArgumentException or InvalidOperationException) { } // 途中で閉じられた
            }
            _tabs = tabs;
            _loadedAt = Stopwatch.GetTimestamp();
            return tabs;
        }
    }

    private static void AddTabs(IUIAutomation automation, IUIAutomationElement window, List<BrowserTab> tabs)
    {
        using Process process = Process.GetProcessById(window.CurrentProcessId);
        if (!Browsers.Contains(process.ProcessName)) return;
        nint handle = window.CurrentNativeWindowHandle;
        IUIAutomationCacheRequest request = automation.CreateCacheRequest();
        request.AddProperty(UIA_PropertyIds.UIA_NamePropertyId);
        request.AddProperty(UIA_PropertyIds.UIA_ClassNamePropertyId);
        IUIAutomationElementArray found = window.FindAllBuildCache(TreeScope.TreeScope_Descendants,
            automation.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_ControlTypeIds.UIA_TabItemControlTypeId), request);
        for (int i = 0; i < found.Length; i++)
        {
            IUIAutomationElement tab = found.GetElement(i);
            // Web ページの中にあるタブ部品を除く
            if (tab.CachedClassName is not ("EdgeTab" or "Tab")) continue;
            tabs.Add(new BrowserTab(MemoryUsage().Replace(tab.CachedName ?? "", ""), process.ProcessName, tab, handle));
        }
    }

    // タブ名の末尾に付くメモリ使用量は、タイトルではないため照合しない
    [GeneratedRegex(@" - (メモリ使用量|Memory usage) - [\d.,]+ [KMG]B$")]
    private static partial Regex MemoryUsage();

    private const int SwRestore = 9;
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(nint window, int command);
}

public sealed class TabSearchResult : InformationalSearchResult
{
    private static readonly ISearchOperation[] Operations = [new SwitchOperation()];

    private sealed class SwitchOperation() : SearchOperationBase(
        Language.Pick("Switch to tab", "タブに切り替え"), Language.Pick("Show this tab", "このタブを表示します"), "\uE8AB");

    private readonly string _id;

    public TabSearch.BrowserTab Tab { get; }

    public TabSearchResult(TabSearch.BrowserTab tab, string searchedText, double score, ICollection<SearchTag> tags)
        : base(tab.Title, searchedText, Language.Pick("Tab", "タブ"), score, new List<ISearchOperation>(Operations), tags)
    {
        Tab = tab;
        _id = string.Join('.', tab.Element.GetRuntimeId());
        AdditionalInformation = tab.Browser == "msedge" ? "Microsoft Edge" : tab.Browser;
        UseIconGlyph = true;
        IconGlyph = "\uE774";
        ShouldCacheResult = false; // 閉じたタブを後から出さない
    }

    public override bool Equals(object? obj) => obj is TabSearchResult other && Tab.Window == other.Tab.Window && _id == other._id;
    public override int GetHashCode() => Tab.Title.GetHashCode();
}
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Migemo.Fluent.Plugin;
AssemblyLoadContext.Default.Resolving += (c, n) => { var p = $@"C:\Program Files\Fluent Search\{n.Name}.dll"; return File.Exists(p) ? c.LoadFromAssemblyPath(p) : null; };
Console.OutputEncoding = System.Text.Encoding.UTF8;
var m = new MigemoEngine(args[0]); int bad = 0;
void Check(string n, bool ok) { Console.WriteLine((ok ? "OK " : "NG ") + n); if (!ok) bad++; }
double S(string q, string name) => NameMatcher.Create(q, m.Query)?.Score(name) ?? -1;
foreach (var n in new[] { "手紙.txt", "てがみ.txt", "テガミ.txt", "母への手紙.docx" }) Check("tegami → " + n, S("tegami", n) > 0);
Check("途中まで tegam", S("tegam", "手紙.txt") > 0);
Check("先頭一致を優先", S("tegami", "手紙.txt") > S("tegami", "母への手紙.docx"));
Check("無関係", S("tegami", "写真.jpg") == 0);
Check("英字の一致だけなら標準の検索に任せる", S("report", "report資料.txt") == 0);
Check("複数語", S("kintai 2026", "2026勤怠.xlsx") > 0 && S("kintai 2026", "2025勤怠.xlsx") == 0);
Check("短い語・数字は対象外", S("te", "手紙") == -1 && S("2026", "手紙") == -1);
Check("記号を含む入力で例外が出ない", S("a\"b\\[( tegami", "手紙") == 0);
Check("濁点が分解された名前", S("tegami", "てがみ.txt".Normalize(System.Text.NormalizationForm.FormD)) > 0);
Check("濁点なしの照合", NameMatcher.Create("tegami", m.Query, true)!.Score("てかみサンフル.txt") > 0);
Check("本来の照合では濁点を区別", S("tegami", "てかみ.txt") == 0);
Check("英字だけの名前は対象外", S("kin", "Aurora.txt") == 0);
double T(string q, string title) => TitleMatcher.Create(q, m.Query)?.Score(title) ?? -1;
const string Spider = "蜘蛛ですが、なにか？ 第1話 - 漫画";
Check("タブのタイトル", T("kintai", "2026年 勤怠一覧 - 社内ポータル") > 0);
foreach (var q in new[] { "kumo", "kumodesuga", "kumo desuga", "kumodesugananika", "KumoDesuga", "蜘蛛", "蜘蛛ですが" }) Check("タブ " + q, T(q, Spider) > 0);
Check("タブ 3語に区切る", T("tenseishitarasuraimu", "転生したらスライムだった件") > 0);
Check("タブ 区切った一致は下", T("kumodesuga", Spider) < T("manga", Spider));
Check("タブ 英字のタイトル", T("github", "Releases · GitHub") > 0);
Check("タブ 無関係", T("kumodesuga", "写真の一覧") == 0 && T("蜘蛛", "写真の一覧") == 0);
Check("タブ 短い語は対象外", T("te", "手紙") == -1 && T("蜘", Spider) == -1);
Check("タブ 記号や長い入力で例外が出ない", T("a\"b\\[( tegami", "手紙") == 0 && T(new string('a', 200), "手紙") == 0);
Check("ファイル 通常の照合は区切らない", S("kumodesuga", Spider) == 0);
double F(string q, string name) => NameMatcher.Create(q, m.Query, split: true)?.Score(name) ?? -1;
foreach (var q in new[] { "kumodesuga", "kumodesugananika", "KumoDesuga" }) Check("ファイル 区切り " + q, F(q, Spider) > 0);
Check("ファイル 区切り 空白との組み合わせ", F("kumodesuga 1", Spider) > 0 && F("kumodesuga 2", Spider) == 0);
Check("ファイル 区切った一致は通常の一致より下", F("kumodesuga manga", Spider) is > 0 and < 4 && F("kumodesuga", "蜘蛛ですが.txt") is > 0 and < 4);
Check("ファイル 区切り 無関係", F("kumodesuga", "写真の一覧.txt") == 0);
Check("ファイル 区切れない語だけなら対象外", F("itoi", "糸井.txt") == -1 && F(new string('a', 200), "手紙") == -1);
Check("ファイル 区切り 濁点なしの照合", NameMatcher.Create("tegamisanpuru", m.Query, true, true)!.Score("てかみサンフル.txt") > 0);
Icons();
Index();
Tabs();
return bad;

// 開いているタブは環境によって違うため、件数と時間の表示だけにする
[MethodImpl(MethodImplOptions.NoInlining)]
void Tabs()
{
    foreach (var w in new[] { "bijutsukan", "shokubutsuen", "suizokukan", "memori", "kumodesuga", "manga", "漫画", "github" })
    {
        var sw = Stopwatch.StartNew(); var r = TabSearch.Search(w, m.Query, 8, default);
        Console.WriteLine($"タブ {w}: {r.Count}件 {sw.ElapsedMilliseconds}ms");
    }
}

[MethodImpl(MethodImplOptions.NoInlining)]
void Index()
{
    var index = new FluentIndex();
    foreach (var w in new[] { "tegami", "tegami", "kintai", "shiryou", "kin", "sha", "kaig", "shashin", "keiyaku", "tegami sanpuru", "tegamisanpuru" })
    {
        var sw = Stopwatch.StartNew(); var r = index.Search(w, m.Query, 30, default); long ms = sw.ElapsedMilliseconds;
        int samples = r.Select(x => x.File.FileName).Where(n => n.EndsWith("サンプル.txt")).Distinct().Count();
        Console.WriteLine($"{w}: {r.Count}件 {ms}ms サンプル{samples}");
        if (w.StartsWith("tegami")) Check(w + " でサンプル2種類", samples == 2);
    }
}

[MethodImpl(MethodImplOptions.NoInlining)]
void Icons()
{
    Check("システムドライブは標準のサムネイルのまま", !SlowDriveIcon.IsSlow(Environment.SystemDirectory));
    Check("ネットワークの共有は標準アイコン", SlowDriveIcon.IsSlow(@"\\server\share\a.mp4"));
    foreach (var (name, dir) in new[] { ("a.mp4", false), ("a.unknownext", false), ("noext", false), ("folder", true) })
        using (var icon = SlowDriveIcon.Get(name, dir)) Check($"アイコン {name} {icon?.Width}px", icon is { Width: >= 32 });
}

// UniDic、Mozc、SudachiDict から「読み TAB 語 TAB 語…」の辞書を作る。素材は build-dict.ps1 が用意する
// 使い方: Migemo.DictBuilder <素材のフォルダー> <出力するファイル>

// 単語コストの上限。大きいほど語が増えるが、使う機会の少ない語が中心で、読みの違う一致も増える
const int MaxUniDicCost = 8500, MaxMozcCost = 6500;

string source = args[0];
var entries = new HashSet<(string Reading, string Word)>();

foreach (string line in File.ReadLines(Path.Combine(source, "lex.csv")))
{
    if (line.Contains('"')) continue; // 記号だけの行
    string[] f = line.Split(',');
    if (f.Length != 21) continue;
    string word = f[0], baseForm = f[14], lemma = f[11];
    if (HasKanji(word) && int.Parse(f[3]) <= MaxUniDicCost)
    {
        string? lemmaReading = Reading(f[10]), pronunciation = Reading(f[13]);
        if (lemmaReading != null && word == baseForm) entries.Add((lemmaReading, word));
        else if (pronunciation != null) entries.Add((Spell(pronunciation, lemmaReading), word)); // 活用形には発音しかない
    }
    // 「ユーザー-user」のような見出しから、英単語とカタカナの組を作る
    int hyphen = lemma.IndexOf('-');
    if (hyphen <= 0) continue;
    string kana = lemma[..hyphen], english = lemma[(hyphen + 1)..];
    if (!IsKatakana(kana) || !IsEnglish(english)) continue;
    entries.Add((english.ToLowerInvariant(), kana));
    if (IsKatakana(word) && (word == kana + "ー" || word + "ー" == kana)) entries.Add((english.ToLowerInvariant(), word));
}

for (int i = 0; i < 10; i++)
    foreach (string line in File.ReadLines(Path.Combine(source, "mozc", $"dictionary0{i}.txt")))
    {
        string[] f = line.Split('\t');
        if (f.Length >= 5 && HasKanji(f[4]) && int.Parse(f[3]) <= MaxMozcCost && Reading(f[0]) is { } reading) entries.Add((reading, f[4]));
    }

// 同じグループの英語とカタカナを組にする。展開しない項目、略語でない別語などは素材の区分に従って除く
foreach (var group in File.ReadLines(Path.Combine(source, "synonyms.txt")).Select(l => l.Split(','))
             .Where(f => f.Length == 11 && f[2] != "2" && f[4] != "4" && f[6] != "3").GroupBy(f => (f[0], f[3], f[4], f[5])))
    foreach (string[] english in group.Where(f => f[2] != "1" && IsEnglish(f[8])))
        foreach (string[] kana in group.Where(f => IsKatakana(f[8])))
            entries.Add((english[8].ToLowerInvariant(), kana[8]));

// ここまでに単独で出てこない漢字だけを、単漢字の表で補う
HashSet<string> kanji = entries.Where(e => e.Word.Length == 1).Select(e => e.Word).ToHashSet();
foreach (string[] f in File.ReadLines(Path.Combine(source, "mozc", "single_kanji.tsv")).Select(l => l.Split('\t')))
    if (f.Length == 2 && Reading(f[0]) != null)
        foreach (string c in f[1].EnumerateRunes().Select(r => r.ToString()))
            if (HasKanji(c) && !kanji.Contains(c)) entries.Add((f[0], c));

var lines = entries.Select(e => (e.Reading, Word: e.Word.Normalize())).Distinct()
    .GroupBy(e => e.Reading).OrderBy(g => g.Key, StringComparer.Ordinal)
    .Select(g => g.Key + "\t" + string.Join('\t', g.Select(e => e.Word).Order(StringComparer.Ordinal))).ToList();
File.WriteAllText(args[1], string.Join('\n', lines) + "\n"); // プラグインは読みの順と行末の LF を前提に読む
Console.WriteLine($"{entries.Count:N0} entries, {lines.Count:N0} readings -> {args[1]}");

// ひらがなに直す。かな以外を含む読みは null
static string? Reading(string s)
{
    if (s == "") return null;
    char[] reading = s.Select(c => c is >= 'ァ' and <= 'ヶ' ? (char)(c - 0x60) : c).ToArray();
    return reading.All(c => c is >= 'ぁ' and <= 'ゖ' or 'ー') ? new string(reading) : null;
}

// 発音の「おーきく」を、見出しの読み「おおきい」を手がかりに「おおきく」へ直す
static string Spell(string pronunciation, string? lemma)
{
    char[] s = pronunciation.ToCharArray();
    for (int i = 0; i < s.Length && i < lemma?.Length; i++)
    {
        if (s[i] == lemma[i]) continue;
        if (s[i] == 'ー' && "あいうえお".Contains(lemma[i]) || s[i] == 'ず' && lemma[i] == 'づ' || s[i] == 'じ' && lemma[i] == 'ぢ') s[i] = lemma[i];
        else break;
    }
    return new string(s);
}

static bool HasKanji(string s) => s.Any(c => c is '々' or '〇' or (>= '㐀' and <= '䶿') or (>= '一' and <= '鿿') or (>= '豈' and <= '﫿') || char.IsHighSurrogate(c));
static bool IsKatakana(string s) => s.Any(c => c is >= 'ァ' and <= 'ヶ') && s.All(c => c is (>= 'ァ' and <= 'ヶ') or 'ー' or '・');
static bool IsEnglish(string s) => s.Any(char.IsAsciiLetter) && s.All(c => char.IsAsciiLetter(c) || c is '-' or '\'');

namespace Migemo.Fluent.Plugin;

/// <summary>ローマ字をひらがなに直す。</summary>
public static class Romaji
{
    private const int MaxLength = 64;
    private const int MaxReadings = 64;
    private static readonly Dictionary<string, string> Table = CreateTable();

    /// <summary>考えられる読みをすべて返す。末尾が入力の途中なら、続きを補う（tegam → てがま、てがみ…）。</summary>
    public static IReadOnlyCollection<string> ToHiragana(string romaji)
    {
        var readings = new HashSet<string>();
        if (romaji.Length <= MaxLength) Read(0, "");
        return readings;

        void Read(int i, string kana)
        {
            if (readings.Count >= MaxReadings) return;
            if (i == romaji.Length)
            {
                if (kana != "") readings.Add(kana);
                return;
            }
            char c = romaji[i], next = i + 1 < romaji.Length ? romaji[i + 1] : '\0';
            if (c == 'n' && !IsVowel(next) && next != 'y')
            {
                kana += "ん";
                if (next == '\0')
                {
                    readings.Add(kana);
                    Complete(i, kana[..^1]);
                }
                else if (next == 'n')
                {
                    // onna は「おんな」、kinnen は「きんねん」とも「きんえん」とも読む
                    if (i + 2 < romaji.Length && (IsVowel(romaji[i + 2]) || romaji[i + 2] == 'y')) Read(i + 1, kana);
                    Read(i + 2, kana);
                }
                else Read(next == '\'' ? i + 2 : i + 1, kana);
                return;
            }
            if (c == 'm' && next is 'b' or 'p') // shimbun
            {
                Read(i + 1, kana + "ん");
                return;
            }
            if (char.IsAsciiLetter(c) && !IsVowel(c) && (c == next || c == 't' && next == 'c'))
            {
                Read(i + 1, kana + "っ");
                return;
            }
            for (int length = Math.Min(4, romaji.Length - i); length > 0; length--)
                if (Table.TryGetValue(romaji.Substring(i, length), out string? k))
                {
                    Read(i + length, kana + k);
                    return;
                }
            Complete(i, kana);
        }

        void Complete(int i, string kana)
        {
            string rest = romaji[i..];
            bool canDouble = rest.Length == 1 && rest is not ("n" or "x") && !kana.EndsWith('っ'); // gak → がっこう
            foreach (string k in Table.Where(x => x.Key.StartsWith(rest, StringComparison.Ordinal)).Select(x => x.Value).Distinct())
            {
                readings.Add(kana + k);
                if (canDouble) readings.Add(kana + "っ" + k);
            }
        }
    }

    private static bool IsVowel(char c) => c is 'a' or 'i' or 'u' or 'e' or 'o';

    private static Dictionary<string, string> CreateTable()
    {
        var table = new Dictionary<string, string> { ["xtu"] = "っ", ["xtsu"] = "っ", ["-"] = "ー" };
        void Row(string consonant, params string[] kana)
        {
            for (int i = 0; i < 5; i++)
                if (kana[i] != "") table[consonant + "aiueo"[i]] = kana[i];
        }
        Row("", "あ", "い", "う", "え", "お");
        Row("k", "か", "き", "く", "け", "こ");
        Row("s", "さ", "し", "す", "せ", "そ");
        Row("t", "た", "ち", "つ", "て", "と");
        Row("n", "な", "に", "ぬ", "ね", "の");
        Row("h", "は", "ひ", "ふ", "へ", "ほ");
        Row("m", "ま", "み", "む", "め", "も");
        Row("y", "や", "", "ゆ", "いぇ", "よ");
        Row("r", "ら", "り", "る", "れ", "ろ");
        Row("w", "わ", "うぃ", "う", "うぇ", "を");
        Row("g", "が", "ぎ", "ぐ", "げ", "ご");
        Row("z", "ざ", "じ", "ず", "ぜ", "ぞ");
        Row("d", "だ", "ぢ", "づ", "で", "ど");
        Row("b", "ば", "び", "ぶ", "べ", "ぼ");
        Row("p", "ぱ", "ぴ", "ぷ", "ぺ", "ぽ");
        Row("c", "か", "し", "く", "せ", "こ");
        Row("f", "ふぁ", "ふぃ", "ふ", "ふぇ", "ふぉ");
        Row("j", "じゃ", "じ", "じゅ", "じぇ", "じょ");
        Row("v", "ゔぁ", "ゔぃ", "ゔ", "ゔぇ", "ゔぉ");
        Row("x", "ぁ", "ぃ", "ぅ", "ぇ", "ぉ");
        Row("sh", "しゃ", "し", "しゅ", "しぇ", "しょ");
        Row("ch", "ちゃ", "ち", "ちゅ", "ちぇ", "ちょ");
        Row("ts", "つぁ", "つぃ", "つ", "つぇ", "つぉ");
        Row("th", "てゃ", "てぃ", "てゅ", "てぇ", "てょ");
        Row("dh", "でゃ", "でぃ", "でゅ", "でぇ", "でょ");
        Row("xy", "ゃ", "", "ゅ", "", "ょ");
        foreach (string x in new[] { "kyき", "syし", "tyち", "nyに", "hyひ", "myみ", "ryり", "gyぎ", "zyじ", "jyじ", "dyぢ", "byび", "pyぴ" })
            Row(x[..2], x[2] + "ゃ", x[2] + "ぃ", x[2] + "ゅ", x[2] + "ぇ", x[2] + "ょ");
        return table;
    }
}

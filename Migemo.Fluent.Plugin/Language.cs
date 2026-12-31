using Blast.API.Settings;
using Blast.Core;
using Blast.Core.Objects;

namespace Migemo.Fluent.Plugin;

// 本体はプラグインの文言を翻訳しないため、本体の表示言語に合わせて日本語か英語を選ぶ
internal static class Language
{
    public static bool IsJapanese => FluentSearchLanguage.SelectedLanguage == FluentSearchLanguages.Japanese;

    public static string Pick(string english, string japanese) => IsJapanese ? japanese : english;
}

public sealed class MigemoSettings(SearchApplicationInfo info) : SearchApplicationSettingsPage(info)
{
    // 本体が英語で付ける共通の設定を、標準の検索アプリと同じ言い回しにする
    public void Translate()
    {
        if (!Language.IsJapanese) return;
        Translate(nameof(EnableApplication), "Migemoを使用して検索", "無効にすると、このアプリからの検索結果やタグが表示されなくなります");
        Translate(nameof(SearchTagOnly), "検索タグのみ", "サポートされている検索タグを使用する場合にのみ、このアプリケーションを使用して検索します");
        Translate("Search hotkey", "Migemoを使用した検索のホットキー", "Migemoを使用して検索を開始するためのキーボードショートカット");
        foreach (Setting setting in Settings.Where(s => s.SettingCategoryName == "Application"))
            setting.SettingCategoryName = "アプリケーション";
    }

    private void Translate(string name, string displayedName, string description)
    {
        if (Settings.FirstOrDefault(s => s.SettingName == name) is not { } setting) return;
        setting.DisplayedName = displayedName;
        setting.SettingDescription = description;
    }
}

using STranslate.Helpers;
using System.Windows.Media;

namespace STranslate.Core;

public enum FontPresetMode
{
    Default = 0,
    GoogleSans = 1,
    ClaudeEditorial = 2
}

/// <summary>
/// 提供中英复合字体预设解析（UI 与正文阅读字体分层）。
/// </summary>
public static class FontPresetService
{
    private const string GoogleSansUiAndReading =
        "Source Sans 3, Segoe UI Variable Text, Noto Sans SC, Source Han Sans CN, Microsoft YaHei UI";

    private const string ClaudeUi =
        "Segoe UI Variable Text, Noto Sans SC, Microsoft YaHei UI";

    private const string ClaudeReading =
        "Source Serif 4, Georgia, LXGW WenKai GB Screen, LXGW WenKai Screen, Noto Serif SC, Source Han Serif SC, Microsoft YaHei UI";

    public static (FontFamily UiFont, FontFamily ReadingFont) ResolveFonts(
        FontPresetMode preset,
        string fallbackSingleFont)
    {
        return preset switch
        {
            FontPresetMode.GoogleSans => (
                new FontFamily(GoogleSansUiAndReading),
                new FontFamily(GoogleSansUiAndReading)),
            FontPresetMode.ClaudeEditorial => (
                new FontFamily(ClaudeUi),
                new FontFamily(ClaudeReading)),
            _ => CreateUniformFont(fallbackSingleFont)
        };
    }

    private static (FontFamily UiFont, FontFamily ReadingFont) CreateUniformFont(string fallbackSingleFont)
    {
        var fontName = string.IsNullOrWhiteSpace(fallbackSingleFont)
            ? Win32Helper.GetSystemDefaultFont()
            : fallbackSingleFont;
        var font = new FontFamily(fontName);
        return (font, font);
    }
}

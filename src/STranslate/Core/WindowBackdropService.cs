using iNKORE.UI.WPF.Modern;
using iNKORE.UI.WPF.Modern.Controls.Helpers;
using iNKORE.UI.WPF.Modern.Helpers.Styles;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Media;

namespace STranslate.Core;

public enum WindowBackdropMode
{
    Auto = 0,
    Acrylic = 1,
    AcrylicAlwaysOn = 5,
    Mica = 2,
    MicaAlt = 3,
    None = 4
}

/// <summary>
/// 统一管理窗口原生 DWM 背景材质与玻璃表面资源令牌。
/// </summary>
public static class WindowBackdropService
{
    private const string PersonalizeRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static bool IsSystemBackdropSupported => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621);

    public static bool IsTransparencyEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeRegistryPath);
            if (key?.GetValue("EnableTransparency") is int value)
                return value != 0;
        }
        catch
        {
            // Ignore registry read failures and assume transparency is enabled.
        }

        return true;
    }

    public static BackdropType ResolveBackdrop(Window window, WindowBackdropMode mode)
    {
        if (!IsTransparencyEnabled())
            return BackdropType.None;

        if (mode == WindowBackdropMode.AcrylicAlwaysOn)
            return BackdropType.Acrylic10;

        if (!IsSystemBackdropSupported)
            return BackdropType.None;

        return mode switch
        {
            WindowBackdropMode.Acrylic => BackdropType.Acrylic,
            WindowBackdropMode.Mica => BackdropType.Mica,
            WindowBackdropMode.MicaAlt => BackdropType.Tabbed,
            WindowBackdropMode.None => BackdropType.None,
            _ => ResolveAutoBackdrop(window)
        };
    }

    private static BackdropType ResolveAutoBackdrop(Window window)
    {
        return window.GetType().Name switch
        {
            "OcrWindow" or "PromptEditWindow" or "SharedPromptEditWindow" => BackdropType.Acrylic,
            "MainWindow" => BackdropType.Tabbed,
            _ => BackdropType.Mica
        };
    }

    public static void ApplyToWindow(Window window, WindowBackdropMode mode)
    {
        if (!WindowHelper.GetUseModernWindowStyle(window))
            return;

        WindowHelper.SetSystemBackdropType(window, ResolveBackdrop(window, mode));
    }

    public static bool IsDarkTheme(ElementTheme colorScheme)
    {
        return colorScheme switch
        {
            ElementTheme.Dark => true,
            ElementTheme.Light => false,
            _ => ThemeManager.Current.ActualApplicationTheme == ApplicationTheme.Dark
        };
    }

    public static void UpdateGlassTokens(WindowBackdropMode mode, ElementTheme colorScheme)
    {
        if (Application.Current is not { } app)
            return;

        var isDark = IsDarkTheme(colorScheme);
        var hasGlass = IsSystemBackdropSupported && IsTransparencyEnabled() && mode != WindowBackdropMode.None;

        var (cardHex, subtleHex, borderHex, dividerHex) = (isDark, hasGlass) switch
        {
            (false, true) => ("#D2FFFFFF", "#A6FFFFFF", "#16000000", "#0E000000"),
            (true, true) => ("#D9242424", "#B3222222", "#1AFFFFFF", "#12FFFFFF"),
            (false, false) => ("#FFFFFFFF", "#FFF7F7F7", "#1A000000", "#14000000"),
            (true, false) => ("#FF2B2B2B", "#FF242424", "#1FFFFFFF", "#16FFFFFF")
        };

        SetBrushResource(app.Resources, "STGlassCardBackground", cardHex);
        SetBrushResource(app.Resources, "STGlassSubtleBackground", subtleHex);
        SetBrushResource(app.Resources, "STGlassCardBorderBrush", borderHex);
        SetBrushResource(app.Resources, "STGlassDividerBrush", dividerHex);
    }

    public static void ApplyAll(WindowBackdropMode mode, ElementTheme colorScheme)
    {
        UpdateGlassTokens(mode, colorScheme);

        if (Application.Current is not { } app)
            return;

        foreach (Window window in app.Windows)
        {
            ApplyToWindow(window, mode);
        }
    }

    private static void SetBrushResource(ResourceDictionary resources, string key, string colorHex)
    {
        var color = (Color)ColorConverter.ConvertFromString(colorHex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        resources[key] = brush;
    }
}

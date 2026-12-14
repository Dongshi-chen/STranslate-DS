<div align="center">

<p>
  <img align="center" alt="STranslate-DS" width="160" src="./images/favicon.svg" />
</p>

<h1 align="center">STranslate-DS</h1>

<p>
  <a href="./LICENSE"><img alt="License" src="https://img.shields.io/github/license/Dongshi-chen/STranslate-DS" /></a>
  <a href="https://github.com/Dongshi-chen/STranslate-DS/releases"><img alt="Version" src="https://img.shields.io/badge/version-v2.0.13-blue" /></a>
</p>

<p><strong>English</strong> | <a href="./README_ZH.md">简体中文</a></p>

<p>A lightweight, refined Windows translation &amp; OCR desktop utility customized from <strong>STranslate (v2.0.12)</strong> (WPF / .NET 10).</p>

</div>

---

## ✨ What's New & Changed (over upstream v2.0.12)

- **Direct Microsoft Edge TTS Plugin (`Antigravity-New TTS`)**: Connects directly to Microsoft's official Edge Read Aloud WebSocket endpoint (`Sec-MS-GEC v2`, no third-party relay), with dynamic `xml:lang` extraction, default `en-US-AriaNeural`, and preset English voices.
- **Prompt Renaming**: Added a Rename button, context menu item, `F2` shortcut, and right-panel prompt name editor to `PromptEditWindow`.
- **Airy Glass UI & Always-On Acrylic**: Centralized glass surface & corner-radius tokens with live switching across `Smart Auto`, `Acrylic`, `Always-On Acrylic`, `Mica`, `Mica Alt`, and `Solid (None)` (including Win11/transparency fallbacks).
- **Composite CJK/Latin Font Presets**: Choose between `Default`, `Modern Sans (Google Style)`, and `Editorial Reading (Claude Style)` (clean sans UI + serif/WenKai reading text).
- **Clean About Page**: Removed the donate button while keeping original author copyright and project acknowledgments intact.

## 🛠️ Build & Run

- **Requirements**: Windows 10 / 11, [.NET 10 SDK](https://dotnet.microsoft.com/)
- **Build**:
  ```powershell
  dotnet build .\src\STranslate.slnx -c Release
  ```
- **Output**:
  - App binary: `src\.artifacts\Release\STranslate.exe`
  - Standalone Edge TTS plugin: `src\.artifacts\Release\Plugins\STranslate.Plugin.Tts.AntigravityEdge\`

> For general usage and plugin docs, see the upstream documentation: [stranslate.zggsong.com](https://stranslate.zggsong.com)

## 🙏 Credits & License

- Built upon **[STranslate](https://github.com/STranslate/STranslate)** by [@zggsong](https://github.com/zggsong) and all upstream contributors.
- Licensed under the **[MIT License](./LICENSE)**.

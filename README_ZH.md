<div align="center">

<p>
  <img align="center" alt="STranslate-DS" width="160" src="./images/favicon.svg" />
</p>

<h1 align="center">STranslate-DS</h1>

<p>
  <a href="./LICENSE"><img alt="License" src="https://img.shields.io/github/license/Dongshi-chen/STranslate-DS" /></a>
  <a href="https://github.com/Dongshi-chen/STranslate-DS/releases"><img alt="Version" src="https://img.shields.io/badge/version-v2.0.13-blue" /></a>
</p>

<p><a href="./README.md">English</a> | <strong>简体中文</strong></p>

<p>基于 <strong>STranslate (v2.0.12)</strong> 定制的轻量、高颜值桌面端翻译与 OCR 工具（WPF / .NET 10）。</p>

</div>

---

## ✨ 新增与修改（相比上游 v2.0.12）

- **直连微软 Edge TTS 插件（`Antigravity-New TTS`）**：不依赖第三方中转，直连微软官方 Edge Read Aloud 接口（支持 `Sec-MS-GEC v2`）；默认音色 `en-US-AriaNeural`，内置多款英文女声下拉切换，`xml:lang` 随音色动态提取。
- **提示词改名完善**：提示词编辑窗口支持按钮、右键菜单、`F2` 快捷键及右侧「提示词名称」输入框直接重命名。
- **轻盈玻璃界面与常驻毛玻璃**：统一卡片圆角与分层半透明质感，支持在「通用设置」实时切换 `智能推荐` / `毛玻璃 (Acrylic)` / `常驻毛玻璃 (Acrylic 常亮)` / `云母` / `云母增强` / `纯色`，并含 Win11 与透明开关自动兜底。
- **中英复合字体预设**：支持 `系统默认`、`现代无衬线（Google 风）` 与 `优雅书卷正文（Claude 风）`（UI 保持无衬线，正文使用衬线 / 霞鹜文楷等高可读性复合字体）。
- **精简关于页**：移除赞助入口，完整保留原作者版权信息与开源致谢。

## 🛠️ 本地构建与使用

- **环境要求**：Windows 10 / 11、[.NET 10 SDK](https://dotnet.microsoft.com/)
- **编译命令**：
  ```powershell
  dotnet build .\src\STranslate.slnx -c Release
  ```
- **运行产物**：
  - 主程序：`src\.artifacts\Release\STranslate.exe`
  - 独立 Edge TTS 插件目录：`src\.artifacts\Release\Plugins\STranslate.Plugin.Tts.AntigravityEdge\`

> 完整基础功能与插件体系说明可参考上游文档：[stranslate.zggsong.com](https://stranslate.zggsong.com)

## 🙏 致谢与协议

- 本项目基于开源项目 **[STranslate](https://github.com/STranslate/STranslate)**（原作者 [@zggsong](https://github.com/zggsong)）进行二次定制与功能增强，感谢原作者及所有贡献者的付出。
- 基于 **[MIT License](./LICENSE)** 开源。

## v2.0.13（基于上游 v2.0.12 定制）

### 新增
- **独立 TTS 插件 `Antigravity-New TTS`**（`STranslate.Plugin.Tts.AntigravityEdge`）：直连微软官方 Edge Read Aloud WebSocket 接口（实现 `Sec-MS-GEC v2` 校验与时钟偏移自动校准），`xml:lang` 随音色名动态提取，默认音色 `en-US-AriaNeural` 并内置常用英文女声下拉预设（`en-US-AvaNeural`、`en-GB-SoniaNeural`、`en-US-JennyNeural`、`en-GB-LibbyNeural`）。
- **提示词列表重命名能力**：在提示词编辑弹窗新增「重命名」按钮、列表右键菜单、`F2` 快捷键以及右侧「提示词名称」实时输入框，保存时自动裁剪空白并兜底空名称。
- **玻璃质感与窗口背景材质系统**：新增 `GlassTokens` 统一圆角与分层半透明画刷，以及 `WindowBackdropService` 支持在「通用设置」中实时切换 6 档窗口材质（`智能推荐` / `毛玻璃 Acrylic` / `常驻毛玻璃 Acrylic 常亮` / `云母 Mica` / `云母增强 Mica Alt` / `纯色 None`），内置 Win11 版本与系统透明开关自动回退兜底。
- **中英复合字体风格预设**：在「通用设置」新增「字体风格预设」（`系统默认` / `现代无衬线 Google 风` / `优雅书卷正文 Claude 风`），实现 UI 与正文阅读字体分层。

### 调整
- 移除「关于」页面的赞助按钮，完整保留原作者版权声明（`© 2020 zggsong & STranslate Contributors`）与开源致谢。

---

## v2.0.12（上游基准）

- 添加：常规设置新增「优先使用 UI Automation 取词」开关，默认开启 #844
- 修复：HTTP 日志脱敏、长按截图翻译快捷键触发、文本替换差异高亮异常 #835 #846 #843
- 上游变更记录：[v2.0.11...v2.0.12](https://github.com/STranslate/STranslate/compare/v2.0.11...v2.0.12)

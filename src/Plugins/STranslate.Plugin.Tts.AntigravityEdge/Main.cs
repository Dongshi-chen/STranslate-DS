using STranslate.Plugin.Tts.AntigravityEdge.View;
using STranslate.Plugin.Tts.AntigravityEdge.ViewModel;
using System.Windows.Controls;

namespace STranslate.Plugin.Tts.AntigravityEdge;

public class Main : ITtsPlugin
{
    private readonly EdgeTtsClient _client = new();
    private Control? _settingUi;
    private SettingsViewModel? _viewModel;
    private Settings Settings { get; set; } = null!;
    private IPluginContext Context { get; set; } = null!;

    public Control GetSettingUI()
    {
        _viewModel ??= new SettingsViewModel(Context, Settings);
        _settingUi ??= new SettingsView { DataContext = _viewModel };
        return _settingUi;
    }

    public void Init(IPluginContext context)
    {
        Context = context;
        Settings = context.LoadSettingStorage<Settings>();
    }

    public void Dispose() => _viewModel?.Dispose();

    public async Task PlayAudioAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        var voice = string.IsNullOrWhiteSpace(Settings.Voice)
            ? "en-US-AriaNeural"
            : Settings.Voice.Trim();

        var audioBytes = await _client.SynthesizeAsync(
            text,
            voice,
            Settings.Speed,
            Settings.Pitch,
            cancellationToken);

        await Context.AudioPlayer.PlayAsync(audioBytes, cancellationToken);
    }
}

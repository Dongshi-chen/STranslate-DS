using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace STranslate.Plugin.Tts.AntigravityEdge.ViewModel;

public partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly IPluginContext _context;
    private readonly Settings _settings;

    public ObservableCollection<string> PresetVoices { get; } =
    [
        "en-US-AriaNeural",
        "en-US-AvaNeural",
        "en-GB-SoniaNeural",
        "en-US-JennyNeural",
        "en-GB-LibbyNeural"
    ];

    [ObservableProperty]
    public partial string Voice { get; set; }

    [ObservableProperty]
    public partial double Speed { get; set; }

    [ObservableProperty]
    public partial int Pitch { get; set; }

    public SettingsViewModel(IPluginContext context, Settings settings)
    {
        _context = context;
        _settings = settings;

        Voice = string.IsNullOrWhiteSpace(settings.Voice) ? "en-US-AriaNeural" : settings.Voice;
        Speed = settings.Speed;
        Pitch = settings.Pitch;

        PropertyChanged += OnPropertyChanged;
    }

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(Voice):
                _settings.Voice = Voice;
                break;
            case nameof(Speed):
                _settings.Speed = Math.Round(Speed, 1);
                break;
            case nameof(Pitch):
                _settings.Pitch = Pitch;
                break;
        }

        _context.SaveSettingStorage<Settings>();
    }

    public void Dispose()
    {
        PropertyChanged -= OnPropertyChanged;
    }
}

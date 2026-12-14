namespace STranslate.Plugin.Tts.AntigravityEdge;

public class Settings
{
    public string Voice { get; set; } = "en-US-AriaNeural";

    /// <summary>
    /// 语速 (0.5 - 2.0)
    /// </summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>
    /// 音调 (-50 到 50 Hz)
    /// </summary>
    public int Pitch { get; set; } = 0;
}

namespace Pulso.Contracts;

public sealed record BrowserVideoSample
{
    public int Version { get; init; } = 1;
    public int BrowserProcessId { get; init; }
    public int NativeHostProcessId { get; init; }
    public bool Focused { get; init; }
    public bool HasVideo { get; init; }
    public bool Paused { get; init; }
    public double? VideoFps { get; init; }
    public FrameTimePoint[] FrameTimes { get; init; } = [];
    public string VideoSource { get; init; } = "";
}

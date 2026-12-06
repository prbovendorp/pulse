using System.Diagnostics;
using Pulso.Contracts;

namespace Pulso.App;

internal sealed class FrameTimePlayback(Func<double>? clock = null)
{
    private readonly Func<double> clock = clock ?? (() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency);
    private TelemetrySnapshot? accepted;
    private double receivedAt;
    private double delay;

    public FrameTimePoint[] Points { get; private set; } = [];
    public double AgeShift => Math.Max(0, this.clock() - receivedAt) - delay;
    public bool HasFrames => Points.Length >= 2 && this.clock() - receivedAt < 2.5;

    public void Accept(TelemetrySnapshot? snapshot)
    {
        if (ReferenceEquals(accepted, snapshot))
        {
            return;
        }
        accepted = snapshot;
        receivedAt = this.clock();
        delay = snapshot?.FrameTimeSource.StartsWith("video:", StringComparison.Ordinal) == true ? 0.6 : 0.25;
        Points = (snapshot?.FrameTimes ?? []).Where(point => double.IsFinite(point.AgeSeconds) &&
            point.AgeSeconds is >= 0 and <= 10 && double.IsFinite(point.Milliseconds) && point.Milliseconds > 0)
            .Take(200).OrderByDescending(point => point.AgeSeconds).ToArray();
    }
}

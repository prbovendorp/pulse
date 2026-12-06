using Pulso.Contracts;

namespace Pulso.Service;

// Each swap chain has its own window: summing them would inflate the FPS.
internal sealed class FrameWindow
{
    private readonly Dictionary<string, Queue<double>> chains = new();
    private readonly Dictionary<string, double> lastTimes = new();
    private int processId;
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private double lastFrameTime;
    private DateTimeOffset lastArrival;
    private string? selectedChain;
    public bool GraphEnabled { get; set; }

    public void SelectProcess(int selectedProcessId)
    {
        if (selectedProcessId == processId)
        {
            return;
        }

        processId = selectedProcessId;
        chains.Clear();
        lastTimes.Clear();
        lastFrameTime = 0;
        lastArrival = default;
        selectedChain = null;
    }

    public void Add(int frameProcessId, string swapChain, double timestamp)
    {
        if (frameProcessId != processId || !double.IsFinite(timestamp))
        {
            return;
        }

        if (!chains.TryGetValue(swapChain, out Queue<double>? frames))
        {
            if (chains.Count >= 64)
            {
                return;
            }

            frames = new Queue<double>();
            chains.Add(swapChain, frames);
        }

        // Ignore duplicate/out-of-order events and cap storage even for uncapped games.
        if (lastTimes.TryGetValue(swapChain, out double previous) && timestamp <= previous)
        {
            return;
        }

        frames.Enqueue(timestamp);
        lastTimes[swapChain] = timestamp;
        lastFrameTime = Math.Max(lastFrameTime, timestamp);
        lastArrival = DateTimeOffset.UtcNow;
        Prune(frames, lastFrameTime, GraphEnabled ? 10.1 : 1.1);
    }

    public double? Read()
    {
        if (DateTimeOffset.UtcNow - lastArrival > TimeSpan.FromSeconds(2))
        {
            return null;
        }

        double? highest = null;
        string? bestChain = null;

        foreach ((string chain, Queue<double> frames) in chains)
        {
            Prune(frames, lastFrameTime, GraphEnabled ? 10.1 : 1.1);
            double[] recent = frames.Where(time => time >= lastFrameTime - 1).ToArray();

            if (recent.Length < 3)
            {
                continue;
            }

            double elapsed = recent[^1] - recent[0];

            if (elapsed >= 0.2)
            {
                double rate = (recent.Length - 1) / elapsed;
                if (!highest.HasValue || rate > highest.Value)
                {
                    highest = rate;
                    bestChain = chain;
                }
            }
        }

        selectedChain = bestChain;
        return highest;
    }

    public (FrameTimePoint[] Points, string Source) ReadFrameTimes()
    {
        if (!GraphEnabled || selectedChain is null ||
            DateTimeOffset.UtcNow - lastArrival > TimeSpan.FromSeconds(2))
        {
            return ([], "");
        }

        double[] times = chains[selectedChain].ToArray();
        double now = lastFrameTime + Math.Max(0, (DateTimeOffset.UtcNow - lastArrival).TotalSeconds);
        List<FrameTimePoint> points = new();
        for (int index = 1; index < times.Length; index++)
        {
            double age = now - times[index];
            if (age is >= 0 and < 10)
            {
                points.Add(new FrameTimePoint(age, (times[index] - times[index - 1]) * 1000));
            }
        }

        // Keep extrema in each 100 ms column: brief stalls must survive reduction.
        FrameTimePoint[] reduced = points.GroupBy(point => (int)(point.AgeSeconds * 10))
            .SelectMany(group => new[] { group.MinBy(point => point.Milliseconds)!, group.MaxBy(point => point.Milliseconds)! })
            .Distinct().OrderByDescending(point => point.AgeSeconds).ToArray();
        return (reduced, $"present:{processId}:{selectedChain}");
    }

    private static void Prune(Queue<double> frames, double now, double seconds)
    {
        while (frames.Count > 0 && (frames.Peek() < now - seconds || frames.Count > 20000))
        {
            frames.Dequeue();
        }
    }
}

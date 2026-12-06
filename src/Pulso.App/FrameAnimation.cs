namespace Pulso.App;

internal sealed class FrameAnimation : IDisposable
{
    public const int TargetFramesPerSecond = 30;
    private readonly Control owner;
    private readonly Action frame;
    private readonly System.Threading.Timer timer;
    private int pending;
    private bool enabled;
    private bool disposed;

    public FrameAnimation(Control owner, Action frame)
    {
        this.owner = owner;
        this.frame = frame;
        timer = new System.Threading.Timer(QueueFrame, null, Timeout.Infinite, Timeout.Infinite);
    }

    public bool Enabled
    {
        get => Volatile.Read(ref enabled);
        set
        {
            if (disposed || value == Enabled)
            {
                return;
            }
            Volatile.Write(ref enabled, value);
            TimeSpan interval = TimeSpan.FromSeconds(1.0 / TargetFramesPerSecond);
            timer.Change(value ? TimeSpan.Zero : Timeout.InfiniteTimeSpan,
                value ? interval : Timeout.InfiniteTimeSpan);
        }
    }

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private void QueueFrame(object? state)
    {
        if (!Enabled || Interlocked.CompareExchange(ref pending, 1, 0) != 0)
        {
            return;
        }
        try
        {
            if (owner.IsDisposed || !owner.IsHandleCreated)
            {
                Interlocked.Exchange(ref pending, 0);
                return;
            }
            owner.BeginInvoke(() =>
            {
                try
                {
                    if (Enabled && !owner.IsDisposed)
                    {
                        frame();
                    }
                }
                finally
                {
                    Interlocked.Exchange(ref pending, 0);
                }
            });
        }
        catch (InvalidOperationException)
        {
            Interlocked.Exchange(ref pending, 0);
        }
    }

    public void Dispose()
    {
        Enabled = false;
        disposed = true;
        timer.Dispose();
    }
}

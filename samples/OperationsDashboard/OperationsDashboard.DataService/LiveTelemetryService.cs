namespace OperationsDashboard.DataService;

/// <summary>One shared 20 Hz source; disposing the service stops its pulse and subscribers.</summary>
public sealed class LiveTelemetryService : IDisposable, IObserver<long>
{
    private readonly object _gate = new();
    private readonly List<IObserver<TelemetryFrame>> _observers = [];
    private readonly TelemetryGenerator _generator;
    private readonly int _sensorCount;
    private readonly IDisposable _pulse;
    private bool _disposed;
    public LiveTelemetryService(int sensorCount = 64, int seed = 1729)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sensorCount);
        _sensorCount = sensorCount;
        _generator = new(seed);
        Frames = new ReactiveUI.Primitives.AnonymousSignal<TelemetryFrame>(Subscribe);
        _pulse = ReactiveUI.Primitives.Signals.Signal.Pulse(TimeSpan.FromMilliseconds(50)).Subscribe(this);
    }
    public IObservable<TelemetryFrame> Frames { get; }
    private Subscription Subscribe(IObserver<TelemetryFrame> observer)
    {
        lock (_gate) { ObjectDisposedException.ThrowIf(_disposed, this); _observers.Add(observer); }
        return new Subscription(this, observer);
    }
    public void OnNext(long value)
    {
        lock (_gate)
        {
            if (_disposed) return;
            var frame = _generator.CreateFrame(value, _sensorCount);
            foreach (var observer in _observers.ToArray()) observer.OnNext(frame);
        }
    }
    public void OnCompleted() { }
    public void OnError(Exception error) { lock (_gate) foreach (var observer in _observers.ToArray()) observer.OnError(error); }
    public void Dispose()
    {
        lock (_gate) { if (_disposed) return; _disposed = true; _observers.Clear(); }
        _pulse.Dispose();
    }
    private sealed class Subscription(LiveTelemetryService owner, IObserver<TelemetryFrame> observer) : IDisposable
    {
        private int _disposed;
        public void Dispose() { if (Interlocked.Exchange(ref _disposed, 1) == 0) lock (owner._gate) owner._observers.Remove(observer); }
    }
}


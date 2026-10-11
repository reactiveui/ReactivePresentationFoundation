namespace OperationsDashboard.DataService;

public readonly record struct SensorReading(int Id, double Load, double Temperature, double Latency, bool IsAlarm);
public sealed record TelemetryFrame(long Sequence, DateTimeOffset Timestamp, SensorReading[] Readings);

/// <summary>Creates repeatable frames independent of wall clock, random state and scheduling.</summary>
public sealed class TelemetryGenerator(int seed = 1729)
{
    public static DateTimeOffset Epoch { get; } = new(2026, 10, 11, 12, 0, 0, TimeSpan.Zero);
    public TelemetryFrame CreateFrame(long sequence, int sensorCount = 64)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sequence);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sensorCount);
        var readings = new SensorReading[sensorCount];
        for (var i = 0; i < sensorCount; i++)
        {
            var wave = Math.Sin((sequence + i * 17 + seed) * 0.035);
            var load = 45 + wave * 34;
            var temperature = 48 + Math.Cos((sequence + i * 11 + seed) * 0.021) * 21;
            readings[i] = new(i, load, temperature, 6 + (1 + wave) * 12, temperature > 64 || load > 75);
        }
        return new(sequence, Epoch.AddMilliseconds(sequence * 50), readings);
    }
    public TelemetryFrame[] CreateBatch(int frames, int sensorCount = 64)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(frames);
        var result = new TelemetryFrame[frames];
        for (var i = 0; i < frames; i++) result[i] = CreateFrame(i, sensorCount);
        return result;
    }
}

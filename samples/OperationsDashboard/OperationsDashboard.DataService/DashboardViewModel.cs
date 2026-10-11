using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using OperationsDashboard.DataService;
namespace OperationsDashboard.App;

public sealed class DashboardViewModel : INotifyPropertyChanged
{
    private string _search = "";
    private string _operatorName = "Morgan Chen";
    private bool _alarmsOnly;
    private bool _paused;
    private double _alarmThreshold = 64;
    public DashboardViewModel(int sensorCount = 64, int materializedRowLimit = 6)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sensorCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(materializedRowLimit);
        MaterializedRowLimit = materializedRowLimit;
        for (var i = 0; i < sensorCount; i++) Sensors.Add(new(i));
        ApplyFrame(new TelemetryGenerator().CreateFrame(0, sensorCount));
        RefreshFilter();
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<SensorViewModel> Sensors { get; } = [];
    public ObservableCollection<SensorViewModel> VisibleSensors { get; } = [];
    public ObservableCollection<string> History { get; } = [];
    public string Search { get => _search; set { if (_search == value) return; _search = value; RefreshFilter(); Changed(nameof(Search)); } }
    public string OperatorName { get => _operatorName; set { _operatorName = value; Changed(nameof(OperatorName)); Changed(nameof(OperatorSummary)); } }
    public bool AlarmsOnly { get => _alarmsOnly; set { if (_alarmsOnly == value) return; _alarmsOnly = value; RefreshFilter(); Changed(nameof(AlarmsOnly)); Changed(nameof(ShowAllAssets)); } }
    public bool ShowAllAssets { get => !AlarmsOnly; set => AlarmsOnly = !value; }
    public bool Paused { get => _paused; set { _paused = value; Changed(nameof(Paused)); Changed(nameof(StreamStatus)); } }
    public double AlarmThreshold
    {
        get => _alarmThreshold;
        set
        {
            if (_alarmThreshold == value) return;
            _alarmThreshold = value;
            var alarms = 0;
            foreach (var sensor in Sensors)
            {
                sensor.Reclassify(value);
                if (sensor.IsAlarm) alarms++;
            }
            AlarmCount = alarms.ToString(CultureInfo.InvariantCulture);
            if (AlarmsOnly) RefreshFilter();
            Changed(nameof(AlarmCount));
            Changed(nameof(SelectedStatus));
            Changed(nameof(AlarmThreshold));
        }
    }
    public string OperatorSummary => $"On shift · {OperatorName}";
    public string StreamStatus => Paused ? "PAUSED · snapshot held" : "LIVE · 20 Hz telemetry";
    public string Clock { get; private set; } = "";
    public int MaterializedRowLimit { get; }
    public int MatchingSensorCount => Sensors.Count(s => (!AlarmsOnly || s.IsAlarm) && s.Name.Contains(Search, StringComparison.OrdinalIgnoreCase));
    public int MaterializedRowCount => VisibleSensors.Count;
    public string FleetSummary => $"{Sensors.Count} assets / {MatchingSensorCount} matches / {MaterializedRowCount} materialized";
    public string Throughput { get; private set; } = "";
    public string AverageLoad { get; private set; } = "";
    public string Temperature { get; private set; } = "";
    public string AlarmCount { get; private set; } = "";
    public double LoadValue { get; private set; }
    public string SelectedAsset => Sensors[0].Name;
    public string SelectedTemperature => Sensors[0].Temperature;
    public string SelectedLatency => Sensors[0].Latency;
    public string SelectedStatus => Sensors[0].Status;
    public long AppliedFrames { get; private set; }
    public long LastSequence { get; private set; }
    public void ApplyFrame(TelemetryFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (Paused) return;
        if (frame.Readings.Length != Sensors.Count) throw new ArgumentException("Frame sensor count must match the dashboard.", nameof(frame));
        var load = 0.0; var temperature = 0.0; var alarms = 0;
        for (var i = 0; i < Sensors.Count; i++)
        {
            var reading = frame.Readings[i];
            Sensors[i].Apply(reading, AlarmThreshold);
            load += reading.Load; temperature += reading.Temperature;
            if (Sensors[i].IsAlarm) alarms++;
        }
        LoadValue = load / Sensors.Count;
        AverageLoad = LoadValue.ToString("F1", CultureInfo.InvariantCulture) + " %";
        Temperature = (temperature / Sensors.Count).ToString("F1", CultureInfo.InvariantCulture) + " °C";
        AlarmCount = alarms.ToString(CultureInfo.InvariantCulture);
        Throughput = (Sensors.Count * 20).ToString("N0", CultureInfo.InvariantCulture) + " / sec";
        Clock = frame.Timestamp.ToString("HH:mm:ss.fff 'UTC'", CultureInfo.InvariantCulture);
        LastSequence = frame.Sequence; AppliedFrames++;
        if (frame.Sequence % 20 == 0)
        {
            History.Insert(0, $"{Clock}  ·  {alarms} alarms  ·  mean {AverageLoad}");
            if (History.Count > 10) History.RemoveAt(10);
        }
        if (AlarmsOnly) RefreshFilter();
        foreach (var property in new[] { nameof(LoadValue), nameof(AverageLoad), nameof(Temperature), nameof(AlarmCount), nameof(Throughput), nameof(Clock), nameof(SelectedTemperature), nameof(SelectedLatency), nameof(SelectedStatus), nameof(AppliedFrames) }) Changed(property);
    }
    public void Acknowledge() { History.Insert(0, $"ACK · {OperatorName} reviewed active alerts"); if (History.Count > 10) History.RemoveAt(10); }
    private void RefreshFilter()
    {
        var wanted = Sensors.Where(s => (!AlarmsOnly || s.IsAlarm) && s.Name.Contains(Search, StringComparison.OrdinalIgnoreCase)).Take(MaterializedRowLimit).ToArray();
        if (!VisibleSensors.SequenceEqual(wanted))
        {
            VisibleSensors.Clear(); foreach (var sensor in wanted) VisibleSensors.Add(sensor);
            Changed(nameof(MaterializedRowCount));
        }
        Changed(nameof(FleetSummary));
        Changed(nameof(MatchingSensorCount));
    }
    private void Changed(string name) => PropertyChanged?.Invoke(this, new(name));
}
public sealed class SensorViewModel(int id) : INotifyPropertyChanged
{
    private SensorReading _reading;
    public event PropertyChangedEventHandler? PropertyChanged;
    public int Id { get; } = id;
    public string Name { get; } = $"EDGE-{id + 1:000} · {(id % 3 == 0 ? "London" : id % 3 == 1 ? "Frankfurt" : "Dublin")}";
    public string Load { get; private set; } = "";
    public string Temperature { get; private set; } = "";
    public string Latency { get; private set; } = "";
    public bool IsAlarm { get; private set; }
    public string Status => IsAlarm ? "ATTENTION" : "HEALTHY";
    public void Apply(SensorReading reading, double threshold)
    {
        _reading = reading;
        Load = reading.Load.ToString("F1", CultureInfo.InvariantCulture) + " %";
        Temperature = reading.Temperature.ToString("F1", CultureInfo.InvariantCulture) + " °C";
        Latency = reading.Latency.ToString("F1", CultureInfo.InvariantCulture) + " ms";
        IsAlarm = reading.Temperature > threshold || reading.Load > 75;
        foreach (var property in new[] { nameof(Load), nameof(Temperature), nameof(Latency), nameof(IsAlarm), nameof(Status) }) PropertyChanged?.Invoke(this, new(property));
    }
    internal void Reclassify(double threshold)
    {
        var isAlarm = _reading.Temperature > threshold || _reading.Load > 75;
        if (IsAlarm == isAlarm) return;
        IsAlarm = isAlarm;
        PropertyChanged?.Invoke(this, new(nameof(IsAlarm)));
        PropertyChanged?.Invoke(this, new(nameof(Status)));
    }
}

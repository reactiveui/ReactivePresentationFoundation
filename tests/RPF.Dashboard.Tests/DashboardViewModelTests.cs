// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Tests;

/// <summary>Verifies live dashboard state independently of its rendering backend.</summary>
public sealed class DashboardViewModelTests
{
    /// <summary>The telemetry fixture size.</summary>
    private const int SensorCount = 16;

    /// <summary>The sequence before pausing.</summary>
    private const long BeforePause = 5;

    /// <summary>The sequence while paused.</summary>
    private const long WhilePaused = 6;

    /// <summary>The sequence after resuming.</summary>
    private const long AfterPause = 7;

    /// <summary>The larger searchable fleet size.</summary>
    private const int FleetSize = 64;

    /// <summary>The visible row budget.</summary>
    private const int RowLimit = 3;

    /// <summary>The expected London fleet subset.</summary>
    private const int LondonCount = 22;

    /// <summary>Pause preserves the visible frame until telemetry resumes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ApplyFramePausePreservesSnapshot()
    {
        var model = new DashboardViewModel(SensorCount);
        var generator = new TelemetryGenerator();
        model.ApplyFrame(generator.CreateFrame(BeforePause, SensorCount));
        var load = model.LoadValue;
        model.Paused = true;
        model.ApplyFrame(generator.CreateFrame(WhilePaused, SensorCount));
        await Assert.That(model.LastSequence).IsEqualTo(BeforePause);
        await Assert.That(model.LoadValue).IsEqualTo(load);
        model.Paused = false;
        model.ApplyFrame(generator.CreateFrame(AfterPause, SensorCount));
        await Assert.That(model.LastSequence).IsEqualTo(AfterPause);
    }

    /// <summary>Filtering retains stable sensor objects and counts all matching rows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SearchMatchesCaseInsensitivelyAndLimitsRows()
    {
        var model = new DashboardViewModel(FleetSize, RowLimit) { Search = "london" };
        await Assert.That(model.MatchingSensorCount).IsEqualTo(LondonCount);
        await Assert.That(model.MaterializedRowCount).IsEqualTo(RowLimit);
        foreach (var sensor in model.VisibleSensors)
        {
            await Assert.That(ReferenceEquals(sensor, model.Sensors[sensor.Id])).IsTrue();
        }

        model.Search = "no matching asset";
        await Assert.That(model.MaterializedRowCount).IsEqualTo(0);
    }

    /// <summary>Alarm filtering follows updated telemetry and threshold settings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ApplyFrameRefreshesAlarmFilter()
    {
        var model = new DashboardViewModel(SensorCount, SensorCount) { AlarmsOnly = true, AlarmThreshold = 0 };
        model.ApplyFrame(new TelemetryGenerator().CreateFrame(AfterPause, SensorCount));
        await Assert.That(model.VisibleSensors.Count).IsEqualTo(SensorCount);
        foreach (var sensor in model.VisibleSensors)
        {
            await Assert.That(sensor.IsAlarm).IsTrue();
        }
    }

    /// <summary>The two fleet filter choices share one state and notify both bindings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FleetFilterChoicesStayComplementary()
    {
        const int expectedNotifications = 3;
        var model = new DashboardViewModel(SensorCount);
        var allNotifications = 0;
        var alarmNotifications = 0;
        model.PropertyChanged += (_, args) =>
        {
            allNotifications += args.PropertyName == nameof(DashboardViewModel.ShowAllAssets) ? 1 : 0;
            alarmNotifications += args.PropertyName == nameof(DashboardViewModel.AlarmsOnly) ? 1 : 0;
        };
        await Assert.That(model.ShowAllAssets).IsTrue();
        model.AlarmsOnly = true;
        await Assert.That(model.ShowAllAssets).IsFalse();
        model.ShowAllAssets = true;
        await Assert.That(model.AlarmsOnly).IsFalse();
        model.ShowAllAssets = false;
        await Assert.That(model.AlarmsOnly).IsTrue();
        model.ShowAllAssets = false;
        await Assert.That(allNotifications).IsEqualTo(expectedNotifications);
        await Assert.That(alarmNotifications).IsEqualTo(expectedNotifications);
    }

    /// <summary>Threshold edits reclassify held readings without advancing telemetry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThresholdChangesReclassifyPausedSnapshot()
    {
        const int count = 3;
        const int highLoadIndex = 2;
        const double normalLoad = 50;
        const double highLoad = 76;
        const double borderlineTemperature = 63.95;
        const double hotTemperature = 70;
        const double coolTemperature = 40;
        const double latency = 10;
        const double lowThreshold = 63.9;
        const double highThreshold = 80;
        var model = new DashboardViewModel(count, count);
        SensorReading[] readings =
        [
            new(0, normalLoad, borderlineTemperature, latency, false),
            new(1, normalLoad, hotTemperature, latency, false),
            new(highLoadIndex, highLoad, coolTemperature, latency, true),
        ];
        model.ApplyFrame(new(BeforePause, TelemetryGenerator.Epoch, readings));
        model.Paused = true;
        model.AlarmsOnly = true;
        var frames = model.AppliedFrames;
        var clock = model.Clock;
        var historyCount = model.History.Count;
        var historyEntry = model.History[0];
        var temperature = model.SelectedTemperature;

        // The incoming array is mutable; later changes must not alter the held snapshot.
        readings[0] = new(0, 0, 0, 0, false);
        model.AlarmThreshold = lowThreshold;
        await Assert.That(model.AlarmCount).IsEqualTo("3");
        await Assert.That(model.SelectedStatus).IsEqualTo("ATTENTION");
        await Assert.That(model.VisibleSensors.Count).IsEqualTo(count);
        await Assert.That(model.Sensors[0].IsAlarm).IsTrue();
        await Assert.That(model.AppliedFrames).IsEqualTo(frames);
        await Assert.That(model.LastSequence).IsEqualTo(BeforePause);
        await Assert.That(model.Clock).IsEqualTo(clock);
        await Assert.That(model.History.Count).IsEqualTo(historyCount);
        await Assert.That(model.History[0]).IsEqualTo(historyEntry);
        await Assert.That(model.SelectedTemperature).IsEqualTo(temperature);

        model.AlarmThreshold = highThreshold;
        await Assert.That(model.AlarmCount).IsEqualTo("1");
        await Assert.That(model.SelectedStatus).IsEqualTo("HEALTHY");
        await Assert.That(model.VisibleSensors.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(model.VisibleSensors[0], model.Sensors[highLoadIndex])).IsTrue();
    }

    /// <summary>Threshold edits notify bindings after updating the alarm summaries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThresholdChangesNotifyUpdatedSummaries()
    {
        var model = new DashboardViewModel(1) { Paused = true };
        string? alarmCount = null;
        string? selectedStatus = null;
        model.PropertyChanged += (_, args) =>
        {
            alarmCount = args.PropertyName == nameof(DashboardViewModel.AlarmCount) ? model.AlarmCount : alarmCount;
            selectedStatus = args.PropertyName == nameof(DashboardViewModel.SelectedStatus) ? model.SelectedStatus : selectedStatus;
        };
        model.AlarmThreshold = 0;
        await Assert.That(alarmCount).IsEqualTo("1");
        await Assert.That(selectedStatus).IsEqualTo("ATTENTION");
    }

    /// <summary>Summary notifications describe the completed collection update.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FilterNotifiesTheFinalMaterializedSummary()
    {
        var model = new DashboardViewModel(FleetSize, RowLimit);
        string? notifiedSummary = null;
        model.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(DashboardViewModel.FleetSummary))
            {
                return;
            }

            notifiedSummary = model.FleetSummary;
        };
        model.Search = "no matching asset";
        await Assert.That(notifiedSummary).IsEqualTo(model.FleetSummary);
    }
}

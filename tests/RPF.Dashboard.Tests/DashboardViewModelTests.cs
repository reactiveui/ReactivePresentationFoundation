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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Tests;

/// <summary>Verifies smoke readiness follows delivered telemetry rather than startup timing.</summary>
public sealed class DashboardProbeReadinessTests
{
    /// <summary>The deterministic fleet size.</summary>
    private const int SensorCount = 3;

    /// <summary>A subsequent frame used to check one-shot readiness.</summary>
    private const long NextSequence = 2;

    /// <summary>Loaded startup and sequence-zero delivery cannot complete the live check.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task StartupBeforeQueuedTelemetryWaitsForPositiveDelivery()
    {
        var model = new DashboardViewModel(SensorCount);
        var completions = 0;
        using var readiness = new DashboardProbeReadiness(model, () => completions++);
        await Assert.That(completions).IsEqualTo(0);
        var queuedDelivery = () => model.ApplyFrame(new TelemetryGenerator().CreateFrame(1, SensorCount));
        model.ApplyFrame(new TelemetryGenerator().CreateFrame(0, SensorCount));
        await Assert.That(completions).IsEqualTo(0);
        queuedDelivery();
        await Assert.That(completions).IsEqualTo(1);
        await Assert.That(model.LastSequence).IsEqualTo(1);
    }

    /// <summary>Telemetry delivered before the loaded-window observation is accepted immediately.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task AlreadyDeliveredTelemetryCompletesImmediately()
    {
        var model = new DashboardViewModel(SensorCount);
        model.ApplyFrame(new TelemetryGenerator().CreateFrame(1, SensorCount));
        var completions = 0;
        using var readiness = new DashboardProbeReadiness(model, () => completions++);
        await Assert.That(completions).IsEqualTo(1);
    }

    /// <summary>Unrelated model edits and paused frames cannot substitute for delivered telemetry.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PausedAndUnrelatedChangesDoNotCompleteReadiness()
    {
        var model = new DashboardViewModel(SensorCount);
        var completions = 0;
        using var readiness = new DashboardProbeReadiness(model, () => completions++);
        model.OperatorName = "Probe operator";
        model.Paused = true;
        model.ApplyFrame(new TelemetryGenerator().CreateFrame(1, SensorCount));
        await Assert.That(completions).IsEqualTo(0);
        model.Paused = false;
        model.ApplyFrame(new TelemetryGenerator().CreateFrame(1, SensorCount));
        await Assert.That(completions).IsEqualTo(1);
        model.ApplyFrame(new TelemetryGenerator().CreateFrame(NextSequence, SensorCount));
        await Assert.That(completions).IsEqualTo(1);
    }

    /// <summary>Closing the observed window cancels pending readiness.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DisposalCancelsPendingReadiness()
    {
        var model = new DashboardViewModel(SensorCount);
        var completions = 0;
        using var readiness = new DashboardProbeReadiness(model, () => completions++);
        readiness.Dispose();
        readiness.Dispose();
        model.ApplyFrame(new TelemetryGenerator().CreateFrame(1, SensorCount));
        await Assert.That(completions).IsEqualTo(0);
    }
}

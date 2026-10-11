// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Tests;

/// <summary>Verifies deterministic telemetry shared by both dashboard backends.</summary>
public sealed class TelemetryGeneratorTests
{
    /// <summary>The deterministic sequence.</summary>
    private const long Sequence = 37;

    /// <summary>The corresponding elapsed milliseconds.</summary>
    private const int ElapsedMilliseconds = 1850;

    /// <summary>The stress fleet size.</summary>
    private const int FleetSize = 256;

    /// <summary>The alternative generator seed.</summary>
    private const int AlternateSeed = 2;

    /// <summary>The batch size.</summary>
    private const int BatchSize = 20;

    /// <summary>The small replay fleet size.</summary>
    private const int SensorCount = 16;

    /// <summary>Identical seeds and sequence numbers reproduce the complete frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreateFrameReplaysIdenticalReadings()
    {
        var first = new TelemetryGenerator().CreateFrame(Sequence, FleetSize);
        var second = new TelemetryGenerator().CreateFrame(Sequence, FleetSize);
        await Assert.That(first.Readings.SequenceEqual(second.Readings)).IsTrue();
        await Assert.That(first.Timestamp).IsEqualTo(TelemetryGenerator.Epoch.AddMilliseconds(ElapsedMilliseconds));
        await Assert.That(first.Sequence).IsEqualTo(Sequence);
        await Assert.That(first.Readings.Length).IsEqualTo(FleetSize);
    }

    /// <summary>Different seeds produce different replay data.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreateFrameSeedChangesReadings()
    {
        var first = new TelemetryGenerator(1).CreateFrame(0);
        var second = new TelemetryGenerator(AlternateSeed).CreateFrame(0);
        await Assert.That(first.Readings.SequenceEqual(second.Readings)).IsFalse();
    }

    /// <summary>Batches retain sequence ordering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreateBatchOrdersFrames()
    {
        var frames = new TelemetryGenerator().CreateBatch(BatchSize, SensorCount);
        for (var index = 0; index < frames.Length; index++)
        {
            await Assert.That(frames[index].Sequence).IsEqualTo((long)index);
            await Assert.That(frames[index].Readings.Length).IsEqualTo(SensorCount);
        }
    }
}

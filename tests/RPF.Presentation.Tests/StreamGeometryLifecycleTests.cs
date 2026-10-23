// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks publication and disposal of stream command snapshots.</summary>
public sealed class StreamGeometryLifecycleTests
{
    /// <summary>The alternate line endpoint.</summary>
    private const int Alternate = 2;

    /// <summary>The WPF concrete context name in disposal exceptions.</summary>
    private const string ContextName = "System.Windows.Media.ByteStreamGeometryContext";

    /// <summary>An open writer leaves the previous committed snapshot visible until disposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterPublishesOnlyWhenDisposed()
    {
        StreamGeometry stream = new();
        using (var initial = stream.Open())
        {
            initial.BeginFigure(default, true, false);
            initial.LineTo(new(1, 1), true, false);
            await Assert.That(stream.IsEmpty()).IsTrue();
        }

        using var writer = stream.Open();
        writer.BeginFigure(default, true, false);
        writer.LineTo(new(Alternate, Alternate), true, false);
        await Assert.That(Endpoint(stream)).IsEqualTo(new(1, 1));
        writer.Close();
        await Assert.That(Endpoint(stream)).IsEqualTo(new(Alternate, Alternate));
    }

    /// <summary>Multiple writers are independent and the last one closed supplies the content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LastClosedWriterWins()
    {
        StreamGeometry stream = new();
        using var first = stream.Open();
        using var second = stream.Open();
        first.BeginFigure(default, true, false);
        first.LineTo(new(1, 0), true, false);
        second.BeginFigure(default, true, false);
        second.LineTo(new(0, 1), true, false);
        second.Close();
        await Assert.That(Endpoint(stream)).IsEqualTo(new(0, 1));
        first.Close();
        await Assert.That(Endpoint(stream)).IsEqualTo(new(1, 0));
    }

    /// <summary>Clear and fill-rule edits are allowed while an independent writer remains open.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearAndFillRuleDoNotCancelWriter()
    {
        StreamGeometry stream = (StreamGeometry)Geometry.Parse("M0,0L1,1");
        using var writer = stream.Open();
        writer.BeginFigure(default, true, false);
        writer.LineTo(new(Alternate, Alternate), true, false);
        stream.Clear();
        stream.FillRule = FillRule.Nonzero;
        await Assert.That(stream.IsEmpty()).IsTrue();
        writer.Close();
        await Assert.That(Endpoint(stream)).IsEqualTo(new(Alternate, Alternate));
        await Assert.That(PathGeometry.CreateFromGeometry(stream).FillRule).IsEqualTo(FillRule.Nonzero);
    }

    /// <summary>Clones snapshot committed data while a writer is pending.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneCapturesCommittedData()
    {
        StreamGeometry stream = (StreamGeometry)Geometry.Parse("M0,0L1,1");
        using var writer = stream.Open();
        writer.BeginFigure(default, true, false);
        writer.LineTo(new(Alternate, Alternate), true, false);
        StreamGeometry clone = stream.CloneCurrentValue();
        writer.Close();
        await Assert.That(Endpoint(clone)).IsEqualTo(new(1, 1));
        await Assert.That(Endpoint(stream)).IsEqualTo(new(Alternate, Alternate));
    }

    /// <summary>Freezing does not reject an open writer, and committed data supports cross-thread reads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenWriterCanCommitToFrozenOwner()
    {
        StreamGeometry stream = new();
        StreamGeometryContext writer = stream.Open();
        writer.BeginFigure(default, true, false);
        writer.LineTo(new(1, 1), true, false);
        await Assert.That(stream.CanFreeze).IsTrue();
        stream.Freeze();
        writer.Close();
        ((IDisposable)writer).Dispose();
        await Assert.That(stream.IsFrozen).IsTrue();
        Rect bounds = await Task.Run(() => stream.Bounds);
        await Assert.That(bounds).IsEqualTo(new(0, 0, 1, 1));
    }

    /// <summary>Close rejects repeat calls while explicit Dispose remains idempotent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseAndDisposeHaveDifferentRepeatContracts()
    {
        StreamGeometry stream = new();
        StreamGeometryContext writer = stream.Open();
        writer.Close();
        ((IDisposable)writer).Dispose();
        ((IDisposable)writer).Dispose();
        ObjectDisposedException? failure = null;
        try
        {
            writer.Close();
        }
        catch (ObjectDisposedException exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.ObjectName).IsEqualTo(ContextName);
    }

    /// <summary>Command content changes use resource invalidation without raising public Changed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublishingAndClearingDoNotRaiseChanged()
    {
        StreamGeometry stream = new();
        var changes = 0;
        stream.Changed += (_, _) => changes++;
        using (var writer = stream.Open())
        {
            writer.BeginFigure(default, true, false);
            writer.LineTo(new(1, 1), true, false);
        }

        stream.Clear();
        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>The stream's serialized sweep flag treats nonclockwise values as counterclockwise.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArcWriterNormalizesNonclockwiseSweepValues()
    {
        StreamGeometry stream = new();
        using (var writer = stream.Open())
        {
            writer.BeginFigure(default, true, false);
            writer.ArcTo(new(1, 1), new(1, 1), 0, false, (SweepDirection)(-1), true, false);
        }

        var arc = (ArcSegment)PathGeometry.CreateFromGeometry(stream).Figures[0].Segments[0];
        await Assert.That(arc.SweepDirection).IsEqualTo(SweepDirection.Counterclockwise);
    }

    /// <summary>Reads the single line endpoint from a committed stream.</summary>
    /// <param name="stream">The stream to inspect.</param>
    /// <returns>The materialized line endpoint.</returns>
    private static Point Endpoint(StreamGeometry stream) =>
        ((LineSegment)PathGeometry.CreateFromGeometry(stream).Figures[0].Segments[0]).Point;
}

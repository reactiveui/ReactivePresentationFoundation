// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace RPF.RetainedScene.Benchmarks;

/// <summary>Measures retained-resource work independently from mutable clone and freeze setup.</summary>
internal static class Program
{
    /// <summary>Defines the initial measured batch size.</summary>
    private const int InitialOperations = 64;

    /// <summary>Bounds adaptive retained-read batches.</summary>
    private const int MaximumOperations = 1 << 20;

    /// <summary>Bounds more expensive clone and freeze setup batches.</summary>
    private const int MaximumSetupOperations = 2048;

    /// <summary>Bounds warmup work without including it in reported timing.</summary>
    private const int WarmupOperations = 16;

    /// <summary>Defines the adaptive target at one fiftieth of a second.</summary>
    private const int TargetFrequencyDivisor = 50;

    /// <summary>Defines the batch growth factor.</summary>
    private const int BatchGrowth = 2;

    /// <summary>Defines the two alternating phases of mutation workloads.</summary>
    private const int PhaseCount = 2;

    /// <summary>Defines one-half opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Defines triangle width in its initial phase.</summary>
    private const double NarrowWidth = 2;

    /// <summary>Defines triangle height.</summary>
    private const double TriangleHeight = 3;

    /// <summary>Defines acceptable checksum rounding error.</summary>
    private const double ChecksumTolerance = 1e-9;

    /// <summary>Runs the sample and writes measurements after all measured work completes.</summary>
    private static void Main()
    {
        var rows = new List<Measurement>();
        var frozen = Brushes.Red;
        Check(frozen.IsFrozen && frozen.Dispatcher is null, "Named brush must be frozen and detached.");
        rows.Add(Measure("frozen-named-brush-read-owner", static () => { }, static _ => ReadFrozen(), ValidateFrozen, MaximumOperations));
        RunForeignFrozenReads(rows);
        var scene = new SceneWorkload();
        rows.Add(Measure("retained-mesh-and-group-cached-bounds", scene.Reset, _ => scene.ReadBounds(), scene.ValidateBounds, MaximumOperations));
        rows.Add(Measure("shared-mesh-mutation-and-bounds", scene.Reset, scene.ChangeMesh, scene.ValidateMesh, MaximumOperations));
        rows.Add(Measure("shared-material-mutation-and-bounds", scene.Reset, scene.ChangePaint, scene.ValidatePaint, MaximumOperations));
        rows.Add(Measure("retained-scene-clone-freeze-setup", scene.Reset, _ => scene.CloneAndFreeze(), scene.ValidateClone, MaximumSetupOperations));
        var animation = new AnimationWorkload();
        try
        {
            rows.Add(Measure("manual-time-aligned-seek-opacity-invalidation", animation.Reset, animation.Seek, animation.Validate, MaximumOperations));
        }
        finally
        {
            animation.Remove();
        }

        WriteMeasurements(rows);
    }

    /// <summary>Writes machine-readable measurement CSV after timing and validation finish.</summary>
    /// <param name="rows">The completed and validated measurement rows.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Maintainability",
        "SST1449",
        Justification = "This console sample emits a stable machine-readable CSV artifact, not application log messages; only the post-measurement output method uses Console.WriteLine.")]
    private static void WriteMeasurements(IReadOnlyList<Measurement> rows)
    {
        Console.WriteLine("workload,thread_id,operations,elapsed_ticks,stopwatch_frequency,allocated_bytes,bytes_per_operation,checksum");
        foreach (var row in rows)
        {
            var bytesPerOperation = row.AllocatedBytes / (double)row.Operations;
            var csv = string.Create(
                CultureInfo.InvariantCulture,
                $"{row.Name},{row.ThreadId},{row.Operations},{row.ElapsedTicks},{Stopwatch.Frequency},{row.AllocatedBytes},{bytesPerOperation:F3},{row.Checksum:R}");
            Console.WriteLine(csv);
        }
    }

    /// <summary>Times bounded batches, validating each independent result after both counters stop.</summary>
    /// <param name="name">The measured operation label.</param>
    /// <param name="reset">The untimed reset and retained cache preparation.</param>
    /// <param name="operation">The per-operation workload.</param>
    /// <param name="validate">The untimed independent result checks.</param>
    /// <param name="maximum">The workload-specific operation limit.</param>
    /// <returns>The final bounded adaptive measurement.</returns>
    private static Measurement Measure(string name, Action reset, Func<int, double> operation, Action<int, double> validate, int maximum)
    {
        reset();
        double warmup = 0;
        for (var index = 0; index < WarmupOperations; index++)
        {
            warmup += operation(index);
        }

        validate(WarmupOperations, warmup);
        var operations = InitialOperations;
        while (true)
        {
            reset();
            double checksum = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            var started = Stopwatch.GetTimestamp();
            for (var index = 0; index < operations; index++)
            {
                checksum += operation(index);
            }

            var elapsed = Stopwatch.GetTimestamp() - started;
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            validate(operations, checksum);
            if (elapsed >= Stopwatch.Frequency / TargetFrequencyDivisor || operations >= maximum)
            {
                return new(name, Environment.CurrentManagedThreadId, operations, elapsed, allocated, checksum);
            }

            operations = Math.Min(maximum, operations * BatchGrowth);
        }
    }

    /// <summary>Reads the actual shared named resource and its DP-backed paint values.</summary>
    /// <returns>The observed source alpha, red component and opacity checksum.</returns>
    private static double ReadFrozen()
    {
        var brush = Brushes.Red;
        var color = brush.Color;
        return color.A + color.R + brush.Opacity;
    }

    /// <summary>Verifies the frozen-read checksum using the independently known named red value.</summary>
    /// <param name="operations">The completed operation count.</param>
    /// <param name="checksum">The observed sum.</param>
    private static void ValidateFrozen(int operations, double checksum) => Equal(checksum, operations * ((byte.MaxValue * PhaseCount) + 1.0), "Frozen red checksum differs.");

    /// <summary>Measures the same immutable named resource on a separately created worker thread.</summary>
    /// <param name="rows">The result destination written only after joining the worker.</param>
    private static void RunForeignFrozenReads(List<Measurement> rows)
    {
        Measurement result = default;
        ExceptionDispatchInfo? failure = null;
        var expected = Brushes.Red;
        var worker = new Thread(() =>
        {
            try
            {
                Check(ReferenceEquals(expected, Brushes.Red) && expected.CheckAccess(), "Worker must read the original frozen named brush.");
                result = Measure("frozen-named-brush-read-foreign", static () => { }, static _ => ReadFrozen(), ValidateFrozen, MaximumOperations);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });
        worker.Start();
        worker.Join();
        failure?.Throw();
        rows.Add(result);
    }

    /// <summary>Compares arithmetic checksums independently of the measured production operations.</summary>
    /// <param name="actual">The observed checksum.</param>
    /// <param name="expected">The independent arithmetic expectation.</param>
    /// <param name="message">The failure description.</param>
    private static void Equal(double actual, double expected, string message) => Check(double.IsFinite(actual) && Math.Abs(actual - expected) < ChecksumTolerance, message);

    /// <summary>Rejects an invalid workload before any timing result is emitted.</summary>
    /// <param name="condition">The required invariant.</param>
    /// <param name="message">The failure description.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Stores current-thread timing and allocation counters for one completed adaptive batch.</summary>
    /// <param name="Name">The workload label.</param>
    /// <param name="ThreadId">The measuring thread.</param>
    /// <param name="Operations">The measured operation count.</param>
    /// <param name="ElapsedTicks">The wall-clock stopwatch interval.</param>
    /// <param name="AllocatedBytes">The measuring thread's managed allocations.</param>
    /// <param name="Checksum">The validated observable result.</param>
    private readonly record struct Measurement(string Name, int ThreadId, int Operations, long ElapsedTicks, long AllocatedBytes, double Checksum);

    /// <summary>Counts retained graph or visual invalidations without allocating per callback.</summary>
    private sealed class ChangeCounter
    {
        /// <summary>Gets the number of observed notifications.</summary>
        internal int Count { get; private set; }

        /// <summary>Starts a fresh untimed observation interval.</summary>
        internal void Reset() => Count = 0;

        /// <summary>Records one resource or visual invalidation.</summary>
        /// <param name="sender">The changed object.</param>
        /// <param name="args">The change notification.</param>
        internal void Changed(object? sender, EventArgs args) => Count++;
    }

    /// <summary>Retains two models sharing one mutable mesh and one two-material paint graph.</summary>
    private sealed class SceneWorkload
    {
        /// <summary>Defines triangle width in its alternate phase.</summary>
        private const double WideWidth = 4;

        /// <summary>Stores the retained shared mesh.</summary>
        private readonly MeshGeometry3D _mesh = new();

        /// <summary>Stores the retained shared mutable brush.</summary>
        private readonly SolidColorBrush _brush = new(Colors.Red);

        /// <summary>Stores the retained scene root.</summary>
        private readonly Model3DGroup _root = new();

        /// <summary>Counts deduplicated root graph changes.</summary>
        private readonly ChangeCounter _changes = new();

        /// <summary>Keeps the most recent setup copy observable for untimed validation.</summary>
        private Model3DGroup? _lastCopy;

        /// <summary>Initializes a new instance of the <see cref="SceneWorkload"/> class.</summary>
        internal SceneWorkload()
        {
            _mesh.Positions.Add(new(0, 0, 0));
            _mesh.Positions.Add(new(NarrowWidth, 0, 0));
            _mesh.Positions.Add(new(0, TriangleHeight, 0));
            _mesh.TriangleIndices.Add(0);
            _mesh.TriangleIndices.Add(1);
            _mesh.TriangleIndices.Add(PhaseCount);
            var materials = new MaterialGroup();
            materials.Children.Add(new DiffuseMaterial(_brush));
            materials.Children.Add(new EmissiveMaterial(_brush));
            _root.Children.Add(new GeometryModel3D(_mesh, materials));
            _root.Children.Add(new GeometryModel3D(_mesh, materials));
            _root.Changed += _changes.Changed;
        }

        /// <summary>Restores the initial phase and prepopulates real bounds caches outside timing.</summary>
        internal void Reset()
        {
            _mesh.Positions[1] = new(NarrowWidth, 0, 0);
            _brush.Opacity = 1;
            _ = _mesh.Bounds;
            _ = _root.Bounds;
            _lastCopy = null;
            _changes.Reset();
        }

        /// <summary>Reads both cached bounds from the original retained objects.</summary>
        /// <returns>The observed width and height checksum.</returns>
        internal double ReadBounds() => _mesh.Bounds.SizeX + _root.Bounds.SizeY;

        /// <summary>Edits the shared mesh and observes the recomputed retained scene width.</summary>
        /// <param name="index">The operation index.</param>
        /// <returns>The observed scene width.</returns>
        internal double ChangeMesh(int index)
        {
            _mesh.Positions[1] = new(index % PhaseCount == 0 ? WideWidth : NarrowWidth, 0, 0);
            return _root.Bounds.SizeX;
        }

        /// <summary>Edits the brush shared through both materials and both models.</summary>
        /// <param name="index">The operation index.</param>
        /// <returns>The observed paint and retained width checksum.</returns>
        internal double ChangePaint(int index)
        {
            _brush.Opacity = index % PhaseCount == 0 ? HalfOpacity : 1;
            return _brush.Opacity + _root.Bounds.SizeX;
        }

        /// <summary>Measures mutable deep cloning and graph freezing separately from retained reads.</summary>
        /// <returns>The new frozen copy's observed width and height checksum.</returns>
        internal double CloneAndFreeze()
        {
            var copy = _root.Clone();
            copy.Freeze();
            _lastCopy = copy;
            return copy.Bounds.SizeX + copy.Bounds.SizeY;
        }

        /// <summary>Validates retained cached bounds and absence of graph changes outside timing.</summary>
        /// <param name="operations">The completed count.</param>
        /// <param name="checksum">The observed checksum.</param>
        internal void ValidateBounds(int operations, double checksum)
        {
            Equal(checksum, operations * (NarrowWidth + TriangleHeight), "Cached bounds checksum differs.");
            Check(_changes.Count == 0, "Reading bounds must not mutate the graph.");
        }

        /// <summary>Validates shared mesh edits and one notification per committed edit.</summary>
        /// <param name="operations">The completed count.</param>
        /// <param name="checksum">The observed checksum.</param>
        internal void ValidateMesh(int operations, double checksum)
        {
            var completePhasePairs = operations / PhaseCount;
            Equal(checksum, completePhasePairs * (WideWidth + NarrowWidth), "Shared mesh bounds checksum differs.");
            Check(_changes.Count == operations, "Shared mesh paths must deduplicate root changes.");
        }

        /// <summary>Validates paint edits against an independent alternating-opacity sum.</summary>
        /// <param name="operations">The completed count.</param>
        /// <param name="checksum">The observed checksum.</param>
        internal void ValidatePaint(int operations, double checksum)
        {
            var completePhasePairs = operations / PhaseCount;
            Equal(checksum, (operations * NarrowWidth) + (completePhasePairs * (HalfOpacity + 1)), "Shared paint checksum differs.");
            Check(_changes.Count == operations, "Shared material and model paths must deduplicate root changes.");
        }

        /// <summary>Checks immutable setup copies preserve sharing while isolating mutable source state.</summary>
        /// <param name="operations">The completed count.</param>
        /// <param name="checksum">The observed checksum.</param>
        internal void ValidateClone(int operations, double checksum)
        {
            Equal(checksum, operations * (NarrowWidth + TriangleHeight), "Cloned frozen bounds checksum differs.");
            var copy = _lastCopy ?? throw new InvalidOperationException("Setup copy was not retained.");
            var first = (GeometryModel3D)copy.Children[0];
            var second = (GeometryModel3D)copy.Children[1];
            var material = (MaterialGroup)first.Material;
            var paint = ((DiffuseMaterial)material.Children[0]).Brush;
            Check(copy.IsFrozen && first.Geometry.IsFrozen && paint.IsFrozen, "Setup must freeze the actual copied graph.");
            Check(ReferenceEquals(first.Geometry, second.Geometry) && ReferenceEquals(first.Material, second.Material), "Deep copying must preserve internal sharing.");
            Check(!ReferenceEquals(first.Geometry, _mesh) && !ReferenceEquals(paint, _brush) && !_root.IsFrozen && !_brush.IsFrozen, "Setup must leave mutable source data independent.");
            Check(_changes.Count == 0, "Clone and freeze setup must not mutate the original retained scene.");
        }
    }

    /// <summary>Generates deterministic seek offsets without private dispatcher injection.</summary>
    private sealed class ManualTime : TimeProvider
    {
        /// <summary>Stores the next aligned-seek timestamp.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Assigns the deterministic target time outside natural scheduling.</summary>
        /// <param name="elapsed">The target offset from animation begin.</param>
        internal void Set(TimeSpan elapsed) => _ticks = elapsed.Ticks;
    }

    /// <summary>Retains actual paint, drawing commands, an animation clock and a manual offset source.</summary>
    private sealed class AnimationWorkload
    {
        /// <summary>Defines a nonterminal later seek phase.</summary>
        private const double LaterProgress = 0.75;

        /// <summary>Stores the mutable retained paint.</summary>
        private readonly SolidColorBrush _brush = new(Colors.Blue);

        /// <summary>Stores the actual attached clock.</summary>
        private readonly AnimationClock _clock;

        /// <summary>Stores the drawing whose invalidations prove retained paint observation.</summary>
        private readonly DrawingVisual _drawing = new();

        /// <summary>Stores deterministic seek-offset time.</summary>
        private readonly ManualTime _time = new();

        /// <summary>Counts retained visual invalidations.</summary>
        private readonly ChangeCounter _changes = new();

        /// <summary>Initializes a new instance of the <see cref="AnimationWorkload"/> class.</summary>
        internal AnimationWorkload()
        {
            using (var context = _drawing.RenderOpen())
            {
                context.DrawRectangle(_brush, null, new(0, 0, NarrowWidth, TriangleHeight));
            }

            _drawing.Invalidated += _changes.Changed;
            var animation = new DoubleAnimation(0, 1, new Duration(TimeSpan.FromSeconds(1)));
            _clock = animation.CreateClock();
            _brush.ApplyAnimationClock(Brush.OpacityProperty, _clock);
        }

        /// <summary>Prepares one known effective value and clears callback counts outside timing.</summary>
        internal void Reset()
        {
            _time.Set(TimeSpan.Zero);
            _clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            _changes.Reset();
        }

        /// <summary>Measures manual-time aligned seeking and actual retained-brush invalidation.</summary>
        /// <param name="index">The alternating seek index.</param>
        /// <returns>The effective animated opacity.</returns>
        internal double Seek(int index)
        {
            _time.Set(TimeSpan.FromSeconds(index % PhaseCount == 0 ? HalfOpacity : LaterProgress));
            _clock.Controller!.SeekAlignedToLastTick(_time.GetElapsedTime(0, _time.GetTimestamp()), TimeSeekOrigin.BeginTime);
            return _brush.Opacity;
        }

        /// <summary>Validates interpolation arithmetic and the exact retained visual callback count.</summary>
        /// <param name="operations">The completed seek count.</param>
        /// <param name="checksum">The observed opacity sum.</param>
        internal void Validate(int operations, double checksum)
        {
            var completePhasePairs = operations / PhaseCount;
            Equal(checksum, completePhasePairs * (HalfOpacity + LaterProgress), "Aligned seek opacity checksum differs.");
            Check(_changes.Count == operations && _brush.HasAnimatedProperties, "Each distinct aligned seek must invalidate the retained visual once.");
        }

        /// <summary>Detaches timing after measurements without charging cleanup to a batch.</summary>
        internal void Remove() => _clock.Controller!.Remove();
    }
}

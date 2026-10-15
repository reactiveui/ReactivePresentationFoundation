// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Rpf.Tools.FrameworkInitializationMeasurements;

/// <summary>Defines independent allocation and cached-layout measurements for root-owned execution.</summary>
internal static class Program
{
    /// <summary>The retained object count for allocation measurements.</summary>
    private const int ObjectCount = 4_096;

    /// <summary>The repeated cached measurement count.</summary>
    private const int CachedCalls = 100_000;

    /// <summary>The fixed sibling width, independent of the measured operation count.</summary>
    private const int ClearWidth = 8;

    /// <summary>The configured measurement extent.</summary>
    private const double Extent = 23;

    /// <summary>Stores reusable receipt formatting.</summary>
    private static readonly JsonSerializerOptions ReceiptOptions = new() { WriteIndented = true };

    /// <summary>Records actual observations and exact loaded module identities without inferring platform equivalence.</summary>
    /// <param name="args">The fresh output JSON path.</param>
    private static void Main(string[] args)
    {
        if (args.Length != 1)
        {
            throw new ArgumentException("Supply one fresh output JSON path.", nameof(args));
        }

        var timeProvider = TimeProvider.System;
        Warmup();
        var run = new MeasurementRun();
        MeasureVisualConstruction(run);
        MeasureContentConstruction(run);
        MeasureWarmInsertion(run);
        MeasureRemoval(run);
        MeasureClear(run);
        MeasureColdPanelAccess(run);
        MeasureCachedLayout(run);
        WriteReceipt(Path.GetFullPath(args[0]), run, timeProvider);
        KeepInputsAlive(run);
    }

    /// <summary>Warms the original layout/panel paths and the additional ContentControl constructor before any interval.</summary>
    private static void Warmup()
    {
        var warmup = new CachedLayoutProbe();
        warmup.BeginInit();
        warmup.EndInit();
        warmup.Measure(new(Extent, Extent));
        var warmupPanel = new StackPanel();
        _ = warmupPanel.Children.Add(new FrameworkElement());
        var warmupContent = new ContentControl();
        GC.KeepAlive(warmupContent);
    }

    /// <summary>Retains actual Visual constructions in an array allocated before the original interval.</summary>
    /// <param name="run">The retained input and observation context.</param>
    private static void MeasureVisualConstruction(MeasurementRun run)
    {
        run.Visuals = new Visual[ObjectCount];
        run.VisualAllocation = Measure(() =>
        {
            for (var index = 0; index < run.Visuals.Length; index++)
            {
                run.Visuals[index] = new();
            }
        });
    }

    /// <summary>Retains actual ContentControl constructions to measure the proposed content revision's real allocation impact.</summary>
    /// <param name="run">The retained input and observation context.</param>
    private static void MeasureContentConstruction(MeasurementRun run)
    {
        run.Contents = new ContentControl[ObjectCount];
        run.ContentAllocation = Measure(() =>
        {
            for (var index = 0; index < run.Contents.Length; index++)
            {
                run.Contents[index] = new();
            }
        });
    }

    /// <summary>Creates and preaccesses collections before timing the original warm insertion loop.</summary>
    /// <param name="run">The retained input and observation context.</param>
    private static void MeasureWarmInsertion(MeasurementRun run)
    {
        run.Panels = new StackPanel[ObjectCount];
        run.Children = new FrameworkElement[ObjectCount];
        run.WarmChildren = new UIElementCollection[ObjectCount];
        for (var index = 0; index < run.Children.Length; index++)
        {
            run.Panels[index] = new();
            run.Children[index] = new();
            run.WarmChildren[index] = run.Panels[index].Children;
        }

        run.Insertion = Measure(() =>
        {
            for (var index = 0; index < run.Children.Length; index++)
            {
                _ = run.WarmChildren[index].Add(run.Children[index]);
            }
        });
        run.CoherentInsertion = true;
        for (var index = 0; index < run.Panels.Length; index++)
        {
            run.CoherentInsertion &= run.Panels[index].Children.Count == 1 && run.Panels[index].VisualChildren.Count == 1 &&
                ReferenceEquals(run.Children[index].VisualParent, run.Panels[index]);
            if (run.Children[index].IsInitialized)
            {
                run.AutomaticallyInitialized++;
            }
        }
    }

    /// <summary>Times only the original removals, then independently observes both retained memberships.</summary>
    /// <param name="run">The retained input and observation context.</param>
    private static void MeasureRemoval(MeasurementRun run)
    {
        run.Removal = Measure(() =>
        {
            foreach (var panel in run.Panels)
            {
                panel.Children.RemoveAt(0);
            }
        });
        run.CoherentRemoval = true;
        for (var index = 0; index < run.Panels.Length; index++)
        {
            run.CoherentRemoval &= run.Panels[index].Children.Count == 0 && run.Panels[index].VisualChildren.Count == 0 && run.Children[index].VisualParent is null;
        }
    }

    /// <summary>Constructs fixed-width inputs outside timing, then measures the original actual clear loop.</summary>
    /// <param name="run">The retained input and observation context.</param>
    private static void MeasureClear(MeasurementRun run)
    {
        run.ClearPanels = new StackPanel[ObjectCount / ClearWidth];
        run.ClearChildren = new FrameworkElement[ObjectCount];
        for (var index = 0; index < run.ClearPanels.Length; index++)
        {
            var panel = new StackPanel();
            run.ClearPanels[index] = panel;
            for (var childIndex = 0; childIndex < ClearWidth; childIndex++)
            {
                var child = new FrameworkElement();
                run.ClearChildren[(index * ClearWidth) + childIndex] = child;
                _ = panel.Children.Add(child);
            }
        }

        run.Clear = Measure(() =>
        {
            foreach (var panel in run.ClearPanels)
            {
                panel.Children.Clear();
            }
        });
        run.CoherentClear = true;
        foreach (var panel in run.ClearPanels)
        {
            run.CoherentClear &= panel.Children.Count == 0 && panel.VisualChildren.Count == 0;
        }

        foreach (var child in run.ClearChildren)
        {
            run.CoherentClear &= child.VisualParent is null;
        }
    }

    /// <summary>Keeps cold construction and first collection access as separate original intervals.</summary>
    /// <param name="run">The retained input and observation context.</param>
    private static void MeasureColdPanelAccess(MeasurementRun run)
    {
        run.ColdPanels = new StackPanel[ObjectCount];
        run.ColdChildren = new UIElementCollection[ObjectCount];
        run.ColdConstruction = Measure(() =>
        {
            for (var index = 0; index < run.ColdPanels.Length; index++)
            {
                run.ColdPanels[index] = new();
            }
        });
        run.FirstChildrenAccess = Measure(() =>
        {
            for (var index = 0; index < run.ColdPanels.Length; index++)
            {
                run.ColdChildren[index] = run.ColdPanels[index].Children;
            }
        });
        run.CoherentColdAccess = true;
        for (var index = 0; index < run.ColdPanels.Length; index++)
        {
            run.CoherentColdAccess &= ReferenceEquals(run.ColdChildren[index], run.ColdPanels[index].Children) && run.ColdChildren[index].Count == 0;
        }
    }

    /// <summary>Performs the original explicit initialization/warm measurement before timing cached layout.</summary>
    /// <param name="run">The retained input and observation context.</param>
    private static void MeasureCachedLayout(MeasurementRun run)
    {
        var root = new CachedLayoutProbe();
        root.BeginInit();
        root.EndInit();
        root.Measure(new(Extent, Extent));
        run.Cached = Measure(() =>
        {
            for (var index = 0; index < CachedCalls; index++)
            {
                root.Measure(new(Extent, Extent));
            }
        });
        run.CachedLayoutMeasureCalls = root.MeasureCalls;
    }

    /// <summary>Captures the same exact loaded assembly identities after every interval.</summary>
    /// <returns>The raw loaded module evidence in its original order.</returns>
    private static List<object> ReadModules()
    {
        var modules = new List<object>();
        var recorded = new HashSet<System.Reflection.Assembly>();
        foreach (var assembly in new[] { typeof(Visual).Assembly, typeof(FrameworkElement).Assembly, typeof(DependencyObject).Assembly })
        {
            if (!recorded.Add(assembly))
            {
                continue;
            }

            modules.Add(new
            {
                Name = assembly.FullName,
                Path = assembly.Location,
                Sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location))).ToLowerInvariant(),
            });
        }

        return modules;
    }

    /// <summary>Writes raw observations with the caller's genuine receipt clock and no inferred object-size result.</summary>
    /// <param name="path">The exclusively created fresh output path.</param>
    /// <param name="run">The actual retained inputs and observations.</param>
    /// <param name="timeProvider">The caller-supplied receipt clock.</param>
    private static void WriteReceipt(string path, MeasurementRun run, TimeProvider timeProvider)
    {
        var modules = ReadModules();
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(
            output,
            new
            {
                MeasurementDefinition = "automatic-initialization-v4-warm-add-cold-children-retained-content",
                ExecutedUtc = timeProvider.GetUtcNow(),
                Runtime = Environment.Version.ToString(),
                OperatingSystem = Environment.OSVersion.ToString(),
                Environment.ProcessId,
                ObjectCount,
                CachedCalls,
                ClearWidth,
                RevisionFieldStateBytes = sizeof(ulong),
                ReferenceWidthBytes = IntPtr.Size,
                ObjectSizeIncrementInferred = false,
                Stopwatch.Frequency,
                run.VisualAllocation,
                ContentControlAllocation = run.ContentAllocation,
                CommittedChildInsertion = run.Insertion,
                InsertionChildrenPreaccessed = true,
                ColdPanelConstruction = run.ColdConstruction,
                ColdFirstChildrenAccess = run.FirstChildrenAccess,
                CommittedChildRemoval = run.Removal,
                FixedWidthClear = run.Clear,
                CachedLayout = run.Cached,
                Observations = new
                {
                    InsertedMembershipCoherent = run.CoherentInsertion,
                    RemovedMembershipCoherent = run.CoherentRemoval,
                    ClearedMembershipCoherent = run.CoherentClear,
                    AutomaticallyInitializedChildren = run.AutomaticallyInitialized,
                    ColdChildrenAccessCoherent = run.CoherentColdAccess,
                    run.CachedLayoutMeasureCalls,
                },
                Modules = modules,
            },
            ReceiptOptions);
    }

    /// <summary>Keeps every original array and the additional ContentControl array retained through the final receipt.</summary>
    /// <param name="run">The actual retained input context.</param>
    private static void KeepInputsAlive(MeasurementRun run)
    {
        GC.KeepAlive(run.Visuals);
        GC.KeepAlive(run.Children);
        GC.KeepAlive(run.Panels);
        GC.KeepAlive(run.ClearPanels);
        GC.KeepAlive(run.ClearChildren);
        GC.KeepAlive(run.WarmChildren);
        GC.KeepAlive(run.ColdPanels);
        GC.KeepAlive(run.ColdChildren);
        GC.KeepAlive(run.Contents);
    }

    /// <summary>Measures owner-thread allocations and elapsed ticks after the caller constructs inputs.</summary>
    /// <param name="action">The independent actual operation.</param>
    /// <returns>The raw measurement, with no baseline comparison or pass claim.</returns>
    private static object Measure(Action action)
    {
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        action();
        return new { AllocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocated, ElapsedTicks = Stopwatch.GetTimestamp() - started };
    }

    /// <summary>Retains actual input arrays and observations across all separately measured intervals.</summary>
    private sealed class MeasurementRun
    {
        /// <summary>Gets or sets the retained Visual input.</summary>
        internal Visual[] Visuals { get; set; } = [];

        /// <summary>Gets or sets the additional retained ContentControl input.</summary>
        internal ContentControl[] Contents { get; set; } = [];

        /// <summary>Gets or sets the original warm panel input.</summary>
        internal StackPanel[] Panels { get; set; } = [];

        /// <summary>Gets or sets the original warm child input.</summary>
        internal FrameworkElement[] Children { get; set; } = [];

        /// <summary>Gets or sets the original preaccessed collection input.</summary>
        internal UIElementCollection[] WarmChildren { get; set; } = [];

        /// <summary>Gets or sets the original fixed-width clear owner input.</summary>
        internal StackPanel[] ClearPanels { get; set; } = [];

        /// <summary>Gets or sets the original retained clear child input.</summary>
        internal FrameworkElement[] ClearChildren { get; set; } = [];

        /// <summary>Gets or sets the original cold panel input.</summary>
        internal StackPanel[] ColdPanels { get; set; } = [];

        /// <summary>Gets or sets the original first-access collection input.</summary>
        internal UIElementCollection[] ColdChildren { get; set; } = [];

        /// <summary>Gets or sets the actual Visual construction result.</summary>
        internal object? VisualAllocation { get; set; }

        /// <summary>Gets or sets the actual ContentControl construction result.</summary>
        internal object? ContentAllocation { get; set; }

        /// <summary>Gets or sets the original warm insertion result.</summary>
        internal object? Insertion { get; set; }

        /// <summary>Gets or sets the original removal result.</summary>
        internal object? Removal { get; set; }

        /// <summary>Gets or sets the original fixed-width clear result.</summary>
        internal object? Clear { get; set; }

        /// <summary>Gets or sets the original cold construction result.</summary>
        internal object? ColdConstruction { get; set; }

        /// <summary>Gets or sets the original first collection access result.</summary>
        internal object? FirstChildrenAccess { get; set; }

        /// <summary>Gets or sets the original cached-layout result.</summary>
        internal object? Cached { get; set; }

        /// <summary>Gets or sets the actual original insertion observation.</summary>
        internal bool CoherentInsertion { get; set; }

        /// <summary>Gets or sets the actual original removal observation.</summary>
        internal bool CoherentRemoval { get; set; }

        /// <summary>Gets or sets the actual original clear observation.</summary>
        internal bool CoherentClear { get; set; }

        /// <summary>Gets or sets the actual original cold-access observation.</summary>
        internal bool CoherentColdAccess { get; set; }

        /// <summary>Gets or sets the actual automatically initialized child count.</summary>
        internal int AutomaticallyInitialized { get; set; }

        /// <summary>Gets or sets the actual cached MeasureOverride call count.</summary>
        internal int CachedLayoutMeasureCalls { get; set; }
    }

    /// <summary>Counts actual custom layout executions independently of the initialization implementation.</summary>
    private sealed class CachedLayoutProbe : FrameworkElement
    {
        /// <summary>Gets the real layout callback count.</summary>
        internal int MeasureCalls { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            MeasureCalls++;
            return new(Extent, Extent);
        }
    }
}

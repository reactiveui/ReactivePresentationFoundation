// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RPF.Wpf.Skia;

namespace RPF.HeaderedTemplate.Measurements;

/// <summary>Records retained header construction and genuine public owner workloads without forced collection.</summary>
internal static class Program
{
    /// <summary>The source identity and receipt path argument count.</summary>
    private const int ArgumentCount = 2;

    /// <summary>The header removal and restoration period.</summary>
    private const int HeaderChangePeriod = 2;

    /// <summary>The final ordinary managed collection generation.</summary>
    private const int LastGeneration = 2;

    /// <summary>The actual retained construction count in each sample.</summary>
    private const int Iterations = 1000;

    /// <summary>The independent retained construction sample count.</summary>
    private const int Samples = 5;

    /// <summary>The construction warmup count.</summary>
    private const int WarmCount = 32;

    /// <summary>The available measured layout extent.</summary>
    private const double LayoutExtent = 100;

    /// <summary>The ordinary header width.</summary>
    private const double HeaderWidth = 20;

    /// <summary>The ordinary header and item height.</summary>
    private const double ItemExtent = 10;

    /// <summary>The independently bounded real thread deadline.</summary>
    private const int JoinSeconds = 30;

    /// <summary>Writes actual runtime observations to the supplied receipt path.</summary>
    /// <param name="args">The source identity and fresh receipt path.</param>
    private static void Main(string[] args)
    {
        if (args.Length != ArgumentCount)
        {
            throw new ArgumentException("Pass source identity and a fresh receipt path.", nameof(args));
        }

        var observations = new List<object>();
        TextServices.Measurer = new SkiaTextMeasurer();
        var runtimeIdentity = CaptureRuntimeIdentity();
        MeasureConstruction(observations);
        var owner = new HeaderedItemsControl { Header = new Border { Width = HeaderWidth, Height = ItemExtent } };
        _ = owner.Items.Add(new Border { Width = ItemExtent, Height = ItemExtent });
        owner.Measure(new(LayoutExtent, LayoutExtent));
        MeasureStableTypography(owner, observations);
        MeasureHeaderReplacement(owner, observations);
        MeasureForeignRejection(owner, observations);
        ObserveRetiredRoot(observations);
        ObservePublicContracts(observations);
        var receipt = new
        {
            SourceIdentity = args[0],
            Runtime = RuntimeInformation.FrameworkDescription,
            OS = RuntimeInformation.OSDescription,
            Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            Stopwatch.Frequency,
            Observations = observations,
            RuntimeIdentity = runtimeIdentity,
            Limits = "Actual retained owner workloads; no forced GC, private flags, memory size delta, Microsoft WPF or OS parity claim.",
        };
        File.WriteAllText(Path.GetFullPath(args[1]), JsonSerializer.Serialize(receipt));
        GC.KeepAlive(owner);
    }

    /// <summary>Retains all constructed controls while timing only the actual owner workload.</summary>
    /// <param name="observations">The independently captured observations.</param>
    private static void MeasureConstruction(List<object> observations)
    {
        var warm = new HeaderedItemsControl[WarmCount];
        Construct(warm);
        _ = Stopwatch.GetTimestamp();
        _ = GC.GetAllocatedBytesForCurrentThread();
        var retained = new HeaderedItemsControl[Samples][];
        for (var sample = 0; sample < Samples; sample++)
        {
            var controls = new HeaderedItemsControl[Iterations];
            retained[sample] = controls;
            var generationBefore = CollectionCounts();
            var allocated = GC.GetAllocatedBytesForCurrentThread();
            var started = Stopwatch.GetTimestamp();
            Construct(controls);
            var elapsedTicks = Stopwatch.GetTimestamp() - started;
            var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
            observations.Add(new
            {
                Operation = "construct_header_and_item",
                Sample = sample,
                ActualConstructedCount = controls.Length,
                AllocatedBytes = allocatedBytes,
                AllocatedBytesPerActualControl = (double)allocatedBytes / controls.Length,
                ElapsedTicks = elapsedTicks,
                GenerationBefore = generationBefore,
                GenerationAfter = CollectionCounts(),
            });
        }

        GC.KeepAlive(retained);
        GC.KeepAlive(warm);
    }

    /// <summary>Captures the actual loaded presentation module outside all measured intervals.</summary>
    /// <returns>The actual path, module identity and bytes hash.</returns>
    private static object CaptureRuntimeIdentity()
    {
        var assembly = typeof(Control).Assembly;
        using var stream = File.OpenRead(assembly.Location);
        string? sourceRoot = null;
        foreach (var metadata in typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (metadata.Key != "RpfSourceRoot")
            {
                continue;
            }

            sourceRoot = metadata.Value;
            break;
        }

        return new
        {
            AssemblyLocation = assembly.Location,
            assembly.ManifestModule.ModuleVersionId,
            AssemblySha256 = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(),
            SourceRoot = sourceRoot,
        };
    }

    /// <summary>Observes ordinary collection counts without controlling the collector.</summary>
    /// <returns>The collection counts outside the measured interval.</returns>
    private static object CollectionCounts() => new
    {
        GenZero = GC.CollectionCount(0),
        GenOne = GC.CollectionCount(1),
        GenTwo = GC.CollectionCount(LastGeneration),
    };

    /// <summary>Constructs actual independent header and item owners into the already allocated retained array.</summary>
    /// <param name="controls">The retained output array outside the measured interval.</param>
    private static void Construct(HeaderedItemsControl[] controls)
    {
        for (var index = 0; index < controls.Length; index++)
        {
            var control = new HeaderedItemsControl { Header = "Header" };
            _ = control.Items.Add("Item");
            control.Measure(new(LayoutExtent, LayoutExtent));
            controls[index] = control;
        }
    }

    /// <summary>Measures public layout invalidation with stable inherited header typography.</summary>
    /// <param name="owner">The actual retained header and item owner.</param>
    /// <param name="observations">The genuine allocation and timing observations.</param>
    private static void MeasureStableTypography(HeaderedItemsControl owner, List<object> observations)
    {
        var available = new Size(LayoutExtent, LayoutExtent);
        for (var warm = 0; warm < WarmCount; warm++)
        {
            owner.InvalidateMeasure();
            owner.Measure(available);
        }

        for (var sample = 0; sample < Samples; sample++)
        {
            var generationBefore = CollectionCounts();
            var allocated = GC.GetAllocatedBytesForCurrentThread();
            var started = Stopwatch.GetTimestamp();
            for (var iteration = 0; iteration < Iterations; iteration++)
            {
                owner.InvalidateMeasure();
                owner.Measure(available);
            }

            var elapsedTicks = Stopwatch.GetTimestamp() - started;
            var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
            observations.Add(new
            {
                Operation = "invalidate_and_measure_stable_header_typography",
                Sample = sample,
                Iterations,
                AllocatedBytes = allocatedBytes,
                ElapsedTicks = elapsedTicks,
                owner.FontSize,
                GenerationBefore = generationBefore,
                GenerationAfter = CollectionCounts(),
            });
        }
    }

    /// <summary>Times genuine header changes and cached measurement invalidation.</summary>
    /// <param name="owner">The actual owner retained throughout the workload.</param>
    /// <param name="observations">The measured observations.</param>
    private static void MeasureHeaderReplacement(HeaderedItemsControl owner, List<object> observations)
    {
        owner.Header = "Warm header";
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var iteration = 0; iteration < Iterations; iteration++)
        {
            owner.Header = iteration % HeaderChangePeriod == 0 ? null : "Current header";
            owner.Measure(new(LayoutExtent, LayoutExtent));
        }

        var elapsedTicks = Stopwatch.GetTimestamp() - started;
        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        observations.Add(new { Operation = "replace_and_measure_header", Iterations, AllocatedBytes = allocatedBytes, ElapsedTicks = elapsedTicks, owner.HasHeader });
    }

    /// <summary>Records actual foreign-thread rejection without substituting owner validation.</summary>
    /// <param name="owner">The actual owner thread's control.</param>
    /// <param name="observations">The observed rejection receipt.</param>
    private static void MeasureForeignRejection(HeaderedItemsControl owner, List<object> observations)
    {
        var rejected = 0;
        Exception? failure = null;
        var started = Stopwatch.GetTimestamp();
        var foreign = new Thread(() =>
        {
            try
            {
                for (var iteration = 0; iteration < Iterations; iteration++)
                {
                    try
                    {
                        owner.Header = "foreign";
                    }
                    catch (InvalidOperationException)
                    {
                        rejected++;
                    }
                }
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        foreign.Start();
        if (!foreign.Join(TimeSpan.FromSeconds(JoinSeconds)))
        {
            throw new TimeoutException("The foreign owner rejection workload timed out.");
        }

        var elapsedTicks = Stopwatch.GetTimestamp() - started;
        if (failure is not null || rejected != Iterations)
        {
            throw new InvalidOperationException("Actual foreign access did not reject every mutation.", failure);
        }

        observations.Add(new { Operation = "foreign_thread_header_rejection", Iterations, Rejected = rejected, ElapsedTicks = elapsedTicks });
    }

    /// <summary>Observes explicit retired ownership release without forcing or promising garbage collection.</summary>
    /// <param name="observations">The genuine ownership observation.</param>
    private static void ObserveRetiredRoot(List<object> observations)
    {
        var (root, weakOwner, cleared) = RetireOwner();
        observations.Add(new { Operation = "retired_root_ownership", TemplatedParentCleared = cleared, OwnerAliveAtObservation = weakOwner.TryGetTarget(out _) });
        GC.KeepAlive(root);
    }

    /// <summary>Records independently observable public contract predicates on the actual measured runtime.</summary>
    /// <param name="observations">The actual measured public-contract observations.</param>
    private static void ObservePublicContracts(List<object> observations)
    {
        var data = new object();
        var root = new Border();
        var owner = new HeaderedItemsControl { HeaderStringFormat = "Header: {0}" };
        owner.Resources[typeof(object)] = new DataTemplate { Factory = _ => root };
        owner.Header = data;
        owner.Measure(new(LayoutExtent, LayoutExtent));
        observations.Add(new
        {
            Operation = "public_contract_observations",
            InheritedApplyTemplatePresent = typeof(FrameworkElement).GetMethod(nameof(Control.ApplyTemplate), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) is not null,
            ImplicitTemplatePreservesData = ReferenceEquals(root.DataContext, data) && root.VisualParent is not null,
        });
        GC.KeepAlive(owner);
    }

    /// <summary>Retires a real owner outside the retention observation while its subtree remains strongly held.</summary>
    /// <returns>The genuine retired root, weak owner and public ownership result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (Border Root, WeakReference<Control> Owner, bool Cleared) RetireOwner()
    {
        var root = new Border { Child = new Border() };
        var control = new Control { Template = new ControlTemplate { Factory = _ => root } };
        var apply = typeof(Control).GetMethod(nameof(Control.ApplyTemplate), BindingFlags.Public | BindingFlags.Instance)
            ?? throw new MissingMethodException("The measured Control lacks ApplyTemplate.");
        _ = apply.Invoke(control, null);
        control.Template = null;
        return (root, new(control), root.TemplatedParent is null);
    }
}

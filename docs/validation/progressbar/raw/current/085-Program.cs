// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RPF.Platform.Rust;
using RPF.Presentation;

namespace RPF.ProgressBar.NativeProbe;

/// <summary>Observes real Rust traversal and public owner feedback without private state or synthetic input.</summary>
internal static class Program
{
    /// <summary>The actual hidden and prerender observation interval.</summary>
    private const int IntervalMilliseconds = 160;

    /// <summary>The polling sleep that permits real owner time to pass.</summary>
    private const int PollMilliseconds = 5;

    /// <summary>The deadline for a required actual feedback or external-input observation.</summary>
    private const int DeadlineSeconds = 15;

    /// <summary>The exact steady eligible-control notification target.</summary>
    private const int SteadyNotifications = 8;

    /// <summary>The fixed range value retained across every mode and visibility branch.</summary>
    private const double RangeValue = 75;

    /// <summary>Runs one fresh process with an actual native window and hashes its real inputs and runtime.</summary>
    /// <param name="args">SOURCE_ROOT LABEL final|base horizontal|vertical require-input|no-input.</param>
    /// <returns>Zero only after genuine requested observations and cleanup succeed.</returns>
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            Require(args.Length == 5, "Supply SOURCE_ROOT LABEL final|base horizontal|vertical require-input|no-input.");
            var root = Path.GetFullPath(args[0]);
            Require(Directory.Exists(root), "The guarded source snapshot does not exist.");
            Require(args[2] is "final" or "base", "The expected behavioral variant must be final or base.");
            Require(args[3] is "horizontal" or "vertical", "The actual axis must be horizontal or vertical.");
            Require(args[4] is "require-input" or "no-input", "Select whether a genuine external native button click is required.");
            var sourceBefore = SourceIdentity(root);
            var runtimeBefore = RuntimeIdentity();
            var observations = Observe(args[1], args[2] == "final", args[3] == "vertical", args[4] == "require-input");
            var sourceAfter = SourceIdentity(root);
            var runtimeAfter = RuntimeIdentity();
            Require(sourceBefore.SequenceEqual(sourceAfter), "Guarded authored inputs changed during observation.");
            Require(runtimeBefore.SequenceEqual(runtimeAfter), "Actual runtime bundle changed during observation.");
            var modules = new SortedDictionary<string, string>(StringComparer.Ordinal);
            using (var process = Process.GetCurrentProcess())
            {
                foreach (ProcessModule module in process.Modules)
                {
                    var filename = module.FileName;
                    if (Path.GetFileName(filename).Contains("rpf_window", StringComparison.Ordinal))
                    {
                        modules[filename] = FileHash(filename);
                    }
                }
            }

            Require(modules.Count == 1, "Exactly one actual loaded rpf_window native module must be attributed.");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                schema = "rpf-progress-native-observation-v1",
                claimedLabel = args[1],
                expectedVariant = args[2],
                axis = args[3],
                runtime = RuntimeInformation.FrameworkDescription,
                os = RuntimeInformation.OSDescription,
                architecture = RuntimeInformation.ProcessArchitecture.ToString(),
                sourceRoot = root,
                sourceBefore,
                sourceAfter,
                runtimeBefore,
                runtimeAfter,
                actuallyLoadedNativeModules = modules,
                observations,
                limits = "Actual virtual/native window owner observations; allocations include CLR dispatcher, layout, Skia and host pumping. Public eligible-control invalidations are not direct private Timer.Tick counts. PresentedFrames is a host counter, not FPS, physical hardware or WPF/Windows/macOS parity.",
            }));
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    /// <summary>Exercises first startup, steady native rendering, ancestor pause and genuine traversal resume.</summary>
    /// <param name="label">The externally searchable actual window label.</param>
    /// <param name="final">Whether ancestor-pause behavior is the expected implementation.</param>
    /// <param name="vertical">Whether to arrange the actual vertical track.</param>
    /// <param name="requireInput">Whether to await a real externally delivered native button click.</param>
    /// <returns>Actual phase, lifecycle and cleanup receipts.</returns>
    private static object Observe(string label, bool final, bool vertical, bool requireInput)
    {
        _ = PresentationRuntime.BeginApplicationConstruction();
        var previousFactory = PresentationRuntime.HostFactory;
        RustWpfBootstrap.Initialize();
        var inner = PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Real Rust bootstrap did not register its factory.");
        var factory = new CountingFactory(inner);
        PresentationRuntime.HostFactory = factory;
        var progress = new ObservedProgress
        {
            Width = vertical ? 24 : 240,
            Height = vertical ? 240 : 24,
            Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal,
            Value = RangeValue,
            Foreground = Brushes.Red,
            Background = Brushes.White,
        };
        var button = new Button { Content = "Click to begin progress validation", Width = 320, Height = 40 };
        var parent = new StackPanel();
        var hiddenParent = new StackPanel { Visibility = Visibility.Hidden };
        var intermediate = new StackPanel();
        var root = new StackPanel();
        intermediate.Children.Add(progress);
        parent.Children.Add(intermediate);
        root.Children.Add(button);
        root.Children.Add(parent);
        root.Children.Add(hiddenParent);
        var window = new Window { Title = "ProgressBar Native Gate " + label, Width = 360, Height = 360, Content = root };
        var inputCount = 0;
        var inputOnOwner = true;
        button.Click += (_, _) =>
        {
            inputCount++;
            inputOnOwner &= window.Dispatcher.CheckAccess();
        };
        var samples = new List<Sample>();
        var cleanupUnloaded = false;
        var hostClosed = false;
        try
        {
            window.Show();
            Pump(window, factory.Host);
            Require(progress.IsLoaded && progress.Renders > 0, "The actual Rust traversal did not render the loaded default track.");
            if (requireInput)
            {
                Until(window, factory.Host, () => inputCount > 0, true);
            }

            Require(inputOnOwner, "Real native button input left its owner thread.");
            samples.Add(Measure("first-start:setter-first-eligible-notification-native-traversal", progress, factory.Host, () =>
            {
                progress.IsIndeterminate = true;
                var afterSetter = progress.Invalidations;
                Until(window, factory.Host, () => progress.Invalidations > afterSetter, true);
            }));
            var firstPosition = progress.LastIndicator;
            Require(firstPosition is not null && progress.IndicatorRenders > 0, "Genuine native traversal produced no actual default indicator.");
            samples.Add(Measure("steady-active:native-traversal", progress, factory.Host, () =>
            {
                var target = progress.Invalidations + SteadyNotifications;
                Until(window, factory.Host, () => progress.Invalidations >= target, true);
            }));
            Require(progress.LastIndicator != firstPosition, "Actual active native traversal never moved the indicator.");
            var beforeHide = progress.LastIndicator;
            samples.Add(Measure("ancestor-hide-transition:property-next-delivered-stop-native-pumps", progress, factory.Host, () =>
            {
                parent.Visibility = Visibility.Hidden;
                For(window, factory.Host, IntervalMilliseconds, true);
            }));
            var hidden = Measure("ancestor-hidden-steady:native-pumps", progress, factory.Host, () => For(window, factory.Host, IntervalMilliseconds, true));
            samples.Add(hidden);
            Require(hidden.Renders == 0 && hidden.IndicatorRenders == 0 && hidden.PresentedFrames > 0, "Hidden traversal did not prune the control while the actual host continued presenting.");
            Require(final ? hidden.Invalidations == 0 : hidden.Invalidations > 0, "Actual hidden feedback did not match the selected final/base expectation.");
            Require(progress.IsLoaded, "Hiding a visual ancestor unexpectedly unloaded the actual control.");
            var showWithoutRender = Measure("ancestor-show-before-traversal:dispatcher-only", progress, factory.Host, () =>
            {
                parent.Visibility = Visibility.Visible;
                For(window, factory.Host, IntervalMilliseconds, false);
            });
            samples.Add(showWithoutRender);
            Require(final ? showWithoutRender.Invalidations == 0 : showWithoutRender.Invalidations > 0, "Actual visible prerender feedback did not match the final/base expectation.");
            var resume = Measure("ancestor-show-first-genuine-native-traversal", progress, factory.Host, factory.Host.Pump);
            samples.Add(resume);
            Require(resume.Renders > 0 && resume.IndicatorRenders > 0 && resume.PresentedFrames > 0, "Actual native traversal did not reach the visible control.");
            Require(!final || progress.LastIndicator == beforeHide, "Final resumed traversal advanced the phase without an eligible delivered tick.");
            samples.Add(Measure("resumed-active:first-eligible-notification-native-traversal", progress, factory.Host, () =>
            {
                var start = progress.Invalidations;
                Until(window, factory.Host, () => progress.Invalidations > start, true);
            }));
            Require(progress.LastIndicator != beforeHide, "The genuinely resumed native indicator did not advance.");
            samples.Add(Measure("own-hide:property-native-pumps", progress, factory.Host, () =>
            {
                progress.Visibility = Visibility.Hidden;
                For(window, factory.Host, IntervalMilliseconds, true);
            }));
            var ownHidden = Measure("own-hidden-steady:native-pumps", progress, factory.Host, () => For(window, factory.Host, IntervalMilliseconds, true));
            samples.Add(ownHidden);
            Require(ownHidden.Invalidations == 0 && ownHidden.Renders == 0, "Own-hidden control continued real feedback work.");
            progress.Visibility = Visibility.Visible;
            Pump(window, factory.Host);
            var restored = progress.LastIndicator;
            var restoreStart = progress.Invalidations;
            Until(window, factory.Host, () => progress.Invalidations > restoreStart, true);
            Require(progress.LastIndicator != restored, "Own-visible feedback failed to resume after genuine traversal.");
            Require(parent.Children.Remove(intermediate), "Actual intermediate subtree was absent from the visible parent.");
            hiddenParent.Children.Add(intermediate);
            For(window, factory.Host, IntervalMilliseconds, true);
            var reparentHidden = Measure("intermediate-reparent-hidden-steady:native-pumps", progress, factory.Host, () => For(window, factory.Host, IntervalMilliseconds, true));
            samples.Add(reparentHidden);
            Require(progress.IsLoaded && reparentHidden.Renders == 0 && (final ? reparentHidden.Invalidations == 0 : reparentHidden.Invalidations > 0), "Actual reparented current hidden route did not govern traversal and feedback.");
            Require(hiddenParent.Children.Remove(intermediate), "Actual intermediate subtree was absent from the hidden parent.");
            parent.Children.Add(intermediate);
            var reparentVisible = Measure("intermediate-reparent-visible-before-traversal:dispatcher-only", progress, factory.Host, () => For(window, factory.Host, IntervalMilliseconds, false));
            samples.Add(reparentVisible);
            Require(progress.IsLoaded && (final ? reparentVisible.Invalidations == 0 : reparentVisible.Invalidations > 0), "Actual reparented visible route did not preserve the expected prerender feedback policy.");
            Pump(window, factory.Host);
            var reparentPosition = progress.LastIndicator;
            var reparentStart = progress.Invalidations;
            Until(window, factory.Host, () => progress.Invalidations > reparentStart, true);
            Require(progress.LastIndicator != reparentPosition, "Genuine native traversal failed to resume the reparented default track.");
            hiddenParent.Visibility = Visibility.Visible;
            hiddenParent.Visibility = Visibility.Hidden;
            var formerRoute = Measure("former-ancestor-change:current-route-active-native-traversal", progress, factory.Host, () =>
            {
                var start = progress.Invalidations;
                Until(window, factory.Host, () => progress.Invalidations > start, true);
            });
            samples.Add(formerRoute);
            Require(formerRoute.Invalidations > 0 && ReferenceEquals(intermediate.VisualParent, parent), "Former hidden ancestor retained control of actual reparented feedback.");
            progress.Template = new ControlTemplate { Factory = static _ => new Border() };
            For(window, factory.Host, IntervalMilliseconds, true);
            var custom = Measure("custom-template-steady:native-traversal", progress, factory.Host, () => For(window, factory.Host, IntervalMilliseconds, true));
            samples.Add(custom);
            Require(custom.Invalidations == 0 && custom.IndicatorRenders == 0, "Supplied template continued default progress feedback.");
            progress.Template = null;
            Pump(window, factory.Host);
            progress.IsIndeterminate = false;
            var determinate = Measure("determinate-steady:native-traversal", progress, factory.Host, () => For(window, factory.Host, IntervalMilliseconds, true));
            samples.Add(determinate);
            Require(determinate.Invalidations == 0 && determinate.IndicatorRenders > 0, "Determinate default traversal failed to retire feedback or draw.");
            var bounds = progress.LastIndicator ?? throw new InvalidOperationException("No actual determinate indicator was traversed.");
            var longExtent = vertical ? progress.RenderSize.Height - 2 : progress.RenderSize.Width - 2;
            Require(Math.Abs((vertical ? bounds.Height : bounds.Width) - (longExtent * RangeValue / 100)) < 0.001, "Actual determinate traversal did not reflect the preserved numeric value.");
            Require(progress.Value == RangeValue && progress.AllCallbacksOnOwner, "Progress feedback changed its range or escaped its genuine owner.");
        }
        finally
        {
            try
            {
                window.Close();
                window.Dispatcher.Pump();
                cleanupUnloaded = !progress.IsLoaded;
                hostClosed = factory.HostOrNull?.IsOpen == false;
            }
            finally
            {
                try
                {
                    window.Dispatcher.InvokeShutdown();
                }
                finally
                {
                    PresentationRuntime.HostFactory = previousFactory;
                }
            }
        }

        Require(cleanupUnloaded && hostClosed && progress.Loads >= 1 && progress.Loads == progress.Unloads && factory.Creates == 1 && factory.Host.Disposals == 1, "Actual load/unload/host lifecycle cleanup did not balance the real ownership transitions and retire exactly one real host.");
        return new
        {
            inputRequired = requireInput,
            actualNativeButtonClicks = inputCount,
            allNativeInputCallbacksOnOwner = inputOnOwner,
            ownerThread = Environment.CurrentManagedThreadId,
            allProgressCallbacksOnOwner = progress.AllCallbacksOnOwner,
            actualLoads = progress.Loads,
            actualUnloads = progress.Unloads,
            actualHostCreates = factory.Creates,
            actualHostDisposals = factory.Host.Disposals,
            cleanupUnloaded,
            hostClosed,
            samples,
        };
    }

    /// <summary>Measures the full real owner action without JSON, hashes or receipt allocation inside the interval.</summary>
    /// <param name="name">The literal measured profile.</param>
    /// <param name="progress">The actually traversed control.</param>
    /// <param name="host">The actual native host.</param>
    /// <param name="action">The real synchronous owner work.</param>
    /// <returns>Raw current-thread allocation, wall-time, GC and actual event/render/presentation counts.</returns>
    private static Sample Measure(string name, ObservedProgress progress, CountingHost host, Action action)
    {
        var invalidations = progress.Invalidations;
        var renders = progress.Renders;
        var indicators = progress.IndicatorRenders;
        var frames = host.Native.PresentedFrames;
        var pumps = host.Pumps;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
        var beforeTime = Stopwatch.GetTimestamp();
        action();
        var afterTime = Stopwatch.GetTimestamp();
        var afterBytes = GC.GetAllocatedBytesForCurrentThread();
        return new(name, afterBytes - beforeBytes, Stopwatch.GetElapsedTime(beforeTime, afterTime).TotalSeconds,
            progress.Invalidations - invalidations, progress.Renders - renders, progress.IndicatorRenders - indicators,
            host.Native.PresentedFrames - frames, host.Pumps - pumps,
            GC.CollectionCount(0) - gen0, GC.CollectionCount(1) - gen1, GC.CollectionCount(2) - gen2);
    }

    /// <summary>Pumps only the actual owner and optional actual native traversal until a required public observation.</summary>
    /// <param name="window">The real Window owner.</param>
    /// <param name="host">The real native host.</param>
    /// <param name="ready">The public observation predicate.</param>
    /// <param name="render">Whether actual host traversal is permitted.</param>
    private static void Until(Window window, CountingHost host, Func<bool> ready, bool render)
    {
        var started = Stopwatch.GetTimestamp();
        while (!ready())
        {
            Require(Stopwatch.GetElapsedTime(started).TotalSeconds < DeadlineSeconds, "Required actual native/owner observation timed out.");
            window.Dispatcher.Pump();
            if (render)
            {
                host.Pump();
                Require(host.IsOpen, "Actual native window closed during observation.");
            }

            Thread.Sleep(PollMilliseconds);
        }
    }

    /// <summary>Observes real elapsed time without advancing private phase or manufacturing timer callbacks.</summary>
    /// <param name="window">The actual Window owner.</param>
    /// <param name="host">The actual native host.</param>
    /// <param name="milliseconds">The minimum actual elapsed observation duration.</param>
    /// <param name="render">Whether real native traversal should run.</param>
    private static void For(Window window, CountingHost host, int milliseconds, bool render)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started).TotalMilliseconds < milliseconds)
        {
            window.Dispatcher.Pump();
            if (render)
            {
                host.Pump();
                Require(host.IsOpen, "Actual native window closed during observation.");
            }

            Thread.Sleep(PollMilliseconds);
        }
    }

    /// <summary>Pumps actual owner work followed by actual native host traversal.</summary>
    /// <param name="window">The owner Window.</param>
    /// <param name="host">The actual host.</param>
    private static void Pump(Window window, CountingHost host)
    {
        window.Dispatcher.Pump();
        host.Pump();
    }

    /// <summary>Fingerprints actual authored inputs and inherited local configuration outside timed regions.</summary>
    /// <param name="root">The actual explicitly guarded source snapshot.</param>
    /// <returns>The sorted actual input hash map.</returns>
    private static SortedDictionary<string, string> SourceIdentity(string root)
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        string[] directories = ["src", "native", "schema", "build", "scripts"];
        foreach (var directory in directories)
        {
            var path = Path.Combine(root, directory);
            if (!Directory.Exists(path))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
                var excluded = relative.Split('/').Any(static part => part is "bin" or "obj" or "artifacts" or "target" or ".git");
                if (!excluded)
                {
                    result[file] = FileHash(file);
                }
            }
        }

        string[] names = ["Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json", ".editorconfig", "NuGet.Config", "NuGet.config"];
        for (var directory = new DirectoryInfo(root); directory is not null; directory = directory.Parent)
        {
            foreach (var name in names)
            {
                var file = Path.Combine(directory.FullName, name);
                if (File.Exists(file))
                {
                    result[file] = FileHash(file);
                }
            }
        }

        var definition = DefinitionPath();
        Require(File.Exists(definition), "The actual compiled probe source is unavailable for attribution.");
        result[definition] = FileHash(definition);
        var project = Path.Combine(Path.GetDirectoryName(definition)!, "RPF.ProgressBar.Native.csproj");
        Require(File.Exists(project), "The actual compiled probe project is unavailable for attribution.");
        result[project] = FileHash(project);
        return result;
    }

    /// <summary>Locates the actual compiled definition without guessing a separate staging label.</summary>
    /// <param name="path">The compiler-recorded actual source path.</param>
    /// <returns>The actual compiled source path.</returns>
    private static string DefinitionPath([CallerFilePath] string path = "") => path;

    /// <summary>Hashes the actual runtime bundle that this fresh process executes.</summary>
    /// <returns>Every file under the actual output directory before or after observation.</returns>
    private static SortedDictionary<string, string> RuntimeIdentity()
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(AppContext.BaseDirectory, "*", SearchOption.AllDirectories))
        {
            result[file] = FileHash(file);
        }

        return result;
    }

    /// <summary>Hashes the actual open file bytes.</summary>
    /// <param name="path">The attributed actual file.</param>
    /// <returns>The actual lower-case SHA-256.</returns>
    private static string FileHash(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
    }

    /// <summary>Rejects a genuinely missing public observation.</summary>
    /// <param name="condition">The actual predicate.</param>
    /// <param name="message">The unmet acceptance requirement.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Stores raw actually observed counts without inventing direct private timer events.</summary>
    /// <param name="Name">The explicit complete measured operation.</param>
    /// <param name="AllocatedBytes">Actual owner-current-thread allocated bytes.</param>
    /// <param name="ElapsedSeconds">Actual monotonic elapsed seconds.</param>
    /// <param name="Invalidations">Actual control Invalidated callbacks.</param>
    /// <param name="Renders">Actual traversed OnRender callbacks.</param>
    /// <param name="IndicatorRenders">Actual default indicator commands seen after base OnRender.</param>
    /// <param name="PresentedFrames">Actual native host presentation counter delta.</param>
    /// <param name="HostPumps">Actual wrapper Pump calls.</param>
    /// <param name="Gen0">Actual generation-zero collection delta.</param>
    /// <param name="Gen1">Actual generation-one collection delta.</param>
    /// <param name="Gen2">Actual generation-two collection delta.</param>
    private sealed record Sample(string Name, long AllocatedBytes, double ElapsedSeconds, int Invalidations, int Renders, int IndicatorRenders, long PresentedFrames, int HostPumps, int Gen0, int Gen1, int Gen2);

    /// <summary>Observes only genuine native traversal into the actual production default render body.</summary>
    private sealed class ObservedProgress : System.Windows.Controls.ProgressBar
    {
        /// <summary>Initializes actual public lifecycle and invalidation observers.</summary>
        public ObservedProgress()
        {
            Invalidated += (_, _) =>
            {
                Invalidations++;
                AllCallbacksOnOwner &= Dispatcher.CheckAccess();
            };
            Loaded += (_, _) =>
            {
                Loads++;
                AllCallbacksOnOwner &= Dispatcher.CheckAccess();
            };
            Unloaded += (_, _) =>
            {
                Unloads++;
                AllCallbacksOnOwner &= Dispatcher.CheckAccess();
            };
        }

        /// <summary>Gets actual public invalidation callbacks.</summary>
        public int Invalidations { get; private set; }

        /// <summary>Gets actual traversal callbacks.</summary>
        public int Renders { get; private set; }

        /// <summary>Gets actual default indicator draws observed after base rendering.</summary>
        public int IndicatorRenders { get; private set; }

        /// <summary>Gets actual routed loaded callbacks.</summary>
        public int Loads { get; private set; }

        /// <summary>Gets actual routed unloaded callbacks.</summary>
        public int Unloads { get; private set; }

        /// <summary>Gets whether every observed callback ran on its real Dispatcher owner.</summary>
        public bool AllCallbacksOnOwner { get; private set; } = true;

        /// <summary>Gets the actual last default retained indicator geometry.</summary>
        public Rect? LastIndicator { get; private set; }

        /// <summary>Records actual base rendering reached by the real Rust host's Skia traversal.</summary>
        /// <param name="drawingContext">The real host traversal's actual retained context.</param>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            Renders++;
            AllCallbacksOnOwner &= Dispatcher.CheckAccess();
            if (Template is null && drawingContext.Commands.Count == 2 && drawingContext.Commands[1] is RectangleDrawCommand indicator)
            {
                IndicatorRenders++;
                LastIndicator = indicator.Rect;
            }
        }
    }

    /// <summary>Wraps the real bootstrap factory and attributes exactly one actual acquired Rust host.</summary>
    /// <param name="inner">The genuine registered bootstrap factory.</param>
    private sealed class CountingFactory(IPresentationHostFactory inner) : IPresentationHostFactory
    {
        /// <summary>Gets actual factory acquisition count.</summary>
        public int Creates { get; private set; }

        /// <summary>Gets the genuinely acquired host, if construction reached it.</summary>
        public CountingHost? HostOrNull { get; private set; }

        /// <summary>Gets the genuinely acquired actual host.</summary>
        public CountingHost Host => HostOrNull ?? throw new InvalidOperationException("No actual Rust host was acquired.");

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            var actual = inner.Create(window);
            Require(actual is RustWpfWindow, "Bootstrap did not return a genuine RustWpfWindow.");
            Creates++;
            HostOrNull = new((RustWpfWindow)actual);
            return HostOrNull;
        }
    }

    /// <summary>Counts calls to a genuine native host without implementing its native event or rendering behavior.</summary>
    /// <param name="native">The genuinely acquired Rust window.</param>
    private sealed class CountingHost(RustWpfWindow native) : IWindowHost
    {
        /// <summary>Gets the actual unmodified native host counter source.</summary>
        public RustWpfWindow Native { get; } = native;

        /// <summary>Gets real host pump invocations.</summary>
        public int Pumps { get; private set; }

        /// <summary>Gets actual one-time wrapper disposal transitions.</summary>
        public int Disposals { get; private set; }

        /// <inheritdoc/>
        public bool IsOpen => Native.IsOpen;

        /// <inheritdoc/>
        public bool Topmost { get => Native.Topmost; set => Native.Topmost = value; }

        /// <inheritdoc/>
        public void Show() => Native.Show();

        /// <inheritdoc/>
        public void Pump()
        {
            Pumps++;
            Native.Pump();
        }

        /// <inheritdoc/>
        public void Invalidate() => Native.Invalidate();

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Disposals == 0)
            {
                Disposals++;
                Native.Dispose();
            }
        }
    }
}

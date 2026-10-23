// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RPF.Platform;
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

    /// <summary>The unchanged combined default-track border inset.</summary>
    private const double BorderInset = 2;

    /// <summary>The unchanged default range maximum.</summary>
    private const double RangeMaximum = 100;

    /// <summary>The unchanged retained determinate geometry acceptance tolerance.</summary>
    private const double GeometryTolerance = 0.001;

    /// <summary>The actual oldest GC generation observed without collecting.</summary>
    private const int OldestGeneration = 2;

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

            Require(modules.Count == 0, "The window layer is managed; no rpf_window native module may be loaded.");
            WriteJson(new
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
                limits = "Actual virtual/native window owner observations; allocations include CLR dispatcher, layout, Skia and host pumping. "
                    + "Public eligible-control invalidations are not direct private Timer.Tick counts. "
                    + "PresentedFrames is a host counter, not FPS, physical hardware or WPF/Windows/macOS parity.",
            });
            return 0;
        }
        catch (Exception exception)
        {
            WriteError(exception);
            return 1;
        }
    }

    /// <summary>Writes the actual CLI receipt to its standard output stream outside measured regions.</summary>
    /// <param name="value">The genuine observed receipt.</param>
    private static void WriteJson(object value)
    {
        using var output = Console.OpenStandardOutput();
        JsonSerializer.Serialize(output, value, value.GetType());
        output.Write(Encoding.UTF8.GetBytes(Environment.NewLine));
        output.Flush();
    }

    /// <summary>Writes the actual CLI failure to standard error without replacing its failure status.</summary>
    /// <param name="exception">The genuine observation or runtime error.</param>
    private static void WriteError(Exception exception)
    {
        using var output = Console.OpenStandardError();
        output.Write(Encoding.UTF8.GetBytes($"{exception}{Environment.NewLine}"));
        output.Flush();
    }

    /// <summary>Exercises the same actual startup, native feedback, current-route and cleanup phase order.</summary>
    /// <param name="label">The externally searchable actual window label.</param>
    /// <param name="final">Whether ancestor pause is the expected implementation.</param>
    /// <param name="vertical">Whether the actual track is vertical.</param>
    /// <param name="requireInput">Whether actual external native input is required.</param>
    /// <returns>The same actual phase, lifecycle and cleanup receipt.</returns>
    private static object Observe(string label, bool final, bool vertical, bool requireInput)
    {
        var context = new ObservationContext(label, final, vertical, requireInput);
        try
        {
            context.ShowAndObserveInput();
            ObserveActive(context);
            var beforeHide = context.Progress.LastIndicator;
            ObserveAncestorPause(context);
            ObserveAncestorResume(context, beforeHide);
            ObserveOwnVisibility(context);
            ObserveReparent(context);
            ObserveModes(context);
        }
        finally
        {
            context.Cleanup();
        }

        context.RequireCleanup();
        return context.BuildReceipt();
    }

    /// <summary>Executes the unchanged ObserveActive phase actions and acceptance assertions.</summary>
    /// <param name="context">The actual shared owner/native observation state.</param>
    private static void ObserveActive(ObservationContext context)
    {
        var progress = context.Progress;
        var factory = context.Factory;
        var window = context.Window;
        var samples = context.Samples;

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
    }

    /// <summary>Executes the unchanged ObserveAncestorPause phase actions and acceptance assertions.</summary>
    /// <param name="context">The actual shared owner/native observation state.</param>
    private static void ObserveAncestorPause(ObservationContext context)
    {
        var progress = context.Progress;
        var factory = context.Factory;
        var window = context.Window;
        var samples = context.Samples;
        var parent = context.Parent;
        var final = context.Final;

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
    }

    /// <summary>Executes the unchanged ObserveAncestorResume phase actions and acceptance assertions.</summary>
    /// <param name="context">The actual shared owner/native observation state.</param>
    /// <param name="beforeHide">The genuinely traversed position immediately before ancestor hiding.</param>
    private static void ObserveAncestorResume(ObservationContext context, Rect? beforeHide)
    {
        var progress = context.Progress;
        var factory = context.Factory;
        var window = context.Window;
        var samples = context.Samples;
        var parent = context.Parent;
        var final = context.Final;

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
    }

    /// <summary>Executes the unchanged ObserveOwnVisibility phase actions and acceptance assertions.</summary>
    /// <param name="context">The actual shared owner/native observation state.</param>
    private static void ObserveOwnVisibility(ObservationContext context)
    {
        var progress = context.Progress;
        var factory = context.Factory;
        var window = context.Window;
        var samples = context.Samples;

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
    }

    /// <summary>Executes the unchanged ObserveReparent phase actions and acceptance assertions.</summary>
    /// <param name="context">The actual shared owner/native observation state.</param>
    private static void ObserveReparent(ObservationContext context)
    {
        var progress = context.Progress;
        var factory = context.Factory;
        var window = context.Window;
        var samples = context.Samples;
        var parent = context.Parent;
        var final = context.Final;
        var hiddenParent = context.HiddenParent;
        var intermediate = context.Intermediate;

        Require(parent.Children.Remove(intermediate), "Actual intermediate subtree was absent from the visible parent.");
        _ = hiddenParent.Children.Add(intermediate);
        For(window, factory.Host, IntervalMilliseconds, true);
        var reparentHidden = Measure("intermediate-reparent-hidden-steady:native-pumps", progress, factory.Host, () => For(window, factory.Host, IntervalMilliseconds, true));
        samples.Add(reparentHidden);
        Require(
            progress.IsLoaded && reparentHidden.Renders == 0 && (final ? reparentHidden.Invalidations == 0 : reparentHidden.Invalidations > 0),
            "Actual reparented current hidden route did not govern traversal and feedback.");
        Require(hiddenParent.Children.Remove(intermediate), "Actual intermediate subtree was absent from the hidden parent.");
        _ = parent.Children.Add(intermediate);
        var reparentVisible = Measure("intermediate-reparent-visible-before-traversal:dispatcher-only", progress, factory.Host, () => For(window, factory.Host, IntervalMilliseconds, false));
        samples.Add(reparentVisible);
        Require(
            progress.IsLoaded && (final ? reparentVisible.Invalidations == 0 : reparentVisible.Invalidations > 0),
            "Actual reparented visible route did not preserve the expected prerender feedback policy.");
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
    }

    /// <summary>Executes the unchanged ObserveModes phase actions and acceptance assertions.</summary>
    /// <param name="context">The actual shared owner/native observation state.</param>
    private static void ObserveModes(ObservationContext context)
    {
        var progress = context.Progress;
        var factory = context.Factory;
        var window = context.Window;
        var samples = context.Samples;
        var vertical = context.Vertical;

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
        var longExtent = vertical ? progress.RenderSize.Height - BorderInset : progress.RenderSize.Width - BorderInset;
        Require(
            Math.Abs((vertical ? bounds.Height : bounds.Width) - (longExtent * RangeValue / RangeMaximum)) < GeometryTolerance,
            "Actual determinate traversal did not reflect the preserved numeric value.");
        Require(
            BitConverter.DoubleToInt64Bits(progress.Value) == BitConverter.DoubleToInt64Bits(RangeValue) && progress.AllCallbacksOnOwner,
            "Progress feedback changed its range or escaped its genuine owner.");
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
        var gen2 = GC.CollectionCount(OldestGeneration);
        var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
        var beforeTime = Stopwatch.GetTimestamp();
        action();
        var afterTime = Stopwatch.GetTimestamp();
        var afterBytes = GC.GetAllocatedBytesForCurrentThread();
        return new(
            name,
            afterBytes - beforeBytes,
            Stopwatch.GetElapsedTime(beforeTime, afterTime).TotalSeconds,
            progress.Invalidations - invalidations,
            progress.Renders - renders,
            progress.IndicatorRenders - indicators,
            host.Native.PresentedFrames - frames,
            host.Pumps - pumps,
            GC.CollectionCount(0) - gen0,
            GC.CollectionCount(1) - gen1,
            GC.CollectionCount(OldestGeneration) - gen2);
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
        foreach (var directory in new[] { "src", "native", "schema", "build", "scripts" })
        {
            var path = Path.Combine(root, directory);
            if (!Directory.Exists(path))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
                if (!HasExcludedSegment(relative))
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

    /// <summary>Checks the identical authored-input path exclusions through explicit iteration.</summary>
    /// <param name="relative">The actual normalized relative source path.</param>
    /// <returns>Whether the path contains an originally excluded generated-output segment.</returns>
    private static bool HasExcludedSegment(string relative)
    {
        foreach (var part in relative.Split('/'))
        {
            if (part is "bin" or "obj" or "artifacts" or "target" or ".git")
            {
                return true;
            }
        }

        return false;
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
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Retains only the actual owner/native state shared by the unchanged observation phases.</summary>
    private sealed class ObservationContext
    {
        /// <summary>The unchanged short-axis track extent.</summary>
        private const double TrackCrossExtent = 24;

        /// <summary>The unchanged long-axis track extent.</summary>
        private const double TrackLongExtent = 240;

        /// <summary>The unchanged actual native-input button width.</summary>
        private const double InputButtonWidth = 320;

        /// <summary>The unchanged actual native-input button height.</summary>
        private const double InputButtonHeight = 40;

        /// <summary>The unchanged actual native Window dimensions.</summary>
        private const double WindowExtent = 360;

        /// <summary>The genuine prior nullable public host factory restored after cleanup.</summary>
        private readonly IPresentationHostFactory? _previousFactory;

        /// <summary>Initializes a new instance of the <see cref="ObservationContext"/> class.</summary>
        /// <param name="label">The actual native window label.</param>
        /// <param name="final">The selected actual expected implementation.</param>
        /// <param name="vertical">The selected real track orientation.</param>
        /// <param name="requireInput">Whether a genuine external native click is required.</param>
        public ObservationContext(string label, bool final, bool vertical, bool requireInput)
        {
            _ = PresentationRuntime.BeginApplicationConstruction();
            _previousFactory = PresentationRuntime.HostFactory;
            RPF.Platform.Linux.LinuxWpfBootstrap.Initialize();
            var inner = PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Real Rust bootstrap did not register its factory.");
            Factory = new(inner);
            PresentationRuntime.HostFactory = Factory;
            Progress = new()
            {
                Width = vertical ? TrackCrossExtent : TrackLongExtent,
                Height = vertical ? TrackLongExtent : TrackCrossExtent,
                Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal,
                Value = RangeValue,
                Foreground = Brushes.Red,
                Background = Brushes.White,
            };
            var button = new Button { Content = "Click to begin progress validation", Width = InputButtonWidth, Height = InputButtonHeight };
            Parent = new();
            HiddenParent = new() { Visibility = Visibility.Hidden };
            Intermediate = new();
            var root = new StackPanel();
            _ = Intermediate.Children.Add(Progress);
            _ = Parent.Children.Add(Intermediate);
            _ = root.Children.Add(button);
            _ = root.Children.Add(Parent);
            _ = root.Children.Add(HiddenParent);
            Window = new() { Title = $"ProgressBar Native Gate {label}", Width = WindowExtent, Height = WindowExtent, Content = root };
            button.Click += (_, _) =>
            {
                InputCount++;
                InputOnOwner &= Window.Dispatcher.CheckAccess();
            };
            Final = final;
            Vertical = vertical;
            RequireInput = requireInput;
        }

        /// <summary>Gets the actual observed production control.</summary>
        public ObservedProgress Progress { get; }

        /// <summary>Gets the actual bootstrap factory wrapper.</summary>
        public CountingFactory Factory { get; }

        /// <summary>Gets the actual native owner Window.</summary>
        public Window Window { get; }

        /// <summary>Gets the current visible-route owner.</summary>
        public StackPanel Parent { get; }

        /// <summary>Gets the actual current hidden-route owner.</summary>
        public StackPanel HiddenParent { get; }

        /// <summary>Gets the real intermediate subtree reparented by public operations.</summary>
        public StackPanel Intermediate { get; }

        /// <summary>Gets the actual receipts created after each measured region.</summary>
        public List<Sample> Samples { get; } = [];

        /// <summary>Gets the selected expected implementation.</summary>
        public bool Final { get; }

        /// <summary>Gets the actual track axis.</summary>
        public bool Vertical { get; }

        /// <summary>Gets whether real external native input is required.</summary>
        public bool RequireInput { get; }

        /// <summary>Gets actual observed native button clicks.</summary>
        public int InputCount { get; private set; }

        /// <summary>Gets actual native-input callback ownership.</summary>
        public bool InputOnOwner { get; private set; } = true;

        /// <summary>Gets the observed actual unload after mandatory cleanup.</summary>
        public bool CleanupUnloaded { get; private set; }

        /// <summary>Gets the observed actual host close after mandatory cleanup.</summary>
        public bool HostClosed { get; private set; }

        /// <summary>Presents the actual Window and observes optional genuine external input before timing.</summary>
        public void ShowAndObserveInput()
        {
            Window.Show();
            Pump(Window, Factory.Host);
            Require(Progress.IsLoaded && Progress.Renders > 0, "The actual Rust traversal did not render the loaded default track.");
            if (RequireInput)
            {
                Until(Window, Factory.Host, () => InputCount > 0, true);
            }

            Require(InputOnOwner, "Real native button input left its owner thread.");
        }

        /// <summary>Preserves the original mandatory Window/dispatcher/public-factory cleanup nesting.</summary>
        public void Cleanup()
        {
            try
            {
                Window.Close();
                Window.Dispatcher.Pump();
                CleanupUnloaded = !Progress.IsLoaded;
                HostClosed = Factory.HostOrNull?.IsOpen == false;
            }
            finally
            {
                try
                {
                    Window.Dispatcher.InvokeShutdown();
                }
                finally
                {
                    PresentationRuntime.HostFactory = _previousFactory;
                }
            }
        }

        /// <summary>Checks the same actual balanced subtree transitions and one real host retirement.</summary>
        public void RequireCleanup() => Require(
            CleanupUnloaded && HostClosed && Progress.Loads >= 1 && Progress.Loads == Progress.Unloads && Factory.Creates == 1 && Factory.Host.Disposals == 1,
            "Actual load/unload/host lifecycle cleanup did not balance the real ownership transitions and retire exactly one real host.");

        /// <summary>Creates the same public observation fields after mandatory cleanup and all timed regions.</summary>
        /// <returns>The unchanged actual lifecycle/input/phase receipt values.</returns>
        public object BuildReceipt() => new
        {
            inputRequired = RequireInput,
            actualNativeButtonClicks = InputCount,
            allNativeInputCallbacksOnOwner = InputOnOwner,
            ownerThread = Environment.CurrentManagedThreadId,
            allProgressCallbacksOnOwner = Progress.AllCallbacksOnOwner,
            actualLoads = Progress.Loads,
            actualUnloads = Progress.Unloads,
            actualHostCreates = Factory.Creates,
            actualHostDisposals = Factory.Host.Disposals,
            cleanupUnloaded = CleanupUnloaded,
            hostClosed = HostClosed,
            samples = Samples,
        };
    }

    /// <summary>Observes only genuine native traversal into the actual production default render body.</summary>
    private sealed class ObservedProgress : System.Windows.Controls.ProgressBar
    {
        /// <summary>The actual default track plus indicator command count.</summary>
        private const int ChromeCommands = 2;

        /// <summary>Initializes a new instance of the <see cref="ObservedProgress"/> class.</summary>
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
            if (Template is not null || drawingContext is not RPF.Presentation.DrawingRecorder recorder || recorder.Commands.Count != ChromeCommands || recorder.Commands[1] is not RectangleDrawCommand indicator)
            {
                return;
            }

            IndicatorRenders++;
            LastIndicator = indicator.Rect;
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
            Require(actual is PlatformWpfWindow, "Bootstrap did not return a genuine PlatformWpfWindow.");
            Creates++;
            HostOrNull = new((PlatformWpfWindow)actual);
            return HostOrNull;
        }
    }

    /// <summary>Counts calls to a genuine native host without implementing its native event or rendering behavior.</summary>
    /// <param name="native">The genuinely acquired Rust window.</param>
    private sealed class CountingHost(PlatformWpfWindow native) : IWindowHost
    {
        /// <summary>Gets the actual unmodified native host counter source.</summary>
        public PlatformWpfWindow Native { get; } = native;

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
            if (Disposals != 0)
            {
                return;
            }

            Disposals++;
            Native.Dispose();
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
    private sealed record Sample(
        string Name,
        long AllocatedBytes,
        double ElapsedSeconds,
        int Invalidations,
        int Renders,
        int IndicatorRenders,
        long PresentedFrames,
        int HostPumps,
        int Gen0,
        int Gen1,
        int Gen2);
}

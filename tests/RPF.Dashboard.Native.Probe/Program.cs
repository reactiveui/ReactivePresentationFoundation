// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using DesktopControlLab;
using RPF.Media;
using RPF.Media.Rust;
using RPF.Platform.Rust;
using RPF.Presentation;
using RPF.Sdk.Internal;
using RPF.Viewport.Rust;
using SkiaSharp;

internal static partial class Program
{
    private static readonly string[] NativeSourceNames = ["rpf-media", "rpf-viewport-native"];
    private static async Task<int> Main(string[] args)
    {
        try
        {
            Require(args.Length == 1, "Supply one explicit native-run manifest.");
            var input = JsonSerializer.Deserialize(File.ReadAllBytes(args[0]), ProbeJsonContext.Default.RunInput) ??
                throw new InvalidDataException("Manifest missing.");
            Require(input.DeadlineSeconds is >= 15 and <= 180, "Deadline must be bounded to 15..180 seconds.");
            Require(input.Guards.Length >= 3, "Explicit source/runtime/native/fixture guards required.");
            Require(input.Guards.Any(guard => guard.Kind == "source") && input.Guards.Any(guard => guard.Kind == "runtime"), "Source and managed-runtime guards must be supplied explicitly.");
            foreach (var guard in input.Guards) Verify(guard);
            Require(input.NativeSources.Length == 2 && input.NativeSources.Select(group => group.Name).Order(StringComparer.Ordinal).SequenceEqual(NativeSourceNames), "Both current native source groups are required.");
            foreach (var group in input.NativeSources)
            {
                Require(input.Guards.Any(guard => Path.GetFullPath(guard.Path) == Path.GetFullPath(group.BuildReceipt)), "Every current native build receipt requires an exact input guard.");
                Require(input.Guards.Any(guard => guard.Kind == "native" && Path.GetFullPath(guard.Path) == Path.GetFullPath(group.NativeModule)), "Every current native source group requires its actual loaded module guard.");
                VerifySourceGroup(group);
            }
            foreach (var name in new[] { "librpf_window.so", "librpf_media.so", "librpf_viewport_native.so" })
                Require(input.Guards.Any(guard => guard.Kind == "native" && Path.GetFileName(guard.Path) == name), $"Missing actual native module guard: {name}");
            foreach (var fixture in new[] { input.VideoOnlyFixture, input.CorruptFixture })
                Require(input.Guards.Any(guard => Path.GetFullPath(guard.Path) == Path.GetFullPath(fixture)), "Every fixture requires an exact byte guard.");
            if (input.AudioFixture is not null) Require(input.Guards.Any(guard => Path.GetFullPath(guard.Path) == Path.GetFullPath(input.AudioFixture)), "Audio fixture requires an exact byte guard.");
            Require(!Directory.Exists(input.OutputDirectory), "Output directory must be fresh.");
            Directory.CreateDirectory(input.OutputDirectory);
            File.Copy(args[0], Path.Combine(input.OutputDirectory, "input.json"));
            await Execute(input);
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    private static async Task Execute(RunInput input)
    {
        var beforeStartup = SampleProcess();
        var completed = new InvalidOperationException("Actual native Dashboard assertions complete.");
        Exception? observed = null;
        RustMediaProvider? media = null;
        RustViewportProvider? viewport = null;
        RustWpfWindow? ownerHost = null;
        RustWpfWindow? labHost = null;
        object? result = null;
        var dispatcher = Dispatcher.CurrentDispatcher;
        try
        {
            await WpfBootstrap.RunAsync(static () => new OperationsDashboard.App.App { ShutdownMode = ShutdownMode.OnExplicitShutdown }, application =>
            {
                ((OperationsDashboard.App.App)application).InitializeComponent();
                media = RPF.Media.MediaServices.Provider as RustMediaProvider ?? throw new InvalidOperationException("Actual Rust media provider missing.");
                viewport = ViewportServices.Provider as RustViewportProvider ?? throw new InvalidOperationException("Actual Rust viewport provider missing.");
                var dashboard = new OperationsDashboard.App.MainWindow(64, false);
                dashboard.Width = 1000;
                dashboard.Height = 900;
                application.MainWindow = dashboard;
                dashboard.Show();
                ownerHost = dashboard.NativeHost as RustWpfWindow ?? throw new InvalidOperationException("Actual Dashboard did not create the native Rust host.");
                var launch = Descendants(dashboard).OfType<Button>().Single(button => Equals(button.Content, "Media and 3D lab"));
                launch.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                var lab = dashboard.LiveViews.OfType<MediaViewportLabWindow>().Single();
                labHost = lab.NativeHost as RustWpfWindow ?? throw new InvalidOperationException("Actual lab did not create the native Rust host.");
                void Pump()
                {
                    Dispatcher.CurrentDispatcher.Pump();
                    if (ownerHost.IsOpen) ownerHost.Pump();
                    if (labHost.IsOpen) labHost.Pump();
                }
                var loop = new OwnerLoop(Pump, input.DeadlineSeconds);
                loop.Until(() => ownerHost.PresentedFrames > 0 && labHost.PresentedFrames > 0, "Actual native window presentation");
                lab.UpdateLayout();
                var source = SceneSource(lab);
                using var first = AcquireViewport(viewport, source, 0, loop);
                var perspective = SaveViewport(first, input.OutputDirectory, "perspective.png");
                Phase(input, loop, "perspective", dashboard, lab, new { perspective, ownerHost.PresentedFrames, labFrames = labHost.PresentedFrames });
                lab.SelectCamera(true);
                using var second = AcquireViewport(viewport, source, first.Sequence, loop);
                var orthographic = SaveViewport(second, input.OutputDirectory, "orthographic.png");
                Require(perspective != orthographic, "Actual changed camera produced unchanged geometry pixels.");
                lab.ReplaceScene(96);
                using var replacement = AcquireViewport(viewport, source, second.Sequence, loop);
                var replaced = SaveViewport(replacement, input.OutputDirectory, "replacement.png");
                Require(replaced != orthographic, "Actual resource replacement produced unchanged geometry pixels.");
                var replacementSequence = replacement.Sequence;
                // Keep only the first lease for independent-retention verification. Holding all
                // three native target readback slots would correctly backpressure later frames.
                second.Dispose();
                replacement.Dispose();
                var statistics = viewport.Statistics;
                Require(statistics.DeviceKind == 4 && statistics.Backend == 1 && statistics.RenderedFrames > 0, "This probe requires actual software Vulkan, without a hardware claim.");
                lab.PickViewportCenter();
                var picking = lab.LastScenarioObservation;
                Require(picking.StartsWith("Center pick:", StringComparison.Ordinal), "Actual arranged scene center did not produce a triangle hit.");
                var towers = (ModelVisual3D)lab.SceneViewport.Children[2];
                var model = (GeometryModel3D)((ModelVisual3D)towers.Children[0]).Content!;
                var rotation = (AxisAngleRotation3D)((RotateTransform3D)((Transform3DGroup)model.Transform).Children[1]).Rotation;
                lab.SetAnimation(true);
                loop.Until(() => rotation.Angle >= 3, "Actual owner-clock rotation animation");
                var clockAngle = rotation.Angle;
                string animatedImage;
                using (var animated = AcquireViewport(viewport, source, replacementSequence, loop))
                {
                    animatedImage = SaveViewport(animated, input.OutputDirectory, "animated.png");
                    Require(animatedImage != replaced, "Actual rotation did not change native geometry pixels.");
                }
                lab.SetAnimation(false);
                lab.StartThreadScenario();
                loop.Until(() => lab.LastScenarioObservation.Contains("Report returned to owner thread.", StringComparison.Ordinal), "Actual frozen/mutable worker delivery");
                var worker = lab.LastScenarioObservation;
                Require(worker.Contains("mutable rotation read rejected", StringComparison.Ordinal), "Actual native lab worker accepted a mutable foreign-thread read.");
                var submissionsBeforeScenario = viewport.Statistics.RenderedFrames;
                lab.StartScenario(true);
                loop.Until(() => lab.LastScenarioObservation.StartsWith("Completed 120 updates", StringComparison.Ordinal), "Actual native-host 120-update scene/layout scenario");
                loop.Until(() => viewport.Statistics.RenderedFrames > submissionsBeforeScenario, "Actual native submissions during bounded scenario");
                var boundedScenario = lab.LastScenarioObservation;
                var liveCounters = lab.LastMetricsObservation;
                lab.OpenMedia(input.VideoOnlyFixture);
                loop.Until(() => lab.LastMediaObservation.Contains("Element: MediaOpened", StringComparison.Ordinal) && lab.LastMediaObservation.Contains("Player: MediaOpened", StringComparison.Ordinal), "Both actual video-only media opens");
                Require(lab.MediaControl.HasVideo && lab.IndependentPlayer.HasVideo && !lab.MediaControl.HasAudio && !lab.IndependentPlayer.HasAudio, "Positive media fixture must be genuinely video-only.");
                using var element = AcquireMedia(() => ElementFrame(lab), loop);
                using var player = AcquireMedia(() => new VideoDrawCommand(lab.IndependentPlayer, new Rect(0, 0, 160, 90)).AcquireFrame(), loop);
                Require(element.PixelAddress != player.PixelAddress, "Independent media sessions unexpectedly share one native frame allocation.");
                var elementImage = SaveMedia(element, input.OutputDirectory, "media-element.png");
                var playerImage = SaveMedia(player, input.OutputDirectory, "media-player.png");
                Phase(input, loop, "both-media", dashboard, lab, new { elementImage, playerImage, lab.LastMediaObservation });
                lab.SetPlayback(true);
                loop.Until(() => lab.IndependentPlayer.Position > TimeSpan.FromMilliseconds(150) && lab.MediaControl.Position > TimeSpan.FromMilliseconds(150), "Actual acknowledged playback positions");
                using var playback = AcquireMedia(() => new VideoDrawCommand(lab.IndependentPlayer, new Rect(0, 0, 160, 90)).AcquireFrame(), loop, frame => frame.Descriptor.Sequence > player.Descriptor.Sequence && frame.Descriptor.PresentationTime > player.Descriptor.PresentationTime);
                var playbackImage = SaveMedia(playback, input.OutputDirectory, "media-playback.png");
                lab.SeekMedia(2);
                loop.Until(() => lab.IndependentPlayer.Position >= TimeSpan.FromSeconds(1.9) && lab.MediaControl.Position >= TimeSpan.FromSeconds(1.9), "Both real seek acknowledgements");
                using var sought = AcquireMedia(() => new VideoDrawCommand(lab.IndependentPlayer, new Rect(0, 0, 160, 90)).AcquireFrame(), loop, frame => frame.Descriptor.PresentationTime >= TimeSpan.FromSeconds(1.8) && frame.Descriptor.Sequence > playback.Descriptor.Sequence);
                var seekImage = SaveMedia(sought, input.OutputDirectory, "media-seek.png");
                using var elementSought = AcquireMedia(() => ElementFrame(lab), loop, frame => frame.Descriptor.PresentationTime >= TimeSpan.FromSeconds(1.8) && frame.Descriptor.Sequence > element.Descriptor.Sequence);
                var elementSeekImage = SaveMedia(elementSought, input.OutputDirectory, "media-element-seek.png");
                lab.SetPlayback(false);
                loop.For(TimeSpan.FromMilliseconds(250));
                var paused = lab.IndependentPlayer.Position;
                loop.For(TimeSpan.FromMilliseconds(250));
                Require((lab.IndependentPlayer.Position - paused).Duration() < TimeSpan.FromMilliseconds(100), "Actual paused media position kept advancing.");
                lab.OpenMedia(input.CorruptFixture);
                loop.Until(() => BothFailed(lab, input.CorruptFixture), "Both actual corrupt-media failures");
                var corrupt = lab.LastMediaObservation;
                var missingPath = Path.Combine(input.OutputDirectory, "genuinely-missing-file.mkv");
                lab.OpenMedia(missingPath);
                loop.Until(() => BothFailed(lab, missingPath), "Both actual missing-media failures");
                var missing = lab.LastMediaObservation;
                string? unavailableAudio = null;
                if (input.AudioFixture is not null)
                {
                    lab.OpenMedia(input.AudioFixture);
                    loop.Until(() => BothFailed(lab, input.AudioFixture), "Both genuine unavailable-audio-device failures");
                    unavailableAudio = lab.LastMediaObservation;
                    Require(unavailableAudio.Contains("desktop audio", StringComparison.OrdinalIgnoreCase), "Audio negative did not reach an actual desktop audio-device error.");
                }
                var modules = LoadedModules(input);
                var managedModules = LoadedManagedModules(input);
                var finalViewportStatistics = viewport.Statistics;
                var realMediaFrames = new { element = element.Descriptor, player = player.Descriptor, playback = playback.Descriptor, sought = sought.Descriptor, elementSought = elementSought.Descriptor, playbackImage, seekImage, elementSeekImage };
                var ownerFrames = ownerHost.PresentedFrames;
                var labFrames = labHost.PresentedFrames;
                lab.Close();
                Require(dashboard.LiveViews.All(view => !ReferenceEquals(view, lab)) && !labHost.IsOpen && lab.SceneViewport.Children.Count == 0 && lab.SceneViewport.Camera is null, "Actual lab did not release its owner/native/scene boundary.");
                Require(HashPixels(first.PixelAddress, first.ByteLength) == perspective, "Independently retained viewport pixels changed after close.");
                Require(HashPixels(player.PixelAddress, player.Descriptor.ByteLength) == playerImage, "Independently retained media pixels changed after close.");
                Require(HashPixels(element.PixelAddress, element.Descriptor.ByteLength) == elementImage && HashPixels(sought.PixelAddress, sought.Descriptor.ByteLength) == seekImage && HashPixels(elementSought.PixelAddress, elementSought.Descriptor.ByteLength) == elementSeekImage, "Retained element/player decode allocations changed after source errors and close.");
                dashboard.Close();
                Require(!ownerHost.IsOpen && application.Windows.Count == 0, "Actual owner native host/window registration did not close.");
                result = new { ownerFrames, labFrames, statistics, finalViewportStatistics, perspective, orthographic, replaced, animatedImage, clockAngle, animationScope = "Actual owner clock progressed and native changed-geometry frame acquired while its clock remained active. No FPS claim.", picking, worker, boundedScenario, liveCounters, beforeStartup, afterNativeWindowsClosed = SampleProcess(), elementImage, playerImage, realMediaFrames, corrupt, missing, unavailableAudio, paused, modules, managedModules, scope = "Actual programmatic Dashboard launcher, unmodified native Rust window hosts, software-Vulkan geometry and real video-only decode. Engine PNGs are offscreen native pixels; any external X11 captures are separately acknowledged. Process samples include JIT, decoder/driver work and all managed threads; observations are not benchmark comparisons. No physical input, hardware GPU, audible output or FPS claim." };
                first.Dispose(); second.Dispose(); replacement.Dispose(); element.Dispose(); player.Dispose(); playback.Dispose(); sought.Dispose(); elementSought.Dispose();
                throw completed;
            });
        }
        catch (Exception error) { observed = error; }
        Require(ReferenceEquals(observed, completed), $"Actual native fixture failed: {observed}");
        Require(media?.ActiveNativeClientThreads == 0 && viewport?.ActiveNativeClientThreads == 0 && ownerHost?.IsOpen == false && labHost?.IsOpen == false && dispatcher.HasShutdownFinished && Application.Current.Windows.Count == 0, "Actual SDK actor/host/dispatcher retirement did not complete.");
        foreach (var guard in input.Guards) Verify(guard);
        foreach (var group in input.NativeSources) VerifySourceGroup(group);
        File.WriteAllText(Path.Combine(input.OutputDirectory, "result.json"), JsonSerializer.Serialize(new { passed = true, result, retirement = new { mediaActors = media!.ActiveNativeClientThreads, viewportActors = viewport!.ActiveNativeClientThreads, windows = 0, dispatcherStopped = true }, boundary = "Managed provider actor/session retirement; no physical decoder/audio/device-thread termination assertion." }));
        Console.WriteLine("Actual native Dashboard probe passed; see result.json.");
    }

    private static bool BothFailed(MediaViewportLabWindow lab, string source) => lab.LastMediaObservation.Contains("Open requested: " + Path.GetFileName(source), StringComparison.Ordinal) && lab.LastMediaObservation.Contains("Element: MediaFailed:", StringComparison.Ordinal) && lab.LastMediaObservation.Contains("Player: MediaFailed:", StringComparison.Ordinal);
    private static ViewportSceneSource SceneSource(MediaViewportLabWindow lab)
    {
        using var drawing = new DrawingRecorder();
        ((Viewport3DVisual)VisualTreeHelper.GetChild(lab.SceneViewport, 0)).RenderDrawing(drawing);
        return drawing.Commands.OfType<ViewportDrawCommand>().Single().Source;
    }
    private static IMediaFrameLease? ElementFrame(MediaViewportLabWindow lab)
    {
        using var drawing = new DrawingRecorder();
        lab.MediaControl.RenderDrawing(drawing);
        return drawing.Commands.OfType<VideoDrawCommand>().SingleOrDefault()?.AcquireFrame();
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }
    private static IViewportFrameLease AcquireViewport(RustViewportProvider provider, ViewportSceneSource source, ulong previous, OwnerLoop loop)
    {
        IViewportFrameLease? result = null;
        var watch = Stopwatch.StartNew();
        var nextDiagnostic = TimeSpan.Zero;
        loop.Until(() => {
            var lease = provider.AcquireFrame(source, 1, 1);
            if (watch.Elapsed >= nextDiagnostic) {
                var snapshot = source.Prepare(1, 1);
                Console.Error.WriteLine(JsonSerializer.Serialize(new { phase = "viewport-acquire", previous, actual = lease?.Sequence, elapsed = watch.Elapsed.TotalSeconds, snapshot = snapshot is null ? null : new { snapshot.SceneRevision, snapshot.TargetRevision, snapshot.CameraRevision, snapshot.PixelWidth, snapshot.PixelHeight }, statistics = provider.Statistics }));
                nextDiagnostic = watch.Elapsed + TimeSpan.FromSeconds(5);
            }
            if (lease is null) return false; if (lease.Sequence == previous) { lease.Dispose(); return false; } result = lease; return true; }, "Real native viewport frame");
        return result!;
    }
    private static IMediaFrameLease AcquireMedia(Func<IMediaFrameLease?> acquire, OwnerLoop loop, Func<IMediaFrameLease, bool>? accept = null)
    {
        IMediaFrameLease? result = null;
        loop.Until(() => { var frame = acquire(); if (frame is null) return false; if (accept is not null && !accept(frame)) { frame.Dispose(); return false; } result = frame; return true; }, "Real native media frame");
        return result!;
    }
    private static string SaveViewport(IViewportFrameLease frame, string directory, string name)
    {
        Require(frame.PixelAddress != 0 && frame.PixelWidth > 0 && frame.PixelHeight > 0 && frame.RowBytes >= (long)frame.PixelWidth * 4 && frame.ByteLength is > 0 and <= 67108864 && frame.ByteLength >= (long)frame.RowBytes * frame.PixelHeight, "Native viewport image layout invalid or outside the 64 MiB probe bound.");
        var colors = new HashSet<int>();
        for (var row = 0; row < frame.PixelHeight && colors.Count < 8; row++)
            for (var column = 0; column < frame.PixelWidth && colors.Count < 8; column++)
                _ = colors.Add(Marshal.ReadInt32(frame.PixelAddress, checked((row * frame.RowBytes) + (column * 4))));
        Require(colors.Count >= 4, "Actual native scene pixels contain fewer than four colors; clear/empty images do not prove geometry rendering.");
        SavePixels(frame.PixelAddress, frame.PixelWidth, frame.PixelHeight, frame.RowBytes, SKColorType.Bgra8888, SKAlphaType.Premul, Path.Combine(directory, name));
        return HashPixels(frame.PixelAddress, frame.ByteLength);
    }
    private static string SaveMedia(IMediaFrameLease frame, string directory, string name)
    {
        var descriptor = frame.Descriptor;
        descriptor.Validate(64L * 1024 * 1024);
        SavePixels(frame.PixelAddress, descriptor.Width, descriptor.Height, checked((int)descriptor.RowBytes), SKColorType.Rgba8888, SKAlphaType.Unpremul, Path.Combine(directory, name));
        return HashPixels(frame.PixelAddress, descriptor.ByteLength);
    }
    private static void SavePixels(nint pixels, int width, int height, int rowBytes, SKColorType color, SKAlphaType alpha, string output)
    {
        using var pixmap = new SKPixmap(new SKImageInfo(width, height, color, alpha), pixels, rowBytes);
        using var image = SKImage.FromPixels(pixmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(output, encoded.ToArray());
    }
    private static string HashPixels(nint address, long bytes)
    {
        Require(bytes is > 0 and <= 67108864 && address != 0, "Native pixel allocation is outside the probe's 64 MiB read bound.");
        var pixels = new byte[checked((int)bytes)];
        Marshal.Copy(address, pixels, 0, pixels.Length);
        return Convert.ToHexString(SHA256.HashData(pixels));
    }
    private static void Phase(RunInput input, OwnerLoop loop, string name, Window owner, Window lab, object observation)
    {
        var ready = Path.Combine(input.OutputDirectory, "ready-" + name + ".json");
        File.WriteAllText(ready + ".tmp", JsonSerializer.Serialize(new { phase = name, processId = Environment.ProcessId, ownerTitle = owner.Title, labTitle = lab.Title, acknowledgmentRequired = input.WaitForExternalCapture, observation }));
        File.Move(ready + ".tmp", ready);
        if (input.WaitForExternalCapture) loop.Until(() => File.Exists(Path.Combine(input.OutputDirectory, "ack-" + name + ".json")), "External actual-X11 capture acknowledgement");
    }
    private static void VerifySourceGroup(NativeSourceGroup group)
    {
        Require(group.Files.Contains("Cargo.toml", StringComparer.Ordinal) && group.Files.Contains("Cargo.lock", StringComparer.Ordinal), "Native source fingerprint must include locked package configuration.");
        var actualFiles = Directory.EnumerateFiles(group.Root, "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(group.Root, path).Replace('\\', '/')).Where(path => path is "Cargo.toml" or "Cargo.lock" or "build.rs" or "rust-toolchain.toml" || path.StartsWith("src/", StringComparison.Ordinal) || path.StartsWith("shaders/", StringComparison.Ordinal) || path.StartsWith(".cargo/", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
        Require(actualFiles.SequenceEqual(group.Files.Order(StringComparer.Ordinal)), "Native source fingerprint omitted or added a compiled input.");
        var canonical = string.Concat(actualFiles.Select(path => path + "\0" + FileHash(Path.Combine(group.Root, path)).ToLowerInvariant() + "\n"));
        Require(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).Equals(group.Fingerprint, StringComparison.OrdinalIgnoreCase), "Current native source canonical fingerprint changed.");
        using var receipt = JsonDocument.Parse(File.ReadAllBytes(group.BuildReceipt));
        var build = receipt.RootElement;
        Require(build.GetProperty("exitCode").GetInt32() == 0 && build.GetProperty("sourceFingerprint").GetString()!.Equals(group.Fingerprint, StringComparison.OrdinalIgnoreCase), "Native build receipt does not identify this successful current source fingerprint.");
        Require(build.GetProperty("binary").GetProperty("sha256").GetString()!.Equals(FileHash(group.NativeModule), StringComparison.OrdinalIgnoreCase), "Current native source receipt does not identify the actual module bytes.");
        var sources = build.GetProperty("sources").EnumerateArray().ToArray();
        Require(sources.Select(source => source.GetProperty("path").GetString()!).Order(StringComparer.Ordinal).SequenceEqual(actualFiles), "Native build receipt source inventory differs from the canonical group.");
        foreach (var source in sources)
            Require(source.GetProperty("sha256").GetString()!.Equals(FileHash(Path.Combine(group.Root, source.GetProperty("path").GetString()!)), StringComparison.OrdinalIgnoreCase), "Native build receipt source bytes changed.");
    }
    private static ModuleObservation[] LoadedModules(RunInput input)
    {
        var maps = File.ReadLines("/proc/self/maps").Select(line => line.IndexOf('/') is var index && index >= 0 ? line[index..] : string.Empty).Where(path => path.Contains(".so", StringComparison.Ordinal) && File.Exists(path)).Distinct(StringComparer.Ordinal).ToArray();
        Console.Error.WriteLine(JsonSerializer.Serialize(new { phase = "mapped-rpf-modules", modules = maps.Where(path => Path.GetFileName(path).StartsWith("librpf_", StringComparison.Ordinal)).ToArray() }));
        foreach (var guard in input.Guards.Where(guard => guard.Kind == "native"))
            Require(maps.Any(path => Path.GetFileName(path) == Path.GetFileName(guard.Path) && FileHash(path).Equals(guard.Sha256, StringComparison.OrdinalIgnoreCase)), "Expected exact native module was not mapped: " + guard.Path);
        foreach (var module in maps.Where(path => Path.GetFileName(path).StartsWith("librpf_", StringComparison.Ordinal)))
            Require(input.Guards.Any(guard => (guard.Kind is "native" or "deployed-native") && Path.GetFileName(guard.Path) == Path.GetFileName(module) && FileHash(module).Equals(guard.Sha256, StringComparison.OrdinalIgnoreCase)), "An unguarded RPF native module was mapped.");
        return maps.Select(path => new ModuleObservation(path, FileHash(path))).ToArray();
    }
    private static ModuleObservation[] LoadedManagedModules(RunInput input)
    {
        var modules = AppDomain.CurrentDomain.GetAssemblies().Where(assembly => !assembly.IsDynamic && (assembly.GetName().Name!.StartsWith("RPF.", StringComparison.Ordinal) || assembly.GetName().Name!.StartsWith("OperationsDashboard.", StringComparison.Ordinal) || assembly.GetName().Name!.StartsWith("ReactiveUI.", StringComparison.Ordinal) || assembly.GetName().Name is "PresentationFramework" or "PresentationCore" or "System.Xaml" or "SkiaSharp" or "SkiaSharp.HarfBuzz" or "HarfBuzzSharp")).Select(assembly => assembly.Location).ToArray();
        foreach (var module in modules)
            Require(input.Guards.Any(guard => guard.Kind == "runtime" && Path.GetFileName(guard.Path) == Path.GetFileName(module) && FileHash(module).Equals(guard.Sha256, StringComparison.OrdinalIgnoreCase)), "Actual loaded managed runtime differs from its explicit guard.");
        return modules.Select(path => new ModuleObservation(path, FileHash(path))).ToArray();
    }
    private static void Verify(InputGuard guard) => Require(FileHash(guard.Path).Equals(guard.Sha256, StringComparison.OrdinalIgnoreCase), "Input byte guard failed: " + guard.Path);
    private static ProcessSample SampleProcess()
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        return new(Environment.CurrentManagedThreadId, process.Threads.Count, GC.GetAllocatedBytesForCurrentThread(), GC.GetTotalAllocatedBytes(false), GC.GetTotalMemory(false), process.WorkingSet64, process.PeakWorkingSet64, process.TotalProcessorTime.TotalMilliseconds);
    }
    private static string FileHash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)); }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private sealed record InputGuard(string Path, string Sha256, string Kind);
    private sealed record NativeSourceGroup(string Name, string Root, string Fingerprint, string[] Files, string BuildReceipt, string NativeModule);
    private sealed record ModuleObservation(string Path, string Sha256);
    private sealed record ProcessSample(int ManagedOwnerThread, int ProcessOsThreads, long OwnerAllocatedBytes, long ApproximateProcessAllocatedBytes, long ManagedHeapBytes, long ResidentBytes, long ProcessPeakResidentBytesSinceStart, double ProcessCpuMillisecondsSinceStart);
    private sealed record RunInput(string OutputDirectory, string VideoOnlyFixture, string CorruptFixture, InputGuard[] Guards, NativeSourceGroup[] NativeSources, int DeadlineSeconds = 45, bool WaitForExternalCapture = false, string? AudioFixture = null);
    [JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
    [JsonSerializable(typeof(RunInput))]
    private sealed partial class ProbeJsonContext : JsonSerializerContext;

    private sealed class OwnerLoop(Action pump, int deadlineSeconds)
    {
        internal void Until(Func<bool> condition, string phase)
        {
            var elapsed = Stopwatch.StartNew();
            while (!condition()) { if (elapsed.Elapsed.TotalSeconds > deadlineSeconds) throw new TimeoutException(phase); pump(); Thread.Sleep(5); }
        }
        internal void For(TimeSpan duration) { var elapsed = Stopwatch.StartNew(); while (elapsed.Elapsed < duration) { pump(); Thread.Sleep(5); } }
    }
}

using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ViewportDesktopCapture;

internal static partial class CaptureSession
{
    private static readonly TimeSpan ReadinessTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan CaptureTimeout = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(30);

    internal static async Task RunAsync(Settings settings, CancellationToken cancellation)
    {
        if (Directory.Exists(settings.Output) || File.Exists(settings.Output))
        {
            throw new IOException($"Output must be fresh: {settings.Output}");
        }
        Directory.CreateDirectory(Path.GetDirectoryName(settings.Output)!);
        using var reservation = new FileStream(settings.Output + ".capture-reservation", FileMode.CreateNew, FileAccess.Write, FileShare.None);
        if (Directory.Exists(settings.Output))
        {
            throw new IOException($"Another writer created {settings.Output}.");
        }
        Directory.CreateDirectory(settings.Output);
        var captures = new List<object>();
        var commands = new List<object>();
        BoundedProcess? probe = null;
        int? exitCode = null;
        ExceptionDispatchInfo? failure = null;
        JsonElement? report = null;
        SortedDictionary<string, string>? sources = null;
        try
        {
            var applicationPath = Path.Combine(settings.RuntimeSource, "src/RPF.PresentationFramework/Application.cs");
            Require(Fingerprints.Sha(applicationPath) == Settings.ExpectedApplicationSha, "Final Application owner-guard source does not match af8c7b5.");
            sources = Fingerprints.Sources(settings);
            var runtimeGuards = Fingerprints.GuardRuntimeBundle(settings);
            var binaryInputs = Fingerprints.Binaries(settings);
            Program.WriteJson(Path.Combine(settings.Output, "execution-inputs.json"), new
            {
                settings,
                captureRunner = new { assembly = typeof(Program).Assembly.Location, sha256 = Fingerprints.Sha(typeof(Program).Assembly.Location), mvid = typeof(Program).Module.ModuleVersionId },
                probeSourcesAndRuntimeSources = sources,
                runtimeGuards,
                binaryInputs,
                probeBuildLog = settings.ProbeBuildLog is { } log ? new { path = log, sha256 = Fingerprints.Sha(log), bytes = new FileInfo(log).Length } : null,
                provenanceLimit = "Source snapshots and binary/module fingerprints are independent observations; this capturer does not establish compiled correspondence. Preserve the root's actual build receipt separately.",
                timeouts = new { readinessSeconds = 30, titleLookupAndCaptureSeconds = 8, exitSeconds = 30, forcedDrainSeconds = 5 },
            });
            var start = settings.StartInfo("dotnet", settings.ProbeBinary, settings.Output, "--capture-acks");
            probe = new(start, Path.Combine(settings.Output, "stdout.log"), Path.Combine(settings.Output, "stderr.log"));
            commands.Add(new { command = start.FileName, arguments = start.ArgumentList.ToArray(), processId = probe.Id });
            foreach (var phase in new[] { "baseline", "camera" })
            {
                await CapturePhaseAsync(settings, probe, phase, captures, commands, cancellation);
            }
            exitCode = await probe.WaitAsync(ExitTimeout, cancellation);
            Require(exitCode == 0, $"Probe exited {exitCode}; see stderr.log.");
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(settings.Output, "report.json")));
            report = document.RootElement.Clone();
            CheckReport(report.Value);
            foreach (var pair in sources)
            {
                Require(Fingerprints.Sha(Path.Combine(settings.Root, pair.Key)) == pair.Value, $"Observed source changed during capture: {pair.Key}");
            }
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            if (probe is not null)
            {
                exitCode ??= probe.ExitCode;
                try
                {
                    await probe.DisposeAsync();
                    exitCode ??= probe.FinalExitCode;
                }
                catch (Exception exception)
                {
                    failure ??= ExceptionDispatchInfo.Capture(exception);
                }
                exitCode ??= probe.FinalExitCode;
            }
            try
            {
                var files = Directory.EnumerateFiles(settings.Output).Where(path => Path.GetFileName(path) != "capture-receipt.json").OrderBy(path => path, StringComparer.Ordinal)
                    .Select(path => new { path, sha256 = Fingerprints.Sha(path), bytes = new FileInfo(path).Length }).ToArray();
                Program.WriteJson(Path.Combine(settings.Output, "capture-receipt.json"), new
                {
                    status = failure is null ? "passed" : "failed", exitCode,
                    captures, commands, files, probeReport = report,
                    sourceFingerprintsStableAfterSuccessfulRun = failure is null && sources is not null,
                    error = failure?.SourceException.ToString(),
                    knownPixelCameraHeldLeaseDrainChecks = new { completed = failure is null && report.HasValue, scope = "Belong to the unchanged real probe; successful receipt requires actual zero exit and passing original report. Capturer creates only external X11 screenshots." },
                    limits = "Linux Xvfb/software Vulkan only; actual window captures, no WPF parity, hardware, physical input or FPS claim.",
                });
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }
        failure?.Throw();
    }

    private static async Task CapturePhaseAsync(Settings settings, BoundedProcess probe, string phase, List<object> captures, List<object> commands, CancellationToken cancellation)
    {
        var path = Path.Combine(settings.Output, $"ready-{phase}.json");
        var readyDeadline = Stopwatch.StartNew();
        while (!File.Exists(path))
        {
            Require(!probe.HasExited, $"Probe exited {probe.ExitCode} before {phase} capture; see stderr.log.");
            if (readyDeadline.Elapsed >= ReadinessTimeout)
            {
                throw new TimeoutException($"Probe did not become ready for {phase}.");
            }
            await Task.Delay(10, cancellation);
        }
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var ready = document.RootElement;
        Require(ready.GetProperty("phase").GetString() == phase && ready.GetProperty("processId").GetInt32() == probe.Id, "Readiness must identify this actual probe and phase.");
        Require(ready.GetProperty("acknowledgmentRequired").GetBoolean(), "Probe did not request actual external capture acknowledgments.");
        var title = ready.GetProperty("windowTitle").GetString() ?? throw new InvalidDataException("No actual window title.");
        Require(!string.IsNullOrWhiteSpace(title), "Empty window title.");
        var acknowledgment = Path.GetFullPath(ready.GetProperty("acknowledgment").GetString() ?? throw new InvalidDataException("No acknowledgment path."));
        Require(Path.GetDirectoryName(acknowledgment) == settings.Output && Path.GetFileName(acknowledgment).StartsWith($"ack-{phase}-", StringComparison.Ordinal), "Acknowledgment must belong to this fresh probe directory.");
        var treePath = Path.Combine(settings.Output, phase + ".png");
        Require(Path.GetFullPath(ready.GetProperty("png").GetString() ?? "") == treePath, "Probe tree PNG must belong to this phase.");
        var tree = Fingerprints.Png(treePath);
        var captureDeadline = Stopwatch.StartNew();
        var lookup = await CommandAsync(settings, "xwininfo", phase + "-lookup", Remaining(captureDeadline), cancellation, "-display", settings.Display, "-name", title);
        commands.Add(lookup);
        Require(lookup.ExitCode == 0, $"xwininfo failed: {lookup.StandardError}");
        var match = WindowIdPattern().Match(lookup.StandardOutput);
        Require(match.Success, "xwininfo did not report the actual titled X11 window ID.");
        var windowId = match.Groups[1].Value;
        var screenshot = Path.Combine(settings.Output, $"x11-{phase}.png");
        var capture = await CommandAsync(settings, "import", phase + "-import", Remaining(captureDeadline), cancellation, "-display", settings.Display, "-window", windowId, screenshot);
        commands.Add(capture);
        Require(capture.ExitCode == 0 && File.Exists(screenshot), $"import failed: {capture.StandardError}");
        var actualX11 = Fingerprints.Png(screenshot);
        captures.Add(new { phase, processId = probe.Id, windowTitle = title, windowId, treePng = tree, x11Png = actualX11, ready = ready.Clone(), captureExit = capture.ExitCode, stderr = capture.StandardError });
        using (var acknowledgmentFile = new StreamWriter(new FileStream(acknowledgment, FileMode.CreateNew, FileAccess.Write, FileShare.Read)))
        {
            await acknowledgmentFile.WriteAsync("Actual X11 capture completed\n");
        }
        Console.WriteLine($"Captured actual X11 {phase} window {windowId}.");
    }

    private static async Task<CommandObservation> CommandAsync(Settings settings, string executable, string label, TimeSpan timeout, CancellationToken cancellation, params string[] arguments)
    {
        var stdout = Path.Combine(settings.Output, label + "-stdout.log");
        var stderr = Path.Combine(settings.Output, label + "-stderr.log");
        var child = new BoundedProcess(settings.StartInfo(executable, arguments), stdout, stderr);
        ExceptionDispatchInfo? failure = null;
        var exit = -1;
        try
        {
            exit = await child.WaitAsync(timeout, cancellation);
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                await child.DisposeAsync();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }
        failure?.Throw();
        return new(executable, arguments, exit, File.ReadAllText(stdout), File.ReadAllText(stderr));
    }

    private static TimeSpan Remaining(Stopwatch deadline)
    {
        var remaining = CaptureTimeout - deadline.Elapsed;
        if (remaining <= TimeSpan.Zero)
        {
            throw new TimeoutException("X11 title lookup and actual capture exceeded their combined eight-second deadline.");
        }
        return remaining;
    }

    private static void CheckReport(JsonElement report)
    {
        Require(report.GetProperty("status").GetString() == "passed", "Probe did not report a successful actual observation.");
        Require(report.GetProperty("closeEvents").GetInt32() == 1 && report.GetProperty("retirementEvents").GetInt32() > 0, "Actual host close or target retirement was not observed.");
        Require(report.GetProperty("heldLeasePixelsReadableAfterCloseAndProviderDispose").GetBoolean(), "Actual held-lease pixels did not survive close/provider retirement.");
        Require(report.GetProperty("activeNativeClientThreads").GetInt32() == 0, "Actual native actor drain did not finish.");
        Require(report.GetProperty("firstSequence").GetUInt64() != report.GetProperty("movedSequence").GetUInt64(), "Actual camera movement did not produce a distinct native frame.");
        var baseline = report.GetProperty("baselineStatistics").GetProperty("MeshUploadBytes").GetUInt64();
        Require(baseline > 0 && report.GetProperty("movedStatistics").GetProperty("MeshUploadBytes").GetUInt64() == baseline, "Actual camera-only movement changed the geometry-upload counter.");
        Require(report.GetProperty("nativeAdapterReportsCpu").GetBoolean(), "This receipt is scoped to the selected software-Vulkan driver.");
    }

    [GeneratedRegex(@"Window id:\s*(0x[0-9a-fA-F]+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex WindowIdPattern();

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed record CommandObservation(string Executable, string[] Arguments, int ExitCode, string StandardOutput, string StandardError);
}

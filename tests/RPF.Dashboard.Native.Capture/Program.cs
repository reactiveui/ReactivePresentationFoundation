// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

internal static partial class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static async Task<int> Main(string[] args)
    {
        Process? probe = null;
        Task<string>? standardOutput = null;
        Task<string>? standardError = null;
        var commands = new List<object>();
        var captures = new List<object>();
        string? output = null;
        Exception? failure = null;
        try
        {
            Require(args.Length == 4, "Supply actual probe DLL, input manifest, explicit X11 display, and fresh observer output directory.");
            var binary = Path.GetFullPath(args[0]);
            var manifest = Path.GetFullPath(args[1]);
            output = Path.GetFullPath(args[3]);
            Require(!Directory.Exists(output), "Observer output must be fresh.");
            using var input = JsonDocument.Parse(File.ReadAllBytes(manifest));
            var probeOutput = input.RootElement.GetProperty("OutputDirectory").GetString()!;
            Require(!Directory.Exists(probeOutput) && input.RootElement.GetProperty("WaitForExternalCapture").GetBoolean(), "Probe must request capture acknowledgements in a fresh directory.");
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "inputs.json"), JsonSerializer.Serialize(new { binary = new { path = binary, sha256 = Hash(binary) }, manifest = new { path = manifest, sha256 = Hash(manifest) }, display = args[2], observer = new { path = typeof(Program).Assembly.Location, sha256 = Hash(typeof(Program).Assembly.Location) }, scope = "This observer captures actual X11 windows of the acknowledged probe; separate guarded build receipts establish native source correspondence." }, JsonOptions));
            var start = Start("dotnet", binary, manifest);
            start.Environment["DISPLAY"] = args[2];
            probe = Process.Start(start) ?? throw new InvalidOperationException("Actual probe did not start.");
            standardOutput = probe.StandardOutput.ReadToEndAsync();
            standardError = probe.StandardError.ReadToEndAsync();
            commands.Add(new { command = start.FileName, arguments = start.ArgumentList.ToArray(), processId = probe.Id });
            foreach (var phase in new[] { "perspective", "both-media" })
            {
                var readyPath = Path.Combine(probeOutput, "ready-" + phase + ".json");
                var watch = Stopwatch.StartNew();
                while (!File.Exists(readyPath))
                {
                    Require(!probe.HasExited, "Actual probe exited before capture readiness.");
                    if (watch.Elapsed > TimeSpan.FromSeconds(150)) throw new TimeoutException("Actual probe readiness: " + phase);
                    await Task.Delay(10);
                }
                using var ready = JsonDocument.Parse(File.ReadAllBytes(readyPath));
                Require(ready.RootElement.GetProperty("processId").GetInt32() == probe.Id && ready.RootElement.GetProperty("phase").GetString() == phase && ready.RootElement.GetProperty("acknowledgmentRequired").GetBoolean(), "Readiness does not identify this actual probe/phase.");
                foreach (var role in new[] { "lab", "owner" })
                {
                    var title = ready.RootElement.GetProperty(role + "Title").GetString()!;
                    Require(!string.IsNullOrWhiteSpace(title), "Actual native window title is missing.");
                    var lookup = await Command(output, phase + "-" + role + "-lookup", "xwininfo", "-display", args[2], "-name", title);
                    commands.Add(lookup);
                    var match = WindowIdPattern().Match(lookup.StandardOutput);
                    Require(lookup.ExitCode == 0 && match.Success, "Actual titled X11 window lookup failed.");
                    var windowId = match.Groups[1].Value;
                    var display = XOpenDisplay(args[2]);
                    Require(display != 0, "Observer could not open the explicit X11 display.");
                    try
                    {
                        var x = role == "lab" ? 1060 : 20;
                        var moveResult = XMoveWindow(display, (nuint)ulong.Parse(windowId.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture), x, 20);
                        var syncResult = XSync(display, 0);
                        commands.Add(new { command = "Xlib XMoveWindow/XSync", windowId, x, y = 20, moveResult, syncResult, scope = "External observer places existing actual windows apart for captures; no product Window positioning API claim." });
                    }
                    finally { _ = XCloseDisplay(display); }
                    var geometry = await Command(output, phase + "-" + role + "-placed", "xwininfo", "-display", args[2], "-id", windowId);
                    commands.Add(geometry);
                    Require(geometry.ExitCode == 0, "Actual moved X11 window geometry lookup failed.");
                    var screenshot = Path.Combine(output, phase + "-" + role + ".png");
                    var capture = await Command(output, phase + "-" + role + "-capture", "import", "-display", args[2], "-window", windowId, screenshot);
                    commands.Add(capture);
                    Require(capture.ExitCode == 0 && new FileInfo(screenshot).Length > 64, "Actual X11 capture failed.");
                    captures.Add(new { phase, role, title, windowId, processId = probe.Id, screenshot, sha256 = Hash(screenshot), bytes = new FileInfo(screenshot).Length });
                }
                File.WriteAllText(Path.Combine(probeOutput, "ack-" + phase + ".json"), JsonSerializer.Serialize(new { actualX11Captures = 2, observerProcessId = Environment.ProcessId }));
            }
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(150));
            await probe.WaitForExitAsync(deadline.Token);
            Require(probe.ExitCode == 0, "Actual native probe failed; see retained stderr.");
            using var report = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(probeOutput, "result.json")));
            Require(report.RootElement.GetProperty("passed").GetBoolean(), "Actual probe assertions did not pass.");
        }
        catch (Exception error) { failure = error; Console.Error.WriteLine(error); }
        finally
        {
            if (probe is not null && !probe.HasExited)
            {
                probe.Kill(entireProcessTree: true);
                using var drain = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                try { await probe.WaitForExitAsync(drain.Token); } catch (OperationCanceledException) { failure ??= new TimeoutException("Owned probe did not drain after termination."); }
            }
            if (output is not null && Directory.Exists(output))
            {
                if (standardOutput is not null) File.WriteAllText(Path.Combine(output, "probe-stdout.log"), await standardOutput);
                if (standardError is not null) File.WriteAllText(Path.Combine(output, "probe-stderr.log"), await standardError);
                File.WriteAllText(Path.Combine(output, "capture-receipt.json"), JsonSerializer.Serialize(new { passed = failure is null, exitCode = probe is { HasExited: true } ? probe.ExitCode : (int?)null, commands, captures, failure = failure?.ToString(), limits = "Linux X11 virtual display and software Vulkan only. The actual probe invokes the existing Dashboard launcher programmatically; no physical-input, hardware GPU, audible output, FPS or WPF-parity claim." }, JsonOptions));
            }
            probe?.Dispose();
        }
        return failure is null ? 0 : 1;
    }

    private static async Task<CommandObservation> Command(string output, string label, string executable, params string[] args)
    {
        using var process = Process.Start(Start(executable, args)) ?? throw new InvalidOperationException("Capture command did not start.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await process.WaitForExitAsync(deadline.Token);
        }
        catch
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            using var drain = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await process.WaitForExitAsync(drain.Token);
            throw;
        }
        var observation = new CommandObservation(executable, args, process.ExitCode, await stdout, await stderr);
        File.WriteAllText(Path.Combine(output, label + ".json"), JsonSerializer.Serialize(observation, JsonOptions));
        return observation;
    }
    private static ProcessStartInfo Start(string executable, params string[] args)
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in args) start.ArgumentList.Add(argument);
        return start;
    }
    private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)); }
    [GeneratedRegex(@"Window id:\s*(0x[0-9a-fA-F]+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex WindowIdPattern();
    [LibraryImport("libX11.so.6", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint XOpenDisplay(string display);
    [LibraryImport("libX11.so.6")]
    private static partial int XMoveWindow(nint display, nuint window, int x, int y);
    [LibraryImport("libX11.so.6")]
    private static partial int XSync(nint display, int discard);
    [LibraryImport("libX11.so.6")]
    private static partial int XCloseDisplay(nint display);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private sealed record CommandObservation(string Command, string[] Arguments, int ExitCode, string StandardOutput, string StandardError);
}

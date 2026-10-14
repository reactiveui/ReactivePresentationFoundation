// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:property TargetFramework=net10.0

using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.Json.Nodes;

namespace RPF.Tools;

/// <summary>Observes one Linux application's PulseAudio stream without saving raw audio.</summary>
/// <remarks>
/// Run from the repository or an isolated mirror with PID, sink input ID, absolute app DLL,
/// and a JSON filename beneath artifacts. The selected stream must use the default sink's
/// monitor; routing elsewhere can produce silence or fail. Metrics are diagnostic observations.
/// </remarks>
internal static class ObserveBrowserAudio
{
    /// <summary>The number of frames observed at 44.1 kHz.</summary>
    private const int FrameCount = 44_100;

    /// <summary>The number of interleaved channels.</summary>
    private const int ChannelCount = 2;

    /// <summary>The maximum bytes accepted from an inventory or discarded pipe.</summary>
    private const int PipeByteLimit = 1_048_576;

    /// <summary>The pipe and output buffer size.</summary>
    private const int BufferSize = 4096;

    /// <summary>The separator width following the process name in Linux stat.</summary>
    private const int StatNameSeparatorLength = 2;

    /// <summary>Bounds inventory execution.</summary>
    private static readonly TimeSpan InventoryDeadline = TimeSpan.FromSeconds(5);

    /// <summary>Bounds obtaining a second of PCM.</summary>
    private static readonly TimeSpan CaptureDeadline = TimeSpan.FromSeconds(10);

    /// <summary>Bounds terminating and draining an owned child.</summary>
    private static readonly TimeSpan CleanupDeadline = TimeSpan.FromSeconds(4);

    /// <summary>Validates the requested owner and writes metrics for its selected stream.</summary>
    /// <param name="args">PID, sink input ID, absolute app DLL, and artifacts JSON path.</param>
    /// <returns>Zero after the observation is written.</returns>
    internal static async Task<int> Main(string[] args)
    {
        var request = ParseArguments(args);
        var identity = await ReadIdentityAsync(request).ConfigureAwait(false);
        await ValidateIdentityAsync(request, identity).ConfigureAwait(false);
        await ValidateStreamAsync(request).ConfigureAwait(false);
        await ValidateIdentityAsync(request, identity).ConfigureAwait(false);
        var result = await ObserveAsync(request, identity).ConfigureAwait(false);
        await WriteResultAsync(request.Output, result).ConfigureAwait(false);
        await Console.Out.WriteLineAsync(result.ToJsonString()).ConfigureAwait(false);
        return 0;
    }

    /// <summary>Measures owned PCM and clears it even when subsequent validation fails.</summary>
    /// <param name="request">The identified application and stream.</param>
    /// <param name="identity">The original process start identity.</param>
    /// <returns>The diagnostic metrics.</returns>
    private static async Task<JsonObject> ObserveAsync(ObservationRequest request, string identity)
    {
        var samples = await CaptureAsync(request).ConfigureAwait(false);
        try
        {
            await ValidateIdentityAsync(request, identity).ConfigureAwait(false);
            await ValidateStreamAsync(request).ConfigureAwait(false);
            await ValidateIdentityAsync(request, identity).ConfigureAwait(false);
            return Measure(request, samples);
        }
        finally
        {
            Array.Clear(samples);
        }
    }

    /// <summary>Parses and validates the four command line arguments.</summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>A validated observation request.</returns>
    private static ObservationRequest ParseArguments(string[] args)
    {
        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("Browser audio observation requires Linux.");
        }

        if (args.Length != 4)
        {
            throw new ArgumentException("Usage: ObserveBrowserAudio.cs -- PID SINK_ID APP_DLL OUTPUT_JSON", nameof(args));
        }

        var pid = int.Parse(args[0], NumberStyles.None, CultureInfo.InvariantCulture);
        var stream = int.Parse(args[1], NumberStyles.None, CultureInfo.InvariantCulture);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pid);
        ArgumentOutOfRangeException.ThrowIfNegative(stream);
        if (!Path.IsPathFullyQualified(args[2]) || !File.Exists(args[2]) ||
            !string.Equals(Path.GetExtension(args[2]), ".dll", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("APP_DLL must be an existing absolute DLL path.", nameof(args));
        }

        var output = Path.GetFullPath(args[3]);
        ValidateOutput(output);
        return new(pid, stream, args[2], output);
    }

    /// <summary>Requires a new JSON file below the detected repository's artifacts directory.</summary>
    /// <param name="output">The absolute output path.</param>
    private static void ValidateOutput(string output)
    {
        var root = FindRepository();
        var artifacts = Path.Combine(root, "artifacts");
        var prefix = artifacts + Path.DirectorySeparatorChar;
        if (!output.StartsWith(prefix, StringComparison.Ordinal) ||
            !string.Equals(Path.GetExtension(output), ".json", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("OUTPUT_JSON must be a JSON filename beneath repository artifacts.", nameof(output));
        }

        ValidatePathComponents(root);
        ValidatePathComponents(output);
        if (!File.Exists(output) && !Directory.Exists(output))
        {
            return;
        }

        throw new IOException("OUTPUT_JSON already exists; choose a new observation filename.");
    }

    /// <summary>Locates repository markers without requiring Git metadata in an isolated mirror.</summary>
    /// <returns>The absolute repository root.</returns>
    private static string FindRepository()
    {
        for (var directory = new DirectoryInfo(Environment.CurrentDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx")) &&
                File.Exists(Path.Combine(directory.FullName, "Directory.Build.props")) &&
                Directory.Exists(Path.Combine(directory.FullName, "tools")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Run from the ReactivePresentationFoundation repository or its isolated mirror.");
    }

    /// <summary>Rejects symbolic links in every existing output path component.</summary>
    /// <param name="path">The absolute path to check.</param>
    private static void ValidatePathComponents(string path)
    {
        var current = Path.GetPathRoot(path) ?? throw new ArgumentException("An absolute path is required.", nameof(path));
        foreach (var component in path[current.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, component);
            var entry = new FileInfo(current);
            if (entry.LinkTarget is not null || (entry.Exists && (entry.Attributes & FileAttributes.ReparsePoint) != 0))
            {
                throw new IOException("The output path must not traverse symbolic links.");
            }
        }
    }

    /// <summary>Reads the start identity while requiring an exact app DLL command line argument.</summary>
    /// <param name="request">The expected process owner.</param>
    /// <returns>The Linux boot ID and process start tick identity.</returns>
    private static async Task<string> ReadIdentityAsync(ObservationRequest request)
    {
        var proc = $"/proc/{request.Pid.ToString(CultureInfo.InvariantCulture)}";
        var before = await File.ReadAllTextAsync(Path.Combine(proc, "stat")).ConfigureAwait(false);
        var command = await File.ReadAllBytesAsync(Path.Combine(proc, "cmdline")).ConfigureAwait(false);
        var after = await File.ReadAllTextAsync(Path.Combine(proc, "stat")).ConfigureAwait(false);
        var start = ReadStartTicks(before);
        if (!string.Equals(start, ReadStartTicks(after), StringComparison.Ordinal) ||
            !Encoding.UTF8.GetString(command).Split('\0').Contains(request.AppDll, StringComparer.Ordinal))
        {
            throw new InvalidOperationException("The requested process identity or exact app DLL argument does not match.");
        }

        var boot = await File.ReadAllTextAsync("/proc/sys/kernel/random/boot_id").ConfigureAwait(false);
        return $"{boot.Trim()}:{start}";
    }

    /// <summary>Extracts Linux stat field 22 without treating a process name as separate fields.</summary>
    /// <param name="stat">The proc stat record.</param>
    /// <returns>The process start ticks.</returns>
    private static string ReadStartTicks(string stat)
    {
        var close = stat.LastIndexOf(')');
        if (close < 0 || close + StatNameSeparatorLength >= stat.Length)
        {
            throw new InvalidDataException("The process stat identity is malformed.");
        }

        var fields = stat[(close + StatNameSeparatorLength)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 20 || !ulong.TryParse(fields[19], NumberStyles.None, CultureInfo.InvariantCulture, out _))
        {
            throw new InvalidDataException("The process start identity is malformed.");
        }

        return fields[19];
    }

    /// <summary>Revalidates the app argument and stable process identity.</summary>
    /// <param name="request">The expected process owner.</param>
    /// <param name="identity">The originally observed process identity.</param>
    /// <returns>A task representing identity verification.</returns>
    private static async Task ValidateIdentityAsync(ObservationRequest request, string identity)
    {
        var current = await ReadIdentityAsync(request).ConfigureAwait(false);
        if (string.Equals(current, identity, StringComparison.Ordinal))
        {
            return;
        }

        throw new InvalidOperationException("The requested application exited or its PID was reused.");
    }

    /// <summary>Checks only the selected sink input's ID and dotnet process ownership.</summary>
    /// <param name="request">The expected sink input owner.</param>
    /// <returns>A task representing inventory verification.</returns>
    private static async Task ValidateStreamAsync(ObservationRequest request)
    {
        var inventory = await RunChildAsync(
            "/usr/bin/pactl",
            ["--format=json", "list", "sink-inputs"],
            InventoryDeadline,
            ReadInventoryAsync).ConfigureAwait(false);
        var entries = JsonNode.Parse(inventory)?.AsArray() ?? throw new InvalidDataException("Audio inventory is missing.");
        var properties = FindStream(entries, request.Stream)?["properties"];
        if (string.Equals(properties?["application.process.id"]?.GetValue<string>(), request.Pid.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal) &&
            string.Equals(properties?["application.process.binary"]?.GetValue<string>(), "dotnet", StringComparison.Ordinal))
        {
            return;
        }

        throw new InvalidOperationException("The requested sink input is not owned by the identified dotnet application.");
    }

    /// <summary>Finds one unambiguous stream without exposing other stream metadata.</summary>
    /// <param name="entries">The inventory entries.</param>
    /// <param name="stream">The selected stream identifier.</param>
    /// <returns>The selected stream or null.</returns>
    private static JsonNode? FindStream(JsonArray entries, int stream)
    {
        JsonNode? selected = null;
        foreach (var entry in entries)
        {
            if (entry?["index"]?.GetValue<int>() != stream)
            {
                continue;
            }

            if (selected is not null)
            {
                throw new InvalidDataException("The requested sink input ID is ambiguous.");
            }

            selected = entry;
        }

        return selected;
    }

    /// <summary>Reads bounded inventory output and observes its natural exit.</summary>
    /// <param name="child">The owned inventory child.</param>
    /// <param name="cancellationToken">The inventory deadline.</param>
    /// <returns>The inventory JSON.</returns>
    private static async Task<string> ReadInventoryAsync(Process child, CancellationToken cancellationToken)
    {
        var output = ReadPipeAsync(child.StandardOutput.BaseStream, true, cancellationToken);
        var exit = child.WaitForExitAsync(cancellationToken);
        await Task.WhenAll(output, exit).ConfigureAwait(false);
        if (child.ExitCode != 0)
        {
            throw new InvalidOperationException("Audio inventory exited unsuccessfully.");
        }

        return await output.ConfigureAwait(false);
    }

    /// <summary>Captures one second of the selected stream into RAM using the default monitor.</summary>
    /// <param name="request">The selected sink input.</param>
    /// <returns>The interleaved float32 PCM bytes.</returns>
    private static Task<byte[]> CaptureAsync(ObservationRequest request) => RunChildAsync(
        "/usr/bin/parec",
        ["--raw", "--device=@DEFAULT_MONITOR@", $"--monitor-stream={request.Stream.ToString(CultureInfo.InvariantCulture)}",
            "--format=float32le", "--rate=44100", "--channels=2"],
        CaptureDeadline,
        ReadSamplesAsync);

    /// <summary>Reads exactly the requested PCM bytes within the capture deadline.</summary>
    /// <param name="child">The owned observer child.</param>
    /// <param name="cancellationToken">The capture deadline.</param>
    /// <returns>One second of PCM bytes.</returns>
    private static async Task<byte[]> ReadSamplesAsync(Process child, CancellationToken cancellationToken)
    {
        var samples = new byte[FrameCount * ChannelCount * sizeof(float)];
        try
        {
            await child.StandardOutput.BaseStream.ReadExactlyAsync(samples, cancellationToken).ConfigureAwait(false);
            return samples;
        }
        catch
        {
            Array.Clear(samples);
            throw;
        }
    }

    /// <summary>Runs a bounded operation and preserves its errors alongside child cleanup errors.</summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="executable">The absolute child executable.</param>
    /// <param name="arguments">The child argument list.</param>
    /// <param name="timeout">The operation deadline.</param>
    /// <param name="operation">The operation using the owned child.</param>
    /// <returns>The operation result after successful cleanup.</returns>
    private static async Task<T> RunChildAsync<T>(string executable, string[] arguments, TimeSpan timeout, Func<Process, CancellationToken, Task<T>> operation)
        where T : class
    {
        var child = StartChild(executable, arguments);
        using var deadline = new CancellationTokenSource(timeout);
        using var pipeDeadline = new CancellationTokenSource(timeout + CleanupDeadline);
        var error = ReadPipeAsync(child.StandardError.BaseStream, false, pipeDeadline.Token);
        Exception? primary = null;
        T? result = default;
        try
        {
            result = await operation(child, deadline.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            primary = exception;
        }

        await deadline.CancelAsync().ConfigureAwait(false);
        var cleanup = await CleanupAsync(child, error, pipeDeadline).ConfigureAwait(false);
        DisposeChild(child, cleanup);
        ThrowFailures(primary, cleanup);
        return result ?? throw new InvalidOperationException("The owned audio operation did not return a result.");
    }

    /// <summary>Starts a shell-free child with redirected pipes owned by this tool.</summary>
    /// <param name="executable">The absolute executable path.</param>
    /// <param name="arguments">The executable argument list.</param>
    /// <returns>The started child.</returns>
    private static Process StartChild(string executable, string[] arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        return Process.Start(start) ?? throw new InvalidOperationException("The owned audio child did not start.");
    }

    /// <summary>Retains disposal failures alongside operation and cleanup failures.</summary>
    /// <param name="child">The owned child.</param>
    /// <param name="failures">The collected failures.</param>
    private static void DisposeChild(Process child, List<Exception> failures)
    {
        try
        {
            child.Dispose();
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }
    }

    /// <summary>Kills only the owned child, observes exit, and drains its remaining pipes.</summary>
    /// <param name="child">The child started by this tool.</param>
    /// <param name="error">The already running stderr drain.</param>
    /// <param name="pipeDeadline">The lifetime cancellation source for stderr.</param>
    /// <returns>All cleanup failures, if any.</returns>
    private static async Task<List<Exception>> CleanupAsync(Process child, Task<string> error, CancellationTokenSource pipeDeadline)
    {
        using var deadline = new CancellationTokenSource(CleanupDeadline);
        var failures = new List<Exception>();
        try
        {
            if (child.HasExited)
            {
                if (child.ExitCode != 0)
                {
                    failures.Add(new InvalidOperationException("The owned audio child exited unsuccessfully before cleanup."));
                }
            }
            else
            {
                child.Kill();
            }
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }

        var exit = WaitChildAsync(child, deadline.Token);
        var output = ReadPipeAsync(child.StandardOutput.BaseStream, false, deadline.Token);
        await ObserveFailureAsync(exit, failures, deadline.Token).ConfigureAwait(false);
        await ObserveFailureAsync(output, failures, deadline.Token).ConfigureAwait(false);
        await ObserveFailureAsync(error, failures, deadline.Token).ConfigureAwait(false);
        await pipeDeadline.CancelAsync().ConfigureAwait(false);
        return failures;
    }

    /// <summary>Represents both synchronous and asynchronous exit failures as an observed task.</summary>
    /// <param name="child">The owned child.</param>
    /// <param name="cancellationToken">The wait deadline.</param>
    /// <returns>A task representing the child's exit.</returns>
    private static Task WaitChildAsync(Process child, CancellationToken cancellationToken) => child.WaitForExitAsync(cancellationToken);

    /// <summary>Observes a bounded task while retaining its failure for the caller.</summary>
    /// <param name="task">The child wait or pipe drain task.</param>
    /// <param name="failures">The collected failures.</param>
    /// <param name="cancellationToken">The cleanup deadline.</param>
    /// <returns>A task representing bounded observation.</returns>
    private static async Task ObserveFailureAsync(Task task, List<Exception> failures, CancellationToken cancellationToken)
    {
        try
        {
            await task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failures.Add(exception);
            if (!task.IsCompleted)
            {
                _ = task.ContinueWith(
                    static completed => _ = completed.Exception,
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }
        }
    }

    /// <summary>Reads bounded pipe bytes, retaining inventory text only when requested.</summary>
    /// <param name="stream">The owned child's pipe.</param>
    /// <param name="retain">Whether to retain the pipe text in RAM.</param>
    /// <param name="cancellationToken">The pipe deadline.</param>
    /// <returns>The retained text or an empty string.</returns>
    private static async Task<string> ReadPipeAsync(Stream stream, bool retain, CancellationToken cancellationToken)
    {
        await using var text = new MemoryStream();
        var buffer = new byte[BufferSize];
        var total = 0;
        while (true)
        {
            var count = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (count == 0)
            {
                break;
            }

            total = checked(total + count);
            if (total > PipeByteLimit)
            {
                throw new InvalidDataException("The owned audio child's pipe exceeded its diagnostic limit.");
            }

            if (retain)
            {
                await text.WriteAsync(buffer.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
            }
        }

        return retain ? Encoding.UTF8.GetString(text.GetBuffer(), 0, (int)text.Length) : string.Empty;
    }

    /// <summary>Rethrows the original failure or combines it with every cleanup failure.</summary>
    /// <param name="primary">The operation failure.</param>
    /// <param name="cleanup">The cleanup failures.</param>
    private static void ThrowFailures(Exception? primary, List<Exception> cleanup)
    {
        if (cleanup.Count > 0)
        {
            if (primary is not null)
            {
                cleanup.Insert(0, primary);
            }

            throw new AggregateException("The owned audio operation or cleanup failed.", cleanup);
        }

        if (primary is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(primary).Throw();
    }

    /// <summary>Computes finite sample metrics without writing raw audio or stream metadata.</summary>
    /// <param name="request">The identified process and stream.</param>
    /// <param name="samples">The one-second PCM buffer.</param>
    /// <returns>The observation metrics.</returns>
    private static JsonObject Measure(ObservationRequest request, byte[] samples)
    {
        var peak = 0D;
        var squares = 0D;
        var nonzero = 0;
        for (var offset = 0; offset < samples.Length; offset += sizeof(float))
        {
            var value = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(samples.AsSpan(offset, sizeof(float))));
            if (!float.IsFinite(value))
            {
                throw new InvalidDataException("The selected stream contains nonfinite samples.");
            }

            var absolute = Math.Abs((double)value);
            peak = Math.Max(peak, absolute);
            squares += (double)value * value;
            if (absolute > 0)
            {
                nonzero++;
            }
        }

        var count = samples.Length / sizeof(float);
        return new JsonObject
        {
            ["ownerPid"] = JsonValue.Create(request.Pid),
            ["sinkInput"] = JsonValue.Create(request.Stream),
            ["sampleCount"] = JsonValue.Create(count),
            ["nonzeroSampleCount"] = JsonValue.Create(nonzero),
            [nameof(peak)] = JsonValue.Create(peak),
            ["rms"] = JsonValue.Create(Math.Sqrt(squares / count)),
            ["scope"] = JsonValue.Create(
                "Selected identified dotnet application stream; one second of 44100 Hz stereo float32 PCM in RAM. " +
                "Diagnostic metrics, no automated assertion. Assumes the selected stream uses the default sink monitor; other routing may yield silence or fail."),
        };
    }

    /// <summary>Writes a new metrics file after rechecking the artifacts path guard.</summary>
    /// <param name="output">The guarded JSON output filename.</param>
    /// <param name="result">The observation metrics.</param>
    /// <returns>A task representing the completed JSON write.</returns>
    private static async Task WriteResultAsync(string output, JsonObject result)
    {
        ValidateOutput(output);
        var parent = Path.GetDirectoryName(output) ?? throw new InvalidOperationException("The output parent is missing.");
        _ = Directory.CreateDirectory(parent);
        ValidateOutput(output);
        await using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, FileOptions.Asynchronous);
        var json = Encoding.UTF8.GetBytes(result.ToJsonString());
        await file.WriteAsync(json).ConfigureAwait(false);
    }

    /// <summary>Describes the process, stream, expected app DLL, and output file.</summary>
    /// <param name="Pid">The positive Linux process ID.</param>
    /// <param name="Stream">The nonnegative sink input ID.</param>
    /// <param name="AppDll">The exact absolute app DLL command line argument.</param>
    /// <param name="Output">The artifacts JSON output path.</param>
    private readonly record struct ObservationRequest(int Pid, int Stream, string AppDll, string Output);
}

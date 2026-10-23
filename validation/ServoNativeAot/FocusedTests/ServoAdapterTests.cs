// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Text;

namespace ServoNativeAot.Tests;

/// <summary>Compares actual native adapter binaries against the preserved Rust implementation.</summary>
[NotInParallel]
public sealed partial class ServoAdapterTests
{
    /// <summary>The original Rust adapter oracle.</summary>
    private const string RustOraclePath = "artifacts/oracle/rpf_servo_rust.dll";

    /// <summary>ABI fixture value 32.</summary>
    private const int EventSize = 32;

    /// <summary>Maximum platform diagnostic buffer length.</summary>
    private const int DiagnosticCapacity = 4096;

    /// <summary>ABI fixture value 31.</summary>
    private const int InvalidEventSize = 31;

    /// <summary>ABI fixture value 64.</summary>
    private const int BufferCapacity = 64;

    /// <summary>ABI fixture value 77.</summary>
    private const int ScriptRequest = 77;

    /// <summary>ABI fixture value 40.</summary>
    private const int ScriptSize = 40;

    /// <summary>ABI fixture value 5.</summary>
    private const int EventAttempts = 5;

    /// <summary>ABI fixture value 3.</summary>
    private const int Three = 3;

    /// <summary>ABI fixture value 2.</summary>
    private const int Two = 2;

    /// <summary>ABI fixture value 35.</summary>
    private const int MinimumTranscriptLength = 35;

    /// <summary>Exercises callbacks, native ownership, frames, optional capabilities and validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeAdapterMatchesRustWithDeterministicEngine()
    {
        var root = FindRoot();
        var rust = Run(Path.Combine(root, RustOraclePath), root);
        await File.WriteAllLinesAsync(Path.Combine(root, "artifacts/oracle/servo-rust-transcript.txt"), rust);
        var managed = Run(Path.Combine(root, "artifacts/servo-native/win-x64/rpf_servo.dll"), root);
        await File.WriteAllLinesAsync(Path.Combine(root, "artifacts/oracle/servo-aot-transcript.txt"), managed);
        await Assert.That(string.Join('\n', managed)).IsEqualTo(string.Join('\n', rust));
        await Assert.That(managed.Count).IsGreaterThan(MinimumTranscriptLength);
        await Assert.That(managed).Contains("overflow-retained:256");
        await Assert.That(managed).Contains("overflow-recovered:0");
    }

    /// <summary>Records platform loader error wording from the Rust oracle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RustLoaderErrorsExposeNativePlatformDiagnostics()
    {
        var errors = ReadLoaderErrors(RustOraclePath);
        await File.WriteAllTextAsync(Path.Combine(FindRoot(), "artifacts/oracle/servo-loader-errors.txt"), errors);
        await Assert.That(errors).Contains("Cannot resolve Servo engine path");
        await Assert.That(errors).Contains("Missing Servo export");
        var managed = ReadLoaderErrors("artifacts/servo-native/win-x64/rpf_servo.dll");
        await Assert.That(managed).IsEqualTo(errors);
    }

    /// <summary>Finds the enclosing repository.</summary>
    /// <returns>The repository directory.</returns>
    internal static string FindRoot()
    {
        var configuredRoot = Environment.GetEnvironmentVariable("RPF_TEST_REPOSITORY") ?? AppContext.BaseDirectory;
        foreach (var start in new[] { configuredRoot, AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }
        }

        throw new DirectoryNotFoundException("Repository root was not found.");
    }

    /// <summary>Reads original Rust loader diagnostics for absent paths and exports.</summary>
    /// <param name="adapterPath">The adapter whose platform diagnostics are inspected.</param>
    /// <returns>The platform error text.</returns>
    private static unsafe string ReadLoaderErrors(string adapterPath)
    {
        var library = NativeLibrary.Load(Path.Combine(FindRoot(), adapterPath));
        var open = (delegate* unmanaged[Cdecl]<byte*, nuint, uint, uint, ulong*, int>)NativeLibrary.GetExport(library, "rpf_servo_open");
        var error = (delegate* unmanaged[Cdecl]<byte*, nuint, nuint>)NativeLibrary.GetExport(library, "rpf_servo_last_error");
        var errors = new List<string>();
        var buffer = stackalloc byte[DiagnosticCapacity];
        foreach (var path in new[] { Path.Combine(FindRoot(), "artifacts/oracle/absent.dll"), Path.Combine(FindRoot(), RustOraclePath) })
        {
            var bytes = Encoding.UTF8.GetBytes(path);
            ulong handle = 0;
            fixed (byte* pointer = bytes)
            {
                errors.Add($"status:{open(pointer, (nuint)bytes.Length, 1, 1, &handle)}");
            }

            var length = error(buffer, DiagnosticCapacity);
            errors.Add(Encoding.UTF8.GetString(new ReadOnlySpan<byte>(buffer, (int)length - 1)));
        }

        return string.Join('\n', errors);
    }

    /// <summary>Records status and thread-local diagnostic text without clearing it.</summary>
    /// <param name="library">The loaded adapter.</param>
    /// <param name="results">The transcript.</param>
    /// <param name="operation">The operation label.</param>
    /// <param name="status">The returned status.</param>
    private static unsafe void RecordResult(nint library, List<string> results, string operation, int status)
    {
        results.Add($"{operation}:{status}");
        if (status >= 0)
        {
            return;
        }

        var error = (delegate* unmanaged[Cdecl]<byte*, nuint, nuint>)NativeLibrary.GetExport(library, "rpf_servo_last_error");
        var buffer = stackalloc byte[DiagnosticCapacity];
        var length = error(buffer, DiagnosticCapacity);
        results.Add(Encoding.UTF8.GetString(new ReadOnlySpan<byte>(buffer, (int)length - 1)));
    }

    /// <summary>Records the observable ABI transcript.</summary>
    /// <param name="path">The adapter library.</param>
    /// <param name="root">The repository directory.</param>
    /// <returns>The operation transcript.</returns>
    private static unsafe List<string> Run(string path, string root)
    {
        // NativeAOT libraries must remain resident for process lifetime.
        var library = NativeLibrary.Load(path);
        nint Export(string name) => NativeLibrary.GetExport(library, $"rpf_servo_{name}");
        var open = (delegate* unmanaged[Cdecl]<byte*, nuint, uint, uint, ulong*, int>)Export("open");
        var results = new List<string>();
        void Record(string operation, int status) => RecordResult(library, results, operation, status);
        ulong handle = 0;
        Record("null-output", open(null, 0, 0, 0, null));
        Record("invalid-dimensions", open(null, 0, 0, 0, &handle));
        results.Add($"zero-output:{handle}");
        var engine = Encoding.UTF8.GetBytes(Path.Combine(root, "artifacts/oracle/mock-servo-engine.dll"));
        fixed (byte* enginePath = engine)
        {
            Record("open", open(enginePath, (nuint)engine.Length, Two, Two, &handle));
        }

        RunSession(library, handle, results);
        return results;
    }

    /// <summary>Exercises a live adapter session.</summary>
    /// <param name="library">The loaded adapter.</param>
    /// <param name="handle">The session handle.</param>
    /// <param name="results">The transcript.</param>
    private static unsafe void RunSession(nint library, ulong handle, List<string> results)
    {
        nint Export(string name) => NativeLibrary.GetExport(library, $"rpf_servo_{name}");
        var close = (delegate* unmanaged[Cdecl]<ulong, int>)Export("close");
        var pump = (delegate* unmanaged[Cdecl]<ulong, int>)Export("pump");
        var resize = (delegate* unmanaged[Cdecl]<ulong, uint, uint, float, int>)Export("resize");
        var focus = (delegate* unmanaged[Cdecl]<ulong, uint, int>)Export("set_focus");
        var dialog = (delegate* unmanaged[Cdecl]<ulong, uint, int>)Export("dialog_enable");
        var shutdown = (delegate* unmanaged[Cdecl]<int>)Export("shutdown_thread");
        void Record(string operation, int status) => RecordResult(library, results, operation, status);
        Record("shutdown-live", shutdown());
        ProbeValidation(library, handle, results);
        Record("invalid-handle", pump(ulong.MaxValue));
        Record("invalid-focus", focus(handle, Two));
        Record("focus", focus(handle, 1));
        Record("dialog-enable", dialog(handle, 1));
        Record("dialog-invalid", dialog(handle, Two));
        var load = (delegate* unmanaged[Cdecl]<ulong, byte*, nuint, int>)Export("load");
        var address = "https://example.test/\u03bb"u8.ToArray();
        fixed (byte* text = address)
        {
            Record("queued-load", load(handle, text, (nuint)address.Length));
        }

        Record("pump", pump(handle));
        ReadFramesAndUrl(library, handle, results);
        Record("resize-invalid", resize(handle, 0, 1, 1));
        Record("resize-nan", resize(handle, 1, 1, float.NaN));
        Record("resize", resize(handle, Three, 1, Two));
        Record("resized-pump", pump(handle));
        ProbeDialogAndInput(library, handle, results);
        ProbeScripts(library, handle, results);
        ProbeEventOverflow(library, handle, results);
        ProbeSharedRuntime(library, handle, results);
        Record("close", close(handle));
        Record("stale", pump(handle));
        Record("duplicate-close", close(handle));
        Record("shutdown", shutdown());
    }

    /// <summary>Checks bounded event retention and recovery after synchronous callback overflow.</summary>
    /// <param name="library">The loaded adapter.</param>
    /// <param name="handle">The live session.</param>
    /// <param name="results">The transcript.</param>
    private static unsafe void ProbeEventOverflow(nint library, ulong handle, List<string> results)
    {
        const int attempts = 300;
        var load = (delegate* unmanaged[Cdecl]<ulong, byte*, nuint, int>)NativeLibrary.GetExport(library, "rpf_servo_load");
        var next = (delegate* unmanaged[Cdecl]<ulong, uint, uint, byte*, int>)NativeLibrary.GetExport(library, "rpf_servo_next_event");
        var address = "https://overflow.test/"u8.ToArray();
        var statuses = new List<int>();
        fixed (byte* text = address)
        {
            for (var i = 0; i < attempts; i++)
            {
                statuses.Add(load(handle, text, (nuint)address.Length));
            }
        }

        results.Add($"overflow-load-statuses:{string.Join(',', statuses)}");
        var packet = stackalloc byte[EventSize];
        var packets = new List<byte>();
        int status;
        while ((status = next(handle, 1, EventSize, packet)) == 1)
        {
            packets.AddRange(new ReadOnlySpan<byte>(packet, EventSize).ToArray());
        }

        RecordResult(library, results, "overflow-drained", status);
        results.Add($"overflow-retained:{packets.Count / EventSize}");
        results.Add($"overflow-packets:{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(packets.ToArray()))}");
        fixed (byte* text = address)
        {
            RecordResult(library, results, "overflow-recovered", load(handle, text, (nuint)address.Length));
        }

        RecordResult(library, results, "overflow-recovered-event", next(handle, 1, EventSize, packet));
    }

    /// <summary>Checks pointer/packet validation and handle/error ordering.</summary>
    /// <param name="library">The loaded adapter.</param>
    /// <param name="handle">The live session.</param>
    /// <param name="results">The transcript.</param>
    private static unsafe void ProbeValidation(nint library, ulong handle, List<string> results)
    {
        nint Export(string name) => NativeLibrary.GetExport(library, $"rpf_servo_{name}");
        var next = (delegate* unmanaged[Cdecl]<ulong, uint, uint, byte*, int>)Export("next_event");
        var copy = (delegate* unmanaged[Cdecl]<ulong, byte*, nuint, nuint*, int>)Export("copy_frame");
        var load = (delegate* unmanaged[Cdecl]<ulong, byte*, nuint, int>)Export("load");
        var history = (delegate* unmanaged[Cdecl]<ulong, uint*, int>)Export("history_flags");
        var url = (delegate* unmanaged[Cdecl]<ulong, byte*, nuint, nuint*, int>)Export("current_url");
        var evaluate = (delegate* unmanaged[Cdecl]<ulong, ulong, byte*, nuint, int>)Export("evaluate");
        void Record(string operation, int status) => RecordResult(library, results, operation, status);
        nuint written = 0;
        var bytes = stackalloc byte[Two];
        Record("event-null", next(handle, 1, EventSize, null));
        Record("event-handle-order", next(0, 0, 0, null));
        Record("frame-null-count", copy(handle, bytes, Two, null));
        Record("frame-null-buffer", copy(handle, null, Two, &written));
        Record("frame-handle-order", copy(0, null, Two, null));
        Record("history-null", history(handle, null));
        Record("url-null-count", url(handle, bytes, Two, null));
        Record("url-null-buffer", url(handle, null, Two, &written));
        Record("load-null", load(handle, null, 0));
        bytes[0] = byte.MaxValue;
        Record("load-utf8", load(handle, bytes, 1));
        Record("script-utf8", evaluate(handle, ScriptRequest, bytes, 1));
        Record("script-null", evaluate(handle, ScriptRequest, null, 1));
        bytes[0] = (byte)'a';
        bytes[1] = 0;
        Record("load-nul", load(handle, bytes, Two));
        var popupEnable = (delegate* unmanaged[Cdecl]<ulong, uint, int>)Export("popup_enable");
        var popupTake = (delegate* unmanaged[Cdecl]<ulong, uint, uint, ulong*, int>)Export("popup_take");
        ulong child = ulong.MaxValue;
        Record("popup-policy-validation", popupEnable(0, Two));
        Record("popup-optional-missing", popupEnable(handle, 1));
        Record("popup-output-validation", popupTake(handle, 1, 1, null));
        Record("popup-take-optional-missing", popupTake(handle, 1, 1, &child));
        results.Add($"popup-failed-output:{child}");
    }

    /// <summary>Checks shared runtime reuse and owner-thread rejection.</summary>
    /// <param name="library">The loaded adapter.</param>
    /// <param name="handle">The first view.</param>
    /// <param name="results">The transcript.</param>
    private static unsafe void ProbeSharedRuntime(nint library, ulong handle, List<string> results)
    {
        var path = Path.Combine(FindRoot(), "artifacts/oracle/mock-servo-engine.dll");
        var engine = NativeLibrary.Load(path);
        var count = (delegate* unmanaged[Cdecl]<uint>)NativeLibrary.GetExport(engine, "mock_runtime_count");
        var before = count();
        var open = (delegate* unmanaged[Cdecl]<byte*, nuint, uint, uint, ulong*, int>)NativeLibrary.GetExport(library, "rpf_servo_open");
        var close = (delegate* unmanaged[Cdecl]<ulong, int>)NativeLibrary.GetExport(library, "rpf_servo_close");
        var pumpAddress = NativeLibrary.GetExport(library, "rpf_servo_pump");
        var bytes = Encoding.UTF8.GetBytes(path);
        ulong sibling = 0;
        fixed (byte* pointer = bytes)
        {
            RecordResult(library, results, "sibling-open", open(pointer, (nuint)bytes.Length, 1, 1, &sibling));
        }

        results.Add($"shared-runtime-new-count:{count() - before}");
        var worker = new Thread(() =>
        {
            var pump = (delegate* unmanaged[Cdecl]<ulong, int>)pumpAddress;
            RecordResult(library, results, "wrong-thread", pump(handle));
        });
        worker.Start();
        worker.Join();
        RecordResult(library, results, "sibling-close", close(sibling));
    }

    /// <summary>Checks synchronous completions, retained results and cancellation.</summary>
    /// <param name="library">The adapter.</param>
    /// <param name="handle">The session.</param>
    /// <param name="results">The transcript.</param>
    private static unsafe void ProbeScripts(nint library, ulong handle, List<string> results)
    {
        nint Export(string name) => NativeLibrary.GetExport(library, $"rpf_servo_{name}");
        var evaluate = (delegate* unmanaged[Cdecl]<ulong, ulong, byte*, nuint, int>)Export("evaluate");
        var next = (delegate* unmanaged[Cdecl]<ulong, uint, uint, byte*, int>)Export("next_script");
        var copy = (delegate* unmanaged[Cdecl]<ulong, ulong, byte*, nuint, nuint*, int>)Export("copy_script");
        var abandon = (delegate* unmanaged[Cdecl]<ulong, ulong, int>)Export("abandon_script");
        void Record(string operation, int status) => RecordResult(library, results, operation, status);
        var packet = stackalloc byte[ScriptSize];
        var bytes = stackalloc byte[BufferCapacity];
        nuint written = 0;
        Record("script", evaluate(handle, ScriptRequest, null, 0));
        Record("script-result", next(handle, 1, ScriptSize, packet));
        results.Add($"script-packet:{Convert.ToHexString(new ReadOnlySpan<byte>(packet, ScriptSize))}");
        Record("script-retained", next(handle, 1, ScriptSize, packet));
        Record("script-duplicate", evaluate(handle, ScriptRequest, null, 0));
        Record("script-mismatch", copy(handle, 1, bytes, BufferCapacity, &written));
        Record("script-copy", copy(handle, ScriptRequest, bytes, BufferCapacity, &written));
        Record("script-empty", next(handle, 1, ScriptSize, packet));
        bytes[0] = (byte)'b';
        Record("script-invalid-completion", evaluate(handle, ScriptRequest, bytes, 1));
        Record("script-invalid-result", next(handle, 1, ScriptSize, packet));
        results.Add($"script-invalid-packet:{Convert.ToHexString(new ReadOnlySpan<byte>(packet, ScriptSize))}");
        Record("script-small", copy(handle, ScriptRequest, bytes, 1, &written));
        Record("script-error-text", copy(handle, ScriptRequest, bytes, BufferCapacity, &written));
        results.Add($"script-text:{Encoding.UTF8.GetString(new ReadOnlySpan<byte>(bytes, (int)written))}");
        bytes[0] = (byte)'e';
        Record("script-submission-error", evaluate(handle, ScriptRequest, bytes, 1));
        Record("script-cancelled", next(handle, 1, ScriptSize, packet));
        Record("script-abandon-empty", abandon(handle, ScriptRequest));
        Record("script-abandon-submit", evaluate(handle, ScriptRequest, null, 0));
        Record("script-abandon", abandon(handle, ScriptRequest));
        Record("script-abandoned", next(handle, 1, ScriptSize, packet));
    }

    /// <summary>Exercises retained dialogs and optional input calls.</summary>
    /// <param name="library">The loaded adapter.</param>
    /// <param name="handle">The session.</param>
    /// <param name="results">The transcript.</param>
    private static unsafe void ProbeDialogAndInput(nint library, ulong handle, List<string> results)
    {
        nint Export(string name) => NativeLibrary.GetExport(library, $"rpf_servo_{name}");
        var next = (delegate* unmanaged[Cdecl]<ulong, ulong*, byte*, nuint, nuint*, int>)Export("dialog_next");
        var respond = (delegate* unmanaged[Cdecl]<ulong, ulong, uint, byte*, nuint, int>)Export("dialog_respond");
        var pointer = (delegate* unmanaged[Cdecl]<ulong, uint, int, double, double, int>)Export("pointer");
        var wheel = (delegate* unmanaged[Cdecl]<ulong, double, double, double, double, uint, int>)Export("wheel");
        var keyboard = (delegate* unmanaged[Cdecl]<ulong, void*, int>)Export("keyboard");
        var clear = (delegate* unmanaged[Cdecl]<ulong, int>)Export("clear_text");
        void Record(string operation, int status) => RecordResult(library, results, operation, status);
        var bytes = stackalloc byte[BufferCapacity];
        nuint required = 0;
        ulong request = 0;
        Record("dialog-query", next(handle, &request, null, 0, &required));
        results.Add($"dialog-required:{required}");
        Record("dialog-read", next(handle, &request, bytes, BufferCapacity, &required));
        results.Add($"dialog-bytes:{Convert.ToHexString(new ReadOnlySpan<byte>(bytes, (int)required))}");
        Record("dialog-response", respond(handle, request, 1, null, 0));
        Record("dialog-stale", respond(handle, request, 1, null, 0));
        Record("dialog-empty", next(handle, &request, bytes, BufferCapacity, &required));
        Record("pointer", pointer(handle, 1, 0, 1, Two));
        Record("wheel", wheel(handle, 1, Two, Three, 1, 0));
        Record("wheel-invalid", wheel(handle, 1, Two, Three, 1, Three));
        Record("keyboard-null", keyboard(handle, null));
        Record("clear-text", clear(handle));
    }

    /// <summary>Reads copied callbacks and query buffers.</summary>
    /// <param name="library">The loaded adapter.</param>
    /// <param name="handle">The session.</param>
    /// <param name="results">The transcript.</param>
    private static unsafe void ReadFramesAndUrl(nint library, ulong handle, List<string> results)
    {
        nint Export(string name) => NativeLibrary.GetExport(library, $"rpf_servo_{name}");
        var next = (delegate* unmanaged[Cdecl]<ulong, uint, uint, byte*, int>)Export("next_event");
        var copy = (delegate* unmanaged[Cdecl]<ulong, byte*, nuint, nuint*, int>)Export("copy_frame");
        var history = (delegate* unmanaged[Cdecl]<ulong, uint*, int>)Export("history_flags");
        var url = (delegate* unmanaged[Cdecl]<ulong, byte*, nuint, nuint*, int>)Export("current_url");
        void Record(string operation, int status) => RecordResult(library, results, operation, status);
        var packet = stackalloc byte[ScriptSize];
        Record("packet-version", next(handle, Two, EventSize, packet));
        Record("packet-size", next(handle, 1, InvalidEventSize, packet));
        for (var i = 0; i < EventAttempts; i++)
        {
            var status = next(handle, 1, EventSize, packet);
            Record("event", status);
            if (status == 1)
            {
                results.Add($"packet:{Convert.ToHexString(new ReadOnlySpan<byte>(packet, EventSize))}");
            }
        }

        nuint written = 0;
        var pixels = stackalloc byte[BufferCapacity];
        Record("small-frame", copy(handle, pixels, 1, &written));
        results.Add($"required:{written}");
        Record("frame", copy(handle, pixels, BufferCapacity, &written));
        results.Add($"pixels:{Convert.ToHexString(new ReadOnlySpan<byte>(pixels, (int)written))}");
        Record("empty-frame", copy(handle, pixels, BufferCapacity, &written));
        uint flags = 0;
        Record("history", history(handle, &flags));
        results.Add($"flags:{flags}");
        Record("url-query", url(handle, null, 0, &written));
        results.Add($"url-length:{written}");
        Record("url-small", url(handle, pixels, 1, &written));
        Record("url", url(handle, pixels, BufferCapacity, &written));
        results.Add($"url-bytes:{Convert.ToHexString(new ReadOnlySpan<byte>(pixels, (int)written))}");
    }
}

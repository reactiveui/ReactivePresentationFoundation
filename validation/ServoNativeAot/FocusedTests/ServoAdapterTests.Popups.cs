// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Text;

namespace ServoNativeAot.Tests;

/// <summary>Checks transferred popup state and delayed callback retirement.</summary>
public sealed partial class ServoAdapterTests
{
    /// <summary>Checks popup adoption preserves engine navigation and survives parent closure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PopupAdoptionAndDelayedCompletionMatchRust()
    {
        var root = FindRoot();
        var rust = RunPopup(root, RustOraclePath);
        var managed = RunPopup(root, "artifacts/servo-native/win-x64/rpf_servo.dll");
        await File.WriteAllLinesAsync(Path.Combine(root, "artifacts/oracle/servo-rust-popup-transcript.txt"), rust);
        await File.WriteAllLinesAsync(Path.Combine(root, "artifacts/oracle/servo-aot-popup-transcript.txt"), managed);
        await Assert.That(string.Join('\n', managed)).IsEqualTo(string.Join('\n', rust));
        await Assert.That(managed).Contains("popup-url:https://popup.test/adopted");
        await Assert.That(managed).Contains("popup-parent-closed-pump:0");
        await Assert.That(managed).Contains("popup-adopt:1");
    }

    /// <summary>Runs transferred-view and late-completion operations through the C ABI.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="adapterPath">The adapter path.</param>
    /// <returns>The observable transcript.</returns>
    private static unsafe List<string> RunPopup(string root, string adapterPath)
    {
        var library = NativeLibrary.Load(Path.Combine(root, adapterPath));
        var fixturePath = Path.Combine(root, "artifacts/oracle/mock-popup-engine.dll");
        var fixture = NativeLibrary.Load(fixturePath);
        nint Export(string name) => NativeLibrary.GetExport(library, $"rpf_servo_{name}");
        var open = (delegate* unmanaged[Cdecl]<byte*, nuint, uint, uint, ulong*, int>)Export("open");
        var enable = (delegate* unmanaged[Cdecl]<ulong, uint, int>)Export("popup_enable");
        var take = (delegate* unmanaged[Cdecl]<ulong, uint, uint, ulong*, int>)Export("popup_take");
        var pump = (delegate* unmanaged[Cdecl]<ulong, int>)Export("pump");
        var close = (delegate* unmanaged[Cdecl]<ulong, int>)Export("close");
        var evaluate = (delegate* unmanaged[Cdecl]<ulong, ulong, byte*, nuint, int>)Export("evaluate");
        var url = (delegate* unmanaged[Cdecl]<ulong, byte*, nuint, nuint*, int>)Export("current_url");
        var results = new List<string>();
        void Record(string operation, int status) => RecordResult(library, results, operation, status);
        var path = Encoding.UTF8.GetBytes(fixturePath);
        ulong parent = 0;
        fixed (byte* bytes = path)
        {
            Record("popup-parent-open", open(bytes, (nuint)path.Length, Two, Two, &parent));
        }

        Record("popup-enable", enable(parent, 1));
        ulong child = 0;
        Record("popup-adopt", take(parent, Two, Two, &child));
        var bytesOut = stackalloc byte[BufferCapacity];
        nuint written = 0;
        Record("popup-url-status", url(child, bytesOut, BufferCapacity, &written));
        results.Add($"popup-url:{Encoding.UTF8.GetString(new ReadOnlySpan<byte>(bytesOut, (int)written))}");
        var delayed = (byte)'d';
        Record("popup-delayed-script", evaluate(child, ScriptRequest, &delayed, 1));
        Record("popup-parent-close", close(parent));
        Record("popup-parent-closed-pump", pump(child));
        Record("popup-child-close", close(child));
        ((delegate* unmanaged[Cdecl]<void>)NativeLibrary.GetExport(fixture, "mock_complete_delayed_script"))();
        Record("popup-stale-pump", pump(child));
        var shutdown = (delegate* unmanaged[Cdecl]<int>)Export("shutdown_thread");
        Record("popup-shutdown", shutdown());
        return results;
    }
}

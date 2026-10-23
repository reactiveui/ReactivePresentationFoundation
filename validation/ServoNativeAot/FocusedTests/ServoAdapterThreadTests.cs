// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Text;

namespace ServoNativeAot.Tests;

/// <summary>Checks native owner-thread teardown against the Rust oracle.</summary>
[NotInParallel]
public sealed class ServoAdapterThreadTests
{
    /// <summary>Pins the Rust oracle's late-callback and owner-thread teardown behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RustNativeThreadExitHandlesLateCallbacks()
    {
        var transcript = Run(ServoAdapterTests.FindRoot(), "artifacts/oracle/rpf_servo_rust.dll", "rust-reference");
        await Assert.That(transcript).IsEqualTo("0:0:1:1:True:True:4:0:-5");
    }

    /// <summary>Checks automatic release when a native-created owner thread exits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeThreadExitReleasesViewsAndRuntimeOnOwnerThread()
    {
        var root = ServoAdapterTests.FindRoot();
        var rust = Run(root, "artifacts/oracle/rpf_servo_rust.dll", "rust");
        await File.WriteAllTextAsync(Path.Combine(root, "artifacts/oracle/servo-rust-thread-exit.txt"), rust);
        var managed = Run(root, "artifacts/servo-native/win-x64/rpf_servo.dll", "aot");
        await File.WriteAllTextAsync(Path.Combine(root, "artifacts/oracle/servo-aot-thread-exit.txt"), managed);
        await Assert.That(managed).IsEqualTo(rust);
        await Assert.That(managed).IsEqualTo("0:0:1:1:True:True:4:0:-5");
    }

    /// <summary>Runs native C worker threads without entering the test host runtime.</summary>
    /// <param name="root">The repository.</param>
    /// <param name="adapterPath">The adapter path.</param>
    /// <param name="suffix">The unique fixture engine suffix.</param>
    /// <returns>The teardown transcript.</returns>
    private static unsafe string Run(string root, string adapterPath, string suffix)
    {
        var enginePath = Path.Combine(root, $"artifacts/oracle/mock-servo-exit-{suffix}.dll");
        File.Copy(Path.Combine(root, "artifacts/oracle/mock-servo-engine.dll"), enginePath, true);
        var library = NativeLibrary.Load(Path.Combine(root, adapterPath));
        var engine = NativeLibrary.Load(enginePath);
        ((delegate* unmanaged[Cdecl]<void>)NativeLibrary.GetExport(engine, "mock_enable_free_callbacks"))();
        var open = NativeLibrary.GetExport(library, "rpf_servo_open");
        var run = (delegate* unmanaged[Cdecl]<nint, byte*, nuint, int*, uint*, int>)NativeLibrary.GetExport(engine, "mock_run_adapter_thread");
        var path = Encoding.UTF8.GetBytes(enginePath);
        int opened = 0;
        uint owner = 0;
        fixed (byte* bytes = path)
        {
            var first = run(open, bytes, (nuint)path.Length, &opened, &owner);
            var views = Read(engine, "mock_free_view_count");
            var runtimes = Read(engine, "mock_free_runtime_count");
            var viewThread = Read(engine, "mock_free_view_thread");
            var runtimeThread = Read(engine, "mock_free_runtime_thread");
            var callbacks = Read(engine, "mock_free_callback_attempts");
            int secondStatus = 0;
            uint secondOwner = 0;
            var second = run(open, bytes, (nuint)path.Length, &secondStatus, &secondOwner);
            return $"{first}:{opened}:{views}:{runtimes}:{viewThread == owner}:{runtimeThread == owner}:{callbacks}:{second}:{secondStatus}";
        }
    }

    /// <summary>Reads one fixture metric.</summary>
    /// <param name="engine">The engine library.</param>
    /// <param name="name">The metric export.</param>
    /// <returns>The metric value.</returns>
    private static unsafe uint Read(nint engine, string name) => ((delegate* unmanaged[Cdecl]<uint>)NativeLibrary.GetExport(engine, name))();
}

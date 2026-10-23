// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Text;

namespace ServoNativeAot.Tests;

/// <summary>Checks the actual Native AOT library on its current publishing host.</summary>
[NotInParallel]
public sealed class ServoPortableSmokeTests
{
    /// <summary>The unchanged native event layout size.</summary>
    private const uint EventPacketSize = 32;

    /// <summary>The native status for a missing engine path.</summary>
    private const int MissingEngineStatus = -2;

    /// <summary>Loads the platform binary and exercises its OS path-error interop.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublishedAdapterPreservesAbiAndMissingEngineFailure()
    {
        var result = Inspect();
        await Assert.That(result.Version).IsEqualTo(1U);
        await Assert.That(result.EventSize).IsEqualTo(EventPacketSize);
        await Assert.That(result.Status).IsEqualTo(MissingEngineStatus);
        await Assert.That(result.Handle).IsEqualTo(0UL);
        await Assert.That(result.Error).Contains("Cannot resolve Servo engine path");
    }

    /// <summary>Invokes the native exports without unloading the AOT runtime.</summary>
    /// <returns>The native metadata and failed-open result.</returns>
    private static unsafe (uint Version, uint EventSize, int Status, ulong Handle, string Error) Inspect()
    {
        var root = ServoAdapterTests.FindRoot();
        var unixName = OperatingSystem.IsMacOS() ? "librpf_servo.dylib" : "librpf_servo.so";
        var name = OperatingSystem.IsWindows() ? "rpf_servo.dll" : unixName;
        var library = NativeLibrary.Load(Path.Combine(root, "artifacts", "servo-aot", RuntimeInformation.RuntimeIdentifier, name));
        var version = ((delegate* unmanaged[Cdecl]<uint>)NativeLibrary.GetExport(library, "rpf_servo_abi_version"))();
        var size = ((delegate* unmanaged[Cdecl]<uint>)NativeLibrary.GetExport(library, "rpf_servo_event_size"))();
        var open = (delegate* unmanaged[Cdecl]<byte*, nuint, uint, uint, ulong*, int>)NativeLibrary.GetExport(library, "rpf_servo_open");
        var missing = Encoding.UTF8.GetBytes(Path.Combine(root, "artifacts", $"missing-servo-engine-{Guid.NewGuid():N}"));
        ulong handle = ulong.MaxValue;
        int status;
        fixed (byte* path = missing)
        {
            status = open(path, (nuint)missing.Length, 1, 1, &handle);
        }

        var lastError = (delegate* unmanaged[Cdecl]<byte*, nuint, nuint>)NativeLibrary.GetExport(library, "rpf_servo_last_error");
        var error = new byte[checked((int)lastError(null, 0))];
        fixed (byte* output = error)
        {
            _ = lastError(output, (nuint)error.Length);
        }

        return (version, size, status, handle, Encoding.UTF8.GetString(error).TrimEnd('\0'));
    }
}

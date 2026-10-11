// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Metal;

/// <summary>A Metal device and command queue created for Skia.</summary>
internal sealed class MetalDevice : IDisposable
{
    /// <summary>Whether the object has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="MetalDevice"/> class.</summary>
    /// <param name="device">The retained device.</param>
    /// <param name="queue">The retained command queue.</param>
    /// <param name="name">The device name.</param>
    private MetalDevice(nint device, nint queue, string name)
    {
        Device = device;
        Queue = queue;
        Name = name;
    }

    /// <summary>Gets the MTLDevice object.</summary>
    internal nint Device { get; }

    /// <summary>Gets the MTLCommandQueue object.</summary>
    internal nint Queue { get; }

    /// <summary>Gets the device name.</summary>
    internal string Name { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        var release = UnsafeNativeMethods.RegisterSelector("release");
        _ = UnsafeNativeMethods.SendMessage(Queue, release);
        _ = UnsafeNativeMethods.SendMessage(Device, release);
    }

    /// <summary>Creates a device and queue on the system default GPU.</summary>
    /// <returns>The device, or null when Metal is unavailable.</returns>
    internal static MetalDevice? TryCreate()
    {
        try
        {
            return Create();
        }
        catch (DllNotFoundException)
        {
            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Creates the device and queue inside an autorelease pool.</summary>
    /// <returns>The device, or null when Metal reports none.</returns>
    private static MetalDevice? Create()
    {
        var pool = UnsafeNativeMethods.PushAutoreleasePool();
        try
        {
            var device = UnsafeNativeMethods.CreateSystemDefaultDevice();
            if (device == 0)
            {
                return null;
            }

            var queue = UnsafeNativeMethods.SendMessage(device, UnsafeNativeMethods.RegisterSelector("newCommandQueue"));
            if (queue == 0)
            {
                _ = UnsafeNativeMethods.SendMessage(device, UnsafeNativeMethods.RegisterSelector("release"));
                return null;
            }

            var nameObject = UnsafeNativeMethods.SendMessage(device, UnsafeNativeMethods.RegisterSelector("name"));
            var utf8 = UnsafeNativeMethods.SendMessage(nameObject, UnsafeNativeMethods.RegisterSelector("UTF8String"));
            return new(device, queue, Marshal.PtrToStringUTF8(utf8) ?? string.Empty);
        }
        finally
        {
            UnsafeNativeMethods.PopAutoreleasePool(pool);
        }
    }
}

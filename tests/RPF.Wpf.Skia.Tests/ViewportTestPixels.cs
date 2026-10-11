// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#if NET9_0_OR_GREATER
using PixelLock = System.Threading.Lock;
#else
using PixelLock = object;
#endif

namespace RPF.Wpf.Skia.Tests;

/// <summary>Owns one pinned opaque BGRA test image with independent wrapper retirement.</summary>
/// <param name="width">The width.</param>
/// <param name="height">The height.</param>
/// <param name="released">The released.</param>
internal sealed class ViewportTestPixels(int width, int height, Action released)
{
    /// <summary>Defines pixel bytes for the retained viewport.</summary>
    private const int PixelBytes = 4;

    /// <summary>Stores gate for the retained viewport.</summary>
    private readonly PixelLock _gate = new();

    /// <summary>Stores bytes for the retained viewport.</summary>
    private readonly byte[] _bytes = CreatePixels(width, height);

    /// <summary>Stores pin for the retained viewport.</summary>
    private GCHandle _pin;

    /// <summary>Stores references for the retained viewport.</summary>
    private int _references = 1;

    /// <summary>Gets the immutable image width.</summary>
    internal int Width { get; } = width;

    /// <summary>Gets the immutable image height.</summary>
    internal int Height { get; } = height;

    /// <summary>Gets the packed BGRA stride.</summary>
    internal int RowBytes => checked(Width * PixelBytes);

    /// <summary>Gets the total readable byte count.</summary>
    internal long ByteLength => _bytes.LongLength;

    /// <summary>Gets valid pinned pixels while at least one independent reference remains.</summary>
    [SuppressMessage(
        "Interop",
        "SST2328",
        Justification = "The fixture implements the independent lease pixel contract with a counted pinned byte buffer; this internal borrowed address is readable only while references remain.")]
    internal nint Address
    {
        get
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                if (!_pin.IsAllocated)
                {
                    _pin = GCHandle.Alloc(_bytes, GCHandleType.Pinned);
                }

                return _pin.AddrOfPinnedObject();
            }
        }
    }

    /// <summary>Adds an independent test wrapper.</summary>
    internal void AddReference()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_references == 0, this);
            _references = checked(_references + 1);
        }
    }

    /// <summary>Releases one independent wrapper and frees the actual pin exactly once.</summary>
    internal void Release()
    {
        lock (_gate)
        {
            _references--;
            if (_references != 0)
            {
                return;
            }

            if (_pin.IsAllocated)
            {
                _pin.Free();
            }

            released();
        }
    }

    /// <summary>Creates opaque original pixels for real pinned-allocation retirement checks.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The operation result.</returns>
    private static byte[] CreatePixels(int width, int height)
    {
        var bytes = new byte[checked(width * height * PixelBytes)];
        Array.Fill(bytes, byte.MaxValue);
        return bytes;
    }
}

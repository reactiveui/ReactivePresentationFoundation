// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Tools;

/// <summary>Hosts the focused surface required by the core Wayland selection protocol.</summary>
internal sealed class ClipboardProbeWindow : IDisposable
{
    /// <summary>The native pointer event category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The native pointer-button press kind.</summary>
    private const uint PointerButtonPressed = 4;

    /// <summary>The ordered-input ABI version.</summary>
    private const uint EventVersion = 1;

    /// <summary>The ordered-input ABI packet size.</summary>
    private const uint EventSize = 48;

    /// <summary>The probe surface width.</summary>
    private const int Width = 360;

    /// <summary>The probe surface height.</summary>
    private const int Height = 160;

    /// <summary>The height of the dark activation band.</summary>
    private const int HeaderHeight = 56;

    /// <summary>The interval between native state samples.</summary>
    private const int PollIntervalMilliseconds = 10;

    /// <summary>The owned native window identity.</summary>
    private readonly ulong _handle;

    /// <summary>Initializes a new instance of the <see cref="ClipboardProbeWindow"/> class.</summary>
    /// <param name="title">The native window title.</param>
    internal unsafe ClipboardProbeWindow(string title)
    {
        var titleBytes = Encoding.UTF8.GetBytes(title);
        _handle = NativeMethods.Create(titleBytes, checked((uint)titleBytes.Length), Width, Height);
        if (_handle == 0)
        {
            throw new InvalidOperationException("The native Wayland clipboard probe window could not be created.");
        }

        var pixels = new uint[Width * Height];
        for (var index = 0; index < pixels.Length; index++)
        {
            pixels[index] = index / Width < HeaderHeight ? 0x00264f78U : 0x00e8f1f8U;
        }

        fixed (uint* pointer = pixels)
        {
            if (NativeMethods.Present(_handle, (nint)pointer, checked((ulong)pixels.Length), Width, Height) != 0)
            {
                throw new InvalidOperationException("The native Wayland clipboard probe window could not be presented.");
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose() => _ = NativeMethods.Close(_handle);

    /// <summary>Waits for a real pointer press to supply focus and a compositor serial.</summary>
    /// <param name="timeout">The bounded wait duration.</param>
    /// <param name="timeProvider">The time source used to enforce the bound.</param>
    internal void WaitForClick(TimeSpan timeout, TimeProvider timeProvider)
    {
        var start = timeProvider.GetTimestamp();
        while (timeProvider.GetElapsedTime(start) < timeout)
        {
            if (NativeMethods.Poll(_handle, out var state) != 0 || state.Open == 0)
            {
                throw new InvalidOperationException("The native Wayland clipboard probe window closed before activation.");
            }

            if (state.LeftButton != 0 || HasPointerPress())
            {
                return;
            }

            Thread.Sleep(PollIntervalMilliseconds);
        }

        throw new TimeoutException("The native Wayland clipboard probe did not receive a focus click.");
    }

    /// <summary>Drains ordered input until a pointer press is observed.</summary>
    /// <returns><see langword="true"/> when the native queue contained a pointer press.</returns>
    private bool HasPointerPress()
    {
        while (true)
        {
            var result = NativeMethods.NextEvent(_handle, EventVersion, EventSize, out var input);
            if (result == 0)
            {
                return false;
            }

            if (result < 0)
            {
                throw new InvalidOperationException($"The native Wayland input queue failed with status {result}.");
            }

            if (input.Category == PointerCategory && input.Kind == PointerButtonPressed)
            {
                return true;
            }
        }
    }
}

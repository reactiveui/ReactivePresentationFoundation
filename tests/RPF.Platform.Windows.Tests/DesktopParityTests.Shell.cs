// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Shell;

namespace DesktopParity;

/// <summary>Desktop layered window and jump list checks.</summary>
public sealed partial class DesktopParityTests
{
    /// <summary>The dimensions of the premultiplied surface.</summary>
    private const int SurfaceSize = 32;

    /// <summary>Submit two premultiplied surfaces across a host resize.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayeredChild()
    {
        const int ResizedWidth = 24;
        using var host = new PixelHost { Width = SurfaceSize, Height = SurfaceSize };
        var result = Show(host, window =>
        {
            var first = host.Update(0x80800000);
            host.Width = ResizedWidth;
            window.UpdateLayout();
            var second = host.Update(0x40000040);
            return (first, second);
        });
        await Assert.That(result.first).IsTrue();
        await Assert.That(result.second).IsTrue();
    }

    /// <summary>Apply a custom task and reject a missing path under a private app ID.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Categories()
    {
        var id = $"RPF.DesktopParity.{Environment.ProcessId}";
        var hr = NativeMethods.SetCurrentProcessExplicitAppUserModelID(id);
        await Assert.That(hr).IsEqualTo(0);
        var list = new JumpList { ShowRecentCategory = true, ShowFrequentCategory = true };
        var rejected = 0;
        var removed = 0;
        list.JumpItemsRejected += (_, e) => rejected += e.RejectedItems.Count;
        list.JumpItemsRemovedByUser += (_, e) => removed += e.RemovedItems.Count;
        list.JumpItems.Add(new JumpTask { Title = "Test", ApplicationPath = Environment.ProcessPath!, CustomCategory = "Sample" });
        list.JumpItems.Add(new JumpPath { Path = Path.Combine(AppContext.BaseDirectory, "missing.invalid") });
        try
        {
            list.Apply();
            await Assert.That(rejected).IsEqualTo(1);
            await Assert.That(list.JumpItems.Count).IsEqualTo(1);
            await Assert.That(removed).IsEqualTo(0);
        }
        finally
        {
            new JumpList().Apply();
        }
    }

    /// <summary>Hosts a layered HWND with a memory-backed premultiplied surface.</summary>
    private sealed class PixelHost : HwndHost
    {
        /// <summary>Submit a uniform premultiplied surface to the native child.</summary>
        /// <param name="pixel">The color to write to every pixel.</param>
        /// <returns>Whether Windows accepted the surface.</returns>
        internal unsafe bool Update(uint pixel)
        {
            const int BitmapInfoHeaderSize = 40;
            const int OnePlane32BitsPerPixel = 0x200001;
            const int AlphaBlend = 2;
            const int HeightShift = 32;
            var dc = NativeMethods.CreateCompatibleDC(0);
            var info = stackalloc int[]
            {
                BitmapInfoHeaderSize, SurfaceSize, -SurfaceSize, OnePlane32BitsPerPixel, 0, 0, 0, 0, 0, 0, 0,
            };
            var bitmap = NativeMethods.CreateDIBSection(dc, info, 0, out var data, 0, 0);
            var previous = NativeMethods.SelectObject(dc, bitmap);
            try
            {
                if (data == 0)
                {
                    return false;
                }

                new Span<uint>((void*)data, SurfaceSize * SurfaceSize).Fill(pixel);
                long size = ((long)SurfaceSize << HeightShift) | SurfaceSize;
                long origin = 0;
                uint blend = 0x01ff0000;
                return NativeMethods.UpdateLayeredWindow(Handle, 0, 0, &size, dc, &origin, 0, &blend, AlphaBlend) != 0;
            }
            finally
            {
                _ = NativeMethods.SelectObject(dc, previous);
                _ = NativeMethods.DeleteObject(bitmap);
                _ = NativeMethods.DeleteDC(dc);
            }
        }

        /// <inheritdoc/>
        protected override HandleRef BuildWindowCore(HandleRef hwndParent)
        {
            const uint Layered = 0x80000;
            const uint ChildVisible = 0x50000000;
            return new(this, NativeMethods.CreateWindowExW(
                Layered,
                "STATIC",
                string.Empty,
                ChildVisible,
                0,
                0,
                SurfaceSize,
                SurfaceSize,
                hwndParent.Handle,
                0,
                0,
                0));
        }

        /// <inheritdoc/>
        protected override void DestroyWindowCore(HandleRef hwnd) => _ = NativeMethods.DestroyWindow(hwnd.Handle);
    }
}

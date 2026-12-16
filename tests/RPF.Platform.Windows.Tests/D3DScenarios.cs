// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives a <see cref="D3DImage"/> with surfaces of a real Direct3D 9 device and describes what happens as text.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
internal static unsafe partial class D3DScenarios
{
    /// <summary>The version of the Direct3D 9 runtime.</summary>
    private const uint SdkVersion = 32;

    /// <summary>The slot of <c>CreateDeviceEx</c> in <c>IDirect3D9Ex</c>.</summary>
    private const int CreateDeviceExSlot = 20;

    /// <summary>The slot of <c>CreateRenderTarget</c> in <c>IDirect3DDevice9</c>.</summary>
    private const int CreateRenderTargetSlot = 28;

    /// <summary>The slot of <c>Release</c>.</summary>
    private const int ReleaseSlot = 2;

    /// <summary>The format <c>D3DFMT_A8R8G8B8</c>.</summary>
    private const uint A8R8G8B8 = 21;

    /// <summary>The format <c>D3DFMT_X8R8G8B8</c>.</summary>
    private const uint X8R8G8B8 = 22;

    /// <summary>The format <c>D3DFMT_R5G6B5</c>.</summary>
    private const uint R5G6B5 = 23;

    /// <summary>The width of the surfaces.</summary>
    private const int SurfaceWidth = 64;

    /// <summary>The height of the surfaces.</summary>
    private const int SurfaceHeight = 32;

    /// <summary>The bytes of the presentation parameters.</summary>
    private const int ParameterBytes = 64;

    /// <summary>The behavior flags of the device.</summary>
    private const uint Behavior = 0x40 | 0x4 | 0x2;

    /// <summary>The offset of the back buffer width in the parameters.</summary>
    private const int WidthOffset = 0;

    /// <summary>The offset of the back buffer height in the parameters.</summary>
    private const int HeightOffset = 4;

    /// <summary>The offset of the back buffer count in the parameters.</summary>
    private const int CountOffset = 12;

    /// <summary>The offset of the swap effect in the parameters.</summary>
    private const int SwapOffset = 24;

    /// <summary>The offset of the window in the parameters.</summary>
    private const int WindowOffset = 32;

    /// <summary>The offset of the windowed flag in the parameters.</summary>
    private const int WindowedOffset = 40;

    /// <summary>The time that a try to lock waits.</summary>
    private const int TryLockMilliseconds = 50;

    /// <summary>A resource type that does not exist.</summary>
    private const int UnknownType = 5;

    /// <summary>The size of the dirty rectangle inside the surface.</summary>
    private const int InnerSize = 2;

    /// <summary>The resolution used for the image with a given resolution.</summary>
    private const double CustomDpi = 192;

    /// <summary>Runs the scenarios of the image.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> Run()
    {
        List<string> lines = [];
        var image = new D3DImage();
        lines.Add(Describe("new", image));
        lines.Add(Describe("dpi", new(CustomDpi, CustomDpi)));
        Check("unlock unlocked", image, static i => i.Unlock(), lines);
        Check("dirty unlocked", image, static i => i.AddDirtyRect(new(0, 0, 1, 1)), lines);
        Check("buffer unlocked", image, static i => i.SetBackBuffer(D3DResourceType.IDirect3DSurface9, 0), lines);
        Check("bad type", image, static i => i.SetBackBuffer((D3DResourceType)UnknownType, 0), lines);
        image.Lock();
        image.Lock();
        image.Unlock();
        image.Unlock();
        Check("unlock twice", image, static i => i.Unlock(), lines);
        lines.Add($"trylock: {image.TryLock(new(TimeSpan.FromMilliseconds(TryLockMilliseconds)))}");
        image.Unlock();
        Check("dirty without buffer", image, static i => i.AddDirtyRect(new(0, 0, 1, 1)), lines);
        Check("dirty negative", image, static i => i.AddDirtyRect(new(-1, 0, 1, 1)), lines);
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, 0);
        image.Unlock();
        lines.Add(Describe("cleared", image));
        Device(lines);
        return lines;
    }

    /// <summary>Runs the scenarios that need a device.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void Device(List<string> lines)
    {
        nint factory = 0;
        if (NativeMethods.Direct3DCreate9Ex(SdkVersion, &factory) < 0)
        {
            lines.Add("device: unavailable");
            return;
        }

        nint device = 0;
        byte* parameters = stackalloc byte[ParameterBytes];
        new Span<byte>(parameters, ParameterBytes).Clear();
        *(uint*)(parameters + WidthOffset) = 1;
        *(uint*)(parameters + HeightOffset) = 1;
        *(uint*)(parameters + CountOffset) = 1;
        *(uint*)(parameters + SwapOffset) = 1;
        *(nint*)(parameters + WindowOffset) = NativeMethods.GetDesktopWindow();
        *(int*)(parameters + WindowedOffset) = 1;
        var createDevice = (delegate* unmanaged[MemberFunction]<nint, uint, uint, nint, uint, byte*, nint, nint*, int>)Method(factory, CreateDeviceExSlot);
        var hr = createDevice(factory, 0, 1, NativeMethods.GetDesktopWindow(), Behavior, parameters, 0, &device);
        lines.Add($"device: {hr >= 0}");
        if (hr >= 0)
        {
            Surfaces(device, lines);
            Release(device);
        }

        Release(factory);
    }

    /// <summary>Attaches surfaces of several formats to an image.</summary>
    /// <param name="device">The device.</param>
    /// <param name="lines">Receives the observations.</param>
    private static void Surfaces(nint device, List<string> lines)
    {
        var image = new D3DImage();
        var changes = 0;
        image.IsFrontBufferAvailableChanged += (_, _) => changes++;
        foreach (var (name, format) in new (string Name, uint Format)[] { ("a8r8g8b8", A8R8G8B8), ("x8r8g8b8", X8R8G8B8), ("r5g6b5", R5G6B5) })
        {
            var surface = Create(device, format);
            image.Lock();
            try
            {
                image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, surface);
                image.AddDirtyRect(new(0, 0, SurfaceWidth, SurfaceHeight));
                lines.Add(Describe($"surface {name}", image));
            }
            catch (Exception exception)
            {
                lines.Add($"surface {name}: {exception.GetType().Name}");
            }
            finally
            {
                image.Unlock();
            }

            Release(surface);
        }

        var best = Create(device, A8R8G8B8);
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, best);
        Check("dirty outside", image, static i => i.AddDirtyRect(new(0, 0, SurfaceWidth + 1, SurfaceHeight)), lines);
        Check("dirty empty", image, static i => i.AddDirtyRect(new(0, 0, 0, 0)), lines);
        Check("dirty negative size", image, static i => i.AddDirtyRect(new(0, 0, -1, 1)), lines);
        image.AddDirtyRect(new(1, 1, InnerSize, InnerSize));
        image.Unlock();
        lines.Add(Describe("dirty", image));
        var clone = image.Clone();
        lines.Add(Describe(nameof(clone), clone));
        Check("freeze", image, static i => i.Freeze(), lines);
        lines.Add($"front changes: {changes}");
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, 0);
        image.Unlock();
        lines.Add(Describe("released", image));
        Release(best);
    }

    /// <summary>Creates a render target of a device.</summary>
    /// <param name="device">The device.</param>
    /// <param name="format">The format.</param>
    /// <returns>The surface.</returns>
    private static nint Create(nint device, uint format)
    {
        nint surface = 0;
        var create = (delegate* unmanaged[MemberFunction]<nint, uint, uint, uint, uint, uint, int, nint*, nint, int>)Method(device, CreateRenderTargetSlot);
        return create(device, SurfaceWidth, SurfaceHeight, format, 0, 0, 0, &surface, 0) >= 0 ? surface : 0;
    }

    /// <summary>Describes an image.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="image">The image.</param>
    /// <returns>The line.</returns>
    private static string Describe(string name, D3DImage image) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{name}: {image.PixelWidth}x{image.PixelHeight} size={image.Width}x{image.Height} front={image.IsFrontBufferAvailable} frozen={image.IsFrozen} metadata={image.Metadata is null}");

    /// <summary>Runs an action and records whether and how it throws.</summary>
    /// <typeparam name="T">The type of the argument.</typeparam>
    /// <param name="name">The name of the observation.</param>
    /// <param name="argument">The argument of the action.</param>
    /// <param name="action">The action.</param>
    /// <param name="lines">Receives the observation.</param>
    private static void Check<T>(string name, T argument, Action<T> action, List<string> lines)
    {
        try
        {
            action(argument);
            lines.Add($"{name}: no exception");
        }
        catch (Exception exception)
        {
            lines.Add($"{name}: {exception.GetType().Name}");
        }
    }

    /// <summary>Reads a slot of the function table of a COM object.</summary>
    /// <param name="instance">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>The address of the method.</returns>
    private static void* Method(nint instance, int slot) => (*(void***)instance)[slot];

    /// <summary>Releases a COM object, or does nothing for none.</summary>
    /// <param name="instance">The interface pointer, or zero.</param>
    private static void Release(nint instance)
    {
        if (instance != 0)
        {
            _ = ((delegate* unmanaged[MemberFunction]<nint, uint>)Method(instance, ReleaseSlot))(instance);
        }
    }

    /// <summary>The functions of Windows that the scenarios call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates the Direct3D 9Ex factory.</summary>
        /// <param name="version">The version of the runtime.</param>
        /// <param name="factory">Receives the factory.</param>
        /// <returns>The result.</returns>
        [LibraryImport("d3d9.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int Direct3DCreate9Ex(uint version, nint* factory);

        /// <summary>Gets the window of the desktop.</summary>
        /// <returns>The window.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetDesktopWindow();
    }
}

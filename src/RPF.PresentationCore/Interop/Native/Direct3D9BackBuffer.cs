// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;

namespace RPF.Presentation.Native;

/// <summary>Reads an IDirect3DSurface9 by calling the methods of its COM interfaces through their virtual method tables, which needs no marshalling and no reflection.</summary>
/// <remarks>
/// The surface and its device are kept with AddRef. A rectangle is copied to a surface in system memory with GetRenderTargetData and read with LockRect;
/// a surface that cannot be copied that way is locked directly. The native structures are read from byte buffers at their documented offsets.
/// </remarks>
[SupportedOSPlatform("windows")]
internal sealed unsafe class Direct3D9BackBuffer : ID3DBackBuffer
{
    /// <summary>The slot of IUnknown::AddRef.</summary>
    private const int AddRefSlot = 1;

    /// <summary>The slot of IUnknown::Release.</summary>
    private const int ReleaseSlot = 2;

    /// <summary>The slot of IDirect3DResource9::GetDevice.</summary>
    private const int GetDeviceSlot = 3;

    /// <summary>The slot of IDirect3DSurface9::GetDesc.</summary>
    private const int GetDescSlot = 12;

    /// <summary>The slot of IDirect3DSurface9::LockRect.</summary>
    private const int LockRectSlot = 13;

    /// <summary>The slot of IDirect3DSurface9::UnlockRect.</summary>
    private const int UnlockRectSlot = 14;

    /// <summary>The slot of IDirect3DDevice9::TestCooperativeLevel.</summary>
    private const int TestCooperativeLevelSlot = 3;

    /// <summary>The slot of IDirect3DDevice9::GetRenderTargetData.</summary>
    private const int GetRenderTargetDataSlot = 32;

    /// <summary>The slot of IDirect3DDevice9::CreateOffscreenPlainSurface.</summary>
    private const int CreateOffscreenPlainSurfaceSlot = 36;

    /// <summary>The D3DPOOL_SYSTEMMEM pool.</summary>
    private const uint PoolSystemMemory = 2;

    /// <summary>The D3DLOCK_READONLY flag.</summary>
    private const uint LockReadOnly = 0x10;

    /// <summary>The size in bytes of a D3DSURFACE_DESC.</summary>
    private const int DescriptionSize = 32;

    /// <summary>The offset of the width in a D3DSURFACE_DESC.</summary>
    private const int DescriptionWidthOffset = 24;

    /// <summary>The offset of the height in a D3DSURFACE_DESC.</summary>
    private const int DescriptionHeightOffset = 28;

    /// <summary>The size in bytes of a D3DLOCKED_RECT on a 64 bit process, which has the larger size.</summary>
    private const int LockedRectSize = 16;

    /// <summary>The number of integers in a RECT.</summary>
    private const int RectLength = 4;

    /// <summary>The index of the top edge in a RECT.</summary>
    private const int TopIndex = 1;

    /// <summary>The index of the right edge in a RECT.</summary>
    private const int RightIndex = 2;

    /// <summary>The index of the bottom edge in a RECT.</summary>
    private const int BottomIndex = 3;

    /// <summary>The surface that the image shows.</summary>
    private nint _surface;

    /// <summary>The device of the surface.</summary>
    private nint _device;

    /// <summary>The surface in system memory that receives a copy, or zero.</summary>
    private nint _staging;

    /// <summary>The D3DFORMAT of the surface.</summary>
    private uint _format;

    /// <summary>Initializes a new instance of the <see cref="Direct3D9BackBuffer"/> class.</summary>
    private Direct3D9BackBuffer()
    {
    }

    /// <summary>Finalizes an instance of the <see cref="Direct3D9BackBuffer"/> class, which releases the references when the owner did not.</summary>
    ~Direct3D9BackBuffer() => ReleaseAll();

    /// <inheritdoc />
    public int Width { get; private set; }

    /// <inheritdoc />
    public int Height { get; private set; }

    /// <inheritdoc />
    public bool HasAlpha => D3DPixelConverter.HasAlpha(_format);

    /// <inheritdoc />
    public bool IsDeviceAvailable => _device != 0 && TestCooperativeLevel(_device) >= 0;

    /// <inheritdoc />
    public bool TryRead(Int32Rect rect, byte[] bgra)
    {
        if (_surface == 0 || !rect.HasArea)
        {
            return false;
        }

        var source = _surface;
        if (_staging != 0 && GetRenderTargetData(_device, _surface, _staging) >= 0)
        {
            source = _staging;
        }

        Span<int> bounds = stackalloc int[RectLength];
        bounds[0] = rect.X;
        bounds[TopIndex] = rect.Y;
        bounds[RightIndex] = rect.X + rect.Width;
        bounds[BottomIndex] = rect.Y + rect.Height;
        Span<byte> locked = stackalloc byte[LockedRectSize];
        locked.Clear();
        int result;
        fixed (int* boundsPointer = bounds)
        fixed (byte* lockedPointer = locked)
        {
            result = LockRect(source, lockedPointer, boundsPointer, LockReadOnly);
        }

        if (result < 0)
        {
            return false;
        }

        try
        {
            CopyLocked(locked, rect, bgra);
            return true;
        }
        finally
        {
            _ = UnlockRect(source);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        ReleaseAll();
        GC.SuppressFinalize(this);
    }

    /// <summary>Opens a surface and keeps a reference to it and to its device.</summary>
    /// <param name="surface">The address of the IDirect3DSurface9 interface.</param>
    /// <returns>The opened surface.</returns>
    /// <exception cref="ArgumentException">The pointer is not a surface of a supported format.</exception>
    internal static Direct3D9BackBuffer Open(IntPtr surface)
    {
        Direct3D9BackBuffer result = new();
        _ = AddRef(surface);
        result._surface = surface;
        try
        {
            result.Initialize();
            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    /// <summary>Gets the address of a method in the table of a COM object.</summary>
    /// <param name="instance">The COM object.</param>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The address of the method.</returns>
    private static nint Method(nint instance, int slot) => (*(nint**)instance)[slot];

    /// <summary>Adds a reference to a COM object.</summary>
    /// <param name="instance">The COM object.</param>
    /// <returns>The new reference count.</returns>
    private static uint AddRef(nint instance) => ((delegate* unmanaged[Stdcall]<nint, uint>)Method(instance, AddRefSlot))(instance);

    /// <summary>Releases a reference to a COM object and clears the pointer.</summary>
    /// <param name="instance">The COM object, or zero.</param>
    private static void Release(ref nint instance)
    {
        var target = instance;
        instance = 0;
        if (target != 0)
        {
            _ = ((delegate* unmanaged[Stdcall]<nint, uint>)Method(target, ReleaseSlot))(target);
        }
    }

    /// <summary>Calls IDirect3DResource9::GetDevice.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="device">Receives the device with a reference.</param>
    /// <returns>The HRESULT.</returns>
    private static int GetDevice(nint surface, nint* device) => ((delegate* unmanaged[Stdcall]<nint, nint*, int>)Method(surface, GetDeviceSlot))(surface, device);

    /// <summary>Calls IDirect3DSurface9::GetDesc.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="description">Receives the D3DSURFACE_DESC.</param>
    /// <returns>The HRESULT.</returns>
    private static int GetDesc(nint surface, byte* description) =>
        ((delegate* unmanaged[Stdcall]<nint, byte*, int>)Method(surface, GetDescSlot))(surface, description);

    /// <summary>Calls IDirect3DSurface9::LockRect.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="locked">Receives the D3DLOCKED_RECT: the pitch and the address of the pixels.</param>
    /// <param name="bounds">The rectangle to lock, as four integers.</param>
    /// <param name="flags">The lock flags.</param>
    /// <returns>The HRESULT.</returns>
    private static int LockRect(nint surface, byte* locked, int* bounds, uint flags) =>
        ((delegate* unmanaged[Stdcall]<nint, byte*, int*, uint, int>)Method(surface, LockRectSlot))(surface, locked, bounds, flags);

    /// <summary>Calls IDirect3DSurface9::UnlockRect.</summary>
    /// <param name="surface">The surface.</param>
    /// <returns>The HRESULT.</returns>
    private static int UnlockRect(nint surface) => ((delegate* unmanaged[Stdcall]<nint, int>)Method(surface, UnlockRectSlot))(surface);

    /// <summary>Calls IDirect3DDevice9::TestCooperativeLevel.</summary>
    /// <param name="device">The device.</param>
    /// <returns>The HRESULT, which is negative once the device was lost.</returns>
    private static int TestCooperativeLevel(nint device) => ((delegate* unmanaged[Stdcall]<nint, int>)Method(device, TestCooperativeLevelSlot))(device);

    /// <summary>Calls IDirect3DDevice9::GetRenderTargetData.</summary>
    /// <param name="device">The device.</param>
    /// <param name="source">The render target.</param>
    /// <param name="destination">The surface in system memory.</param>
    /// <returns>The HRESULT.</returns>
    private static int GetRenderTargetData(nint device, nint source, nint destination) =>
        ((delegate* unmanaged[Stdcall]<nint, nint, nint, int>)Method(device, GetRenderTargetDataSlot))(device, source, destination);

    /// <summary>Calls IDirect3DDevice9::CreateOffscreenPlainSurface.</summary>
    /// <param name="device">The device.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="format">The D3DFORMAT value.</param>
    /// <param name="surface">Receives the new surface.</param>
    /// <returns>The HRESULT.</returns>
    private static int CreateOffscreenPlainSurface(nint device, uint width, uint height, uint format, nint* surface) =>
        ((delegate* unmanaged[Stdcall]<nint, uint, uint, uint, uint, nint*, nint, int>)Method(device, CreateOffscreenPlainSurfaceSlot))(device, width, height, format, PoolSystemMemory, surface, 0);

    /// <summary>Copies the rows of a locked rectangle to the pixels.</summary>
    /// <param name="locked">The D3DLOCKED_RECT that LockRect filled.</param>
    /// <param name="rect">The rectangle that was locked.</param>
    /// <param name="bgra">The pixels of the whole image.</param>
    private void CopyLocked(ReadOnlySpan<byte> locked, Int32Rect rect, byte[] bgra)
    {
        var pitch = BinaryPrimitives.ReadInt32LittleEndian(locked);

        // The pointer follows the pitch, aligned to the size of a pointer.
        var bits = MemoryMarshal.Read<nint>(locked[nint.Size..]);
        var length = ((rect.Height - 1) * pitch) + (rect.Width * D3DPixelConverter.BytesPerPixel);
        D3DPixelConverter.CopyRows(_format, new((void*)bits, length), pitch, rect, bgra, Width);
    }

    /// <summary>Releases the staging surface, the device and the surface.</summary>
    private void ReleaseAll()
    {
        Release(ref _staging);
        Release(ref _device);
        Release(ref _surface);
    }

    /// <summary>Reads the description of the surface, gets its device and makes the surface in system memory.</summary>
    private void Initialize()
    {
        Span<byte> description = stackalloc byte[DescriptionSize];
        description.Clear();
        int result;
        fixed (byte* pointer = description)
        {
            result = GetDesc(_surface, pointer);
        }

        var format = BinaryPrimitives.ReadUInt32LittleEndian(description);
        if (result < 0)
        {
            throw new ArgumentException("The back buffer must be an IDirect3DSurface9.", "backBuffer");
        }

        if (!D3DPixelConverter.IsSupported(format))
        {
            throw new NotSupportedException("The back buffer must be in the format A8R8G8B8, X8R8G8B8 or A2R10G10B10.");
        }

        _format = format;
        var width = BinaryPrimitives.ReadUInt32LittleEndian(description[DescriptionWidthOffset..]);
        var height = BinaryPrimitives.ReadUInt32LittleEndian(description[DescriptionHeightOffset..]);
        Width = (int)width;
        Height = (int)height;
        nint device;
        if (GetDevice(_surface, &device) < 0)
        {
            throw new ArgumentException("The device of the back buffer cannot be reached.", "backBuffer");
        }

        _device = device;
        nint staging;
        if (CreateOffscreenPlainSurface(_device, width, height, format, &staging) >= 0)
        {
            _staging = staging;
        }
    }
}

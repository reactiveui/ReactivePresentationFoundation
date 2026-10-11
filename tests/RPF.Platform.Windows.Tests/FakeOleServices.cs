// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Operating system services for the OLE drag and drop tests: global memory comes from the native heap, format ids from a table.</summary>
internal sealed unsafe class FakeOleServices : IOleServices
{
    /// <summary>The first id of a registered clipboard format.</summary>
    private const ushort FirstRegistered = 0xC000;

    /// <summary>The ANSI code page of the fake system, Western European.</summary>
    private const int WesternCodePage = 1252;

    /// <summary>The OEM code page of the fake system, United States.</summary>
    private const int UnitedStatesCodePage = 437;

    /// <summary>The sizes of the live blocks, by address.</summary>
    private readonly Dictionary<nint, nuint> _blocks = [];

    /// <summary>The registered formats by name.</summary>
    private readonly Dictionary<string, ushort> _ids = [];

    /// <summary>The next registered format id.</summary>
    private ushort _nextId = FirstRegistered;

    /// <inheritdoc/>
    public int AnsiCodePage => WesternCodePage;

    /// <inheritdoc/>
    public int OemCodePage => UnitedStatesCodePage;

    /// <summary>Gets or sets the number of client pixels that the client origin is right of the screen origin.</summary>
    internal int ClientOffsetX { get; set; }

    /// <summary>Gets or sets the number of client pixels that the client origin is below the screen origin.</summary>
    internal int ClientOffsetY { get; set; }

    /// <summary>Gets the number of global blocks that are allocated and not freed.</summary>
    internal int LiveBlocks => _blocks.Count;

    /// <inheritdoc/>
    public nint AllocateGlobal(nuint size)
    {
        var block = (nint)NativeMemory.AllocZeroed(size);
        _blocks[block] = size;
        return block;
    }

    /// <inheritdoc/>
    public nint LockGlobal(nint handle) => handle;

    /// <inheritdoc/>
    public void UnlockGlobal(nint handle)
    {
        // Memory from the native heap is always addressable.
    }

    /// <inheritdoc/>
    public nuint GlobalSize(nint handle) => _blocks[handle];

    /// <inheritdoc/>
    public void FreeGlobal(nint handle)
    {
        if (!_blocks.Remove(handle))
        {
            return;
        }

        NativeMemory.Free((void*)handle);
    }

    /// <inheritdoc/>
    public void ReleaseMedium(StgMedium* medium)
    {
        if (medium->Owner != 0)
        {
            return;
        }

        if (medium->Medium == OleConstants.MediumStream)
        {
            _ = ComClient.Release(medium->Handle);
            return;
        }

        if (medium->Medium is OleConstants.MediumGlobal or OleConstants.MediumEnhancedMetafile or OleConstants.MediumMetafilePicture)
        {
            FreeGlobal(medium->Handle);
        }
    }

    /// <inheritdoc/>
    public ushort RegisterFormat(string name)
    {
        ref var id = ref CollectionsMarshal.GetValueRefOrAddDefault(_ids, name, out var exists);
        if (!exists)
        {
            id = _nextId;
            _nextId++;
        }

        return id;
    }

    /// <inheritdoc/>
    public string? FormatName(ushort format)
    {
        foreach (var pair in _ids)
        {
            if (pair.Value == format)
            {
                return pair.Key;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    public PointL ScreenToClient(nint window, PointL point) => new() { X = point.X - ClientOffsetX, Y = point.Y - ClientOffsetY };

    /// <inheritdoc/>
    public nint CreateEnhancedMetafile(byte[] bits) => Store(bits);

    /// <inheritdoc/>
    public byte[]? ReadEnhancedMetafile(nint metafile) => new ReadOnlySpan<byte>((void*)metafile, (int)GlobalSize(metafile)).ToArray();

    /// <inheritdoc/>
    public nint CreateMetafilePicture(in MetafilePicture picture) => Store(picture.Pack());

    /// <inheritdoc/>
    public MetafilePicture? ReadMetafilePicture(nint memory) => MetafilePicture.Unpack(new((void*)memory, (int)GlobalSize(memory)));

    /// <inheritdoc/>
    public byte[]? ReadBitmap(nint bitmap) => null;

    /// <summary>Puts bytes into new global memory.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns>The handle.</returns>
    internal nint Store(byte[] data)
    {
        var handle = AllocateGlobal((nuint)data.Length);
        data.CopyTo(new Span<byte>((void*)handle, data.Length));
        return handle;
    }

    /// <summary>Reads the bytes of global memory and frees it.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The bytes.</returns>
    internal byte[] Take(nint handle)
    {
        var bytes = new ReadOnlySpan<byte>((void*)handle, (int)GlobalSize(handle)).ToArray();
        FreeGlobal(handle);
        return bytes;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A read-only <c>IStream</c> over bytes, callable from native code: the <c>TYMED_ISTREAM</c> storage of the contents of dragged and copied files.</summary>
internal sealed unsafe class ManagedStream : IComTarget
{
    /// <summary>The slot of <c>ISequentialStream::Write</c>.</summary>
    private const int WriteSlot = 4;

    /// <summary>The slot of <c>IStream::Seek</c>.</summary>
    private const int SeekSlot = 5;

    /// <summary>The slot of <c>IStream::SetSize</c>.</summary>
    private const int SetSizeSlot = 6;

    /// <summary>The slot of <c>IStream::CopyTo</c>.</summary>
    private const int CopyToSlot = 7;

    /// <summary>The slot of <c>IStream::Commit</c>.</summary>
    private const int CommitSlot = 8;

    /// <summary>The slot of <c>IStream::Revert</c>.</summary>
    private const int RevertSlot = 9;

    /// <summary>The slot of <c>IStream::LockRegion</c>.</summary>
    private const int LockRegionSlot = 10;

    /// <summary>The slot of <c>IStream::UnlockRegion</c>.</summary>
    private const int UnlockRegionSlot = 11;

    /// <summary>The slot of <c>IStream::Stat</c>.</summary>
    private const int StatSlot = 12;

    /// <summary>The slot of <c>IStream::Clone</c>.</summary>
    private const int CloneSlot = 13;

    /// <summary>The number of slots of <c>IStream</c>.</summary>
    private const int Slots = 14;

    /// <summary>The <c>STREAM_SEEK_SET</c> origin.</summary>
    private const uint SeekSet = 0;

    /// <summary>The <c>STREAM_SEEK_CUR</c> origin.</summary>
    private const uint SeekCurrent = 1;

    /// <summary>The <c>STREAM_SEEK_END</c> origin.</summary>
    private const uint SeekEnd = 2;

    /// <summary>The <c>STGTY_STREAM</c> type of <c>STATSTG</c>.</summary>
    private const uint StreamType = 2;

    /// <summary>The size of the buffer that <c>CopyTo</c> copies through.</summary>
    private const int CopyChunk = 4096;

    /// <summary>The function table shared by every stream.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>The bytes of the stream.</summary>
    private readonly byte[] _data;

    /// <summary>The object that native code calls through, created when it is first needed.</summary>
    private ComCallable? _callable;

    /// <summary>The position of the next read.</summary>
    private long _position;

    /// <summary>Initializes a new instance of the <see cref="ManagedStream"/> class.</summary>
    /// <param name="data">The bytes of the stream.</param>
    /// <param name="position">The position of the first read.</param>
    internal ManagedStream(byte[] data, long position = 0)
    {
        _data = data;
        _position = position;
    }

    /// <summary>Gets the object that native code calls through; the first caller owns its first reference.</summary>
    internal ComCallable Callable => _callable ??= new(this, Vtable);

    /// <inheritdoc/>
    public bool Implements(in Guid iid) => iid == OleConstants.IUnknown || iid == OleConstants.IStream || iid == OleConstants.ISequentialStream;

    /// <summary>Reads bytes.</summary>
    /// <param name="buffer">Receives the bytes.</param>
    /// <param name="count">The size of the buffer.</param>
    /// <param name="read">Receives the number of bytes read, or null.</param>
    /// <returns><c>S_OK</c>, also at the end of the stream, where no bytes are read.</returns>
    internal int Read(byte* buffer, uint count, uint* read)
    {
        if (buffer is null)
        {
            return OleConstants.StorageInvalidPointer;
        }

        var available = Math.Max(_data.Length - _position, 0);
        var length = (int)Math.Min(count, available);
        _data.AsSpan((int)_position, length).CopyTo(new(buffer, length));
        _position += length;
        if (read is not null)
        {
            *read = (uint)length;
        }

        return OleConstants.Ok;
    }

    /// <summary>Moves the position.</summary>
    /// <param name="move">The distance.</param>
    /// <param name="origin">The <c>STREAM_SEEK_</c> origin.</param>
    /// <param name="position">Receives the new position, or null.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int Seek(long move, uint origin, ulong* position)
    {
        var baseline = origin switch
        {
            SeekSet => 0,
            SeekCurrent => _position,
            SeekEnd => _data.Length,
            _ => -1L,
        };
        if (baseline < 0)
        {
            return OleConstants.StorageInvalidFunction;
        }

        var target = baseline + move;
        if (target < 0)
        {
            return OleConstants.StorageInvalidFunction;
        }

        _position = target;
        if (position is not null)
        {
            *position = (ulong)target;
        }

        return OleConstants.Ok;
    }

    /// <summary>Copies bytes to another stream.</summary>
    /// <param name="destination">The <c>IStream</c> interface pointer of the destination.</param>
    /// <param name="count">The number of bytes to copy.</param>
    /// <param name="read">Receives the number of bytes read, or null.</param>
    /// <param name="written">Receives the number of bytes written, or null.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int CopyTo(nint destination, ulong count, ulong* read, ulong* written)
    {
        if (destination == 0)
        {
            return OleConstants.StorageInvalidPointer;
        }

        var buffer = stackalloc byte[CopyChunk];
        ulong totalRead = 0;
        ulong totalWritten = 0;
        var result = OleConstants.Ok;
        while (totalRead < count && _position < _data.Length)
        {
            uint chunkRead = 0;
            _ = Read(buffer, (uint)Math.Min(count - totalRead, CopyChunk), &chunkRead);
            totalRead += chunkRead;
            result = ComClient.Write(destination, buffer, chunkRead, out var chunkWritten);
            totalWritten += chunkWritten;
            if (OleConstants.Failed(result) || chunkWritten != chunkRead)
            {
                break;
            }
        }

        if (read is not null)
        {
            *read = totalRead;
        }

        if (written is not null)
        {
            *written = totalWritten;
        }

        return result;
    }

    /// <summary>Describes the stream.</summary>
    /// <param name="status">Receives the description.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int Stat(StreamStatus* status)
    {
        if (status is null)
        {
            return OleConstants.StorageInvalidPointer;
        }

        *status = new() { Type = StreamType, Size = (ulong)_data.Length };
        return OleConstants.Ok;
    }

    /// <summary>Creates a stream over the same bytes at the same position.</summary>
    /// <param name="clone">Receives the interface pointer of the new stream.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int Clone(nint* clone)
    {
        if (clone is null)
        {
            return OleConstants.StorageInvalidPointer;
        }

        *clone = new ManagedStream(_data, _position).Callable.Pointer;
        return OleConstants.Ok;
    }

    /// <summary>Builds the function table of <c>IStream</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        var table = ComCallable.NewVtable(Slots);
        table[ComClient.StreamReadSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, byte*, uint, uint*, int>)&ReadThunk;
        table[WriteSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, byte*, uint, uint*, int>)&WriteThunk;
        table[SeekSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, long, uint, ulong*, int>)&SeekThunk;
        table[SetSizeSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, ulong, int>)&SetSizeThunk;
        table[CopyToSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, ulong, ulong*, ulong*, int>)&CopyToThunk;
        table[CommitSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&CommitThunk;
        table[RevertSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&RevertThunk;
        table[LockRegionSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, ulong, ulong, uint, int>)&LockRegionThunk;
        table[UnlockRegionSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, ulong, ulong, uint, int>)&LockRegionThunk;
        table[StatSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, StreamStatus*, uint, int>)&StatThunk;
        table[CloneSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&CloneThunk;
        return table;
    }

    /// <summary>The <c>ISequentialStream::Read</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="buffer">Receives the bytes.</param>
    /// <param name="count">The size of the buffer.</param>
    /// <param name="read">Receives the number of bytes read.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ReadThunk(nint self, byte* buffer, uint count, uint* read)
    {
        try
        {
            return ComCallable.Resolve<ManagedStream>(self)?.Read(buffer, count, read) ?? OleConstants.StorageInvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ISequentialStream::Write</c> call; the stream is read-only.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="buffer">The bytes.</param>
    /// <param name="count">The number of bytes.</param>
    /// <param name="written">Receives the number of bytes written.</param>
    /// <returns><c>STG_E_ACCESSDENIED</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int WriteThunk(nint self, byte* buffer, uint count, uint* written)
    {
        if (written is not null)
        {
            *written = 0;
        }

        return OleConstants.StorageAccessDenied;
    }

    /// <summary>The <c>IStream::Seek</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="move">The distance.</param>
    /// <param name="origin">The origin.</param>
    /// <param name="position">Receives the new position.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SeekThunk(nint self, long move, uint origin, ulong* position)
    {
        try
        {
            return ComCallable.Resolve<ManagedStream>(self)?.Seek(move, origin, position) ?? OleConstants.StorageInvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IStream::SetSize</c> call; the stream is read-only.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="size">The new size.</param>
    /// <returns><c>STG_E_ACCESSDENIED</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetSizeThunk(nint self, ulong size) => OleConstants.StorageAccessDenied;

    /// <summary>The <c>IStream::CopyTo</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="destination">The destination stream.</param>
    /// <param name="count">The number of bytes.</param>
    /// <param name="read">Receives the number of bytes read.</param>
    /// <param name="written">Receives the number of bytes written.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int CopyToThunk(nint self, nint destination, ulong count, ulong* read, ulong* written)
    {
        try
        {
            return ComCallable.Resolve<ManagedStream>(self)?.CopyTo(destination, count, read, written) ?? OleConstants.StorageInvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IStream::Commit</c> call, which has nothing to commit.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="flags">The commit flags.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int CommitThunk(nint self, uint flags) => OleConstants.Ok;

    /// <summary>The <c>IStream::Revert</c> call, which has nothing to revert.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RevertThunk(nint self) => OleConstants.Ok;

    /// <summary>The <c>IStream::LockRegion</c> and <c>UnlockRegion</c> calls, which this stream does not support.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="offset">The start of the region.</param>
    /// <param name="length">The length of the region.</param>
    /// <param name="type">The kind of lock.</param>
    /// <returns><c>STG_E_INVALIDFUNCTION</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int LockRegionThunk(nint self, ulong offset, ulong length, uint type) => OleConstants.StorageInvalidFunction;

    /// <summary>The <c>IStream::Stat</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="status">Receives the description.</param>
    /// <param name="flags">The <c>STATFLAG_</c> value; the name is never returned.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int StatThunk(nint self, StreamStatus* status, uint flags)
    {
        try
        {
            return ComCallable.Resolve<ManagedStream>(self)?.Stat(status) ?? OleConstants.StorageInvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IStream::Clone</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="clone">Receives the new stream.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int CloneThunk(nint self, nint* clone)
    {
        try
        {
            return ComCallable.Resolve<ManagedStream>(self)?.Clone(clone) ?? OleConstants.StorageInvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }
}

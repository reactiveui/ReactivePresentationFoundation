// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>An <c>IEnumFORMATETC</c> over a fixed list of formats, callable from native code.</summary>
internal sealed unsafe class FormatEnumerator : IComTarget
{
    /// <summary>The function table shared by every enumerator.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>The formats, which never change after the enumerator is created.</summary>
    private readonly FormatEtc[] _formats;

    /// <summary>The index of the next format to return.</summary>
    private int _next;

    /// <summary>The object that native code calls through, created when it is first needed.</summary>
    private ComCallable? _callable;

    /// <summary>Initializes a new instance of the <see cref="FormatEnumerator"/> class.</summary>
    /// <param name="formats">The formats to return.</param>
    /// <param name="next">The index of the first format to return.</param>
    internal FormatEnumerator(FormatEtc[] formats, int next)
    {
        _formats = formats;
        _next = next;
    }

    /// <summary>Gets the object that native code calls through; the first caller owns its first reference.</summary>
    internal ComCallable Callable => _callable ??= new(this, Vtable);

    /// <inheritdoc/>
    public bool Implements(in Guid iid) => iid == OleConstants.IUnknown || iid == OleConstants.IEnumFormatEtc;

    /// <summary>Returns the next formats.</summary>
    /// <param name="count">The number of formats asked for.</param>
    /// <param name="formats">Receives the formats.</param>
    /// <param name="fetched">Receives the number of formats written, or null.</param>
    /// <returns><c>S_OK</c> when <paramref name="count"/> formats were returned, otherwise <c>S_FALSE</c>.</returns>
    internal int Next(uint count, FormatEtc* formats, uint* fetched)
    {
        var written = 0;
        while (written < count && _next < _formats.Length)
        {
            formats[written] = _formats[_next];
            written++;
            _next++;
        }

        if (fetched is not null)
        {
            *fetched = (uint)written;
        }

        return written == count ? OleConstants.Ok : OleConstants.False;
    }

    /// <summary>Skips formats.</summary>
    /// <param name="count">The number of formats to skip.</param>
    /// <returns><c>S_OK</c> when they were all skipped, otherwise <c>S_FALSE</c>.</returns>
    internal int Skip(uint count)
    {
        var available = _formats.Length - _next;
        if (count > available)
        {
            _next = _formats.Length;
            return OleConstants.False;
        }

        _next += (int)count;
        return OleConstants.Ok;
    }

    /// <summary>Starts again at the first format.</summary>
    /// <returns><c>S_OK</c>.</returns>
    internal int Reset()
    {
        _next = 0;
        return OleConstants.Ok;
    }

    /// <summary>Creates an enumerator at the same position.</summary>
    /// <returns>The copy, which holds one reference for its caller.</returns>
    internal FormatEnumerator Clone() => new(_formats, _next);

    /// <summary>Builds the function table.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        var table = ComCallable.NewVtable(ComClient.EnumSlots);
        table[ComClient.EnumNextSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, FormatEtc*, uint*, int>)&NextThunk;
        table[ComClient.EnumSkipSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&SkipThunk;
        table[ComClient.EnumResetSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ResetThunk;
        table[ComClient.EnumCloneSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&CloneThunk;
        return table;
    }

    /// <summary>The <c>IEnumFORMATETC::Next</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="count">The number of formats asked for.</param>
    /// <param name="formats">Receives the formats.</param>
    /// <param name="fetched">Receives the number written.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int NextThunk(nint self, uint count, FormatEtc* formats, uint* fetched)
    {
        try
        {
            var target = ComCallable.Resolve<FormatEnumerator>(self);
            return target is null || formats is null ? OleConstants.InvalidPointer : target.Next(count, formats, fetched);
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IEnumFORMATETC::Skip</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="count">The number of formats to skip.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SkipThunk(nint self, uint count)
    {
        try
        {
            return ComCallable.Resolve<FormatEnumerator>(self)?.Skip(count) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IEnumFORMATETC::Reset</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ResetThunk(nint self)
    {
        try
        {
            return ComCallable.Resolve<FormatEnumerator>(self)?.Reset() ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IEnumFORMATETC::Clone</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the new enumerator.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int CloneThunk(nint self, nint* result)
    {
        try
        {
            var target = ComCallable.Resolve<FormatEnumerator>(self);
            if (target is null || result is null)
            {
                return OleConstants.InvalidPointer;
            }

            *result = target.Clone().Callable.Pointer;
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }
}

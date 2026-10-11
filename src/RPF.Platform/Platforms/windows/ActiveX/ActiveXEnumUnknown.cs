// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/EnumUnknown.cs.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>An <c>IEnumUnknown</c> over a fixed list of objects, callable from native code.</summary>
internal sealed unsafe class ActiveXEnumUnknown : IComTarget
{
    /// <summary>The slot of <c>IEnumUnknown::Next</c>.</summary>
    private const int NextSlot = 3;

    /// <summary>The slot of <c>IEnumUnknown::Skip</c>.</summary>
    private const int SkipSlot = 4;

    /// <summary>The slot of <c>IEnumUnknown::Reset</c>.</summary>
    private const int ResetSlot = 5;

    /// <summary>The slot of <c>IEnumUnknown::Clone</c>.</summary>
    private const int CloneSlot = 6;

    /// <summary>The function table shared by every enumerator.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>The objects, each with a reference that this enumerator owns.</summary>
    private readonly nint[] _items;

    /// <summary>The index of the next object.</summary>
    private int _location;

    /// <summary>Initializes a new instance of the <see cref="ActiveXEnumUnknown"/> class.</summary>
    /// <param name="items">The objects, which the enumerator references.</param>
    /// <param name="location">The index of the next object.</param>
    private ActiveXEnumUnknown(nint[] items, int location)
    {
        _items = items;
        _location = location;
        for (var i = 0; i < items.Length; i++)
        {
            _ = ComClient.AddRef(items[i]);
        }
    }

    /// <inheritdoc/>
    public bool Implements(in Guid iid) => iid == OleConstants.IUnknown || iid == ActiveXOle.IEnumUnknown;

    /// <summary>Creates an enumerator and returns its interface pointer.</summary>
    /// <param name="items">The objects; the enumerator takes a reference to each.</param>
    /// <returns>The <c>IEnumUnknown</c> interface pointer, with one reference for the caller.</returns>
    internal static nint Create(nint[] items) => Wrap(new(items, 0));

    /// <summary>Copies the next objects.</summary>
    /// <param name="count">The number of objects asked for.</param>
    /// <param name="objects">Receives the objects, each with a reference for the caller.</param>
    /// <param name="fetched">Receives the number of objects copied, or is null.</param>
    /// <returns><c>S_OK</c> when all were copied, <c>S_FALSE</c> otherwise.</returns>
    internal int Next(uint count, nint* objects, uint* fetched)
    {
        if (fetched is not null)
        {
            *fetched = 0;
        }

        uint copied = 0;
        while (_location < _items.Length && copied < count)
        {
            _ = ComClient.AddRef(_items[_location]);
            objects[copied] = _items[_location];
            copied++;
            _location++;
        }

        if (fetched is not null)
        {
            *fetched = copied;
        }

        return copied == count ? OleConstants.Ok : OleConstants.False;
    }

    /// <summary>Skips objects.</summary>
    /// <param name="count">The number of objects to skip.</param>
    /// <returns><c>S_FALSE</c> when the end was passed.</returns>
    internal int Skip(uint count)
    {
        _location = (int)Math.Min((long)_location + count, int.MaxValue);
        return _location >= _items.Length ? OleConstants.False : OleConstants.Ok;
    }

    /// <summary>Starts again at the first object.</summary>
    internal void Reset() => _location = 0;

    /// <summary>Creates an enumerator at the same place.</summary>
    /// <returns>The <c>IEnumUnknown</c> interface pointer, with one reference for the caller.</returns>
    internal nint Clone() => Wrap(new(_items, _location));

    /// <summary>Gives a new enumerator its interface and ties the references to its life.</summary>
    /// <param name="enumerator">The enumerator.</param>
    /// <returns>The interface pointer.</returns>
    private static nint Wrap(ActiveXEnumUnknown enumerator)
    {
        ComCallable callable = new(enumerator, Vtable)
        {
            Destroyed = enumerator.ReleaseItems,
        };
        return callable.Pointer;
    }

    /// <summary>Builds the function table of <c>IEnumUnknown</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        var table = ComCallable.NewVtable(ActiveXOle.EnumUnknownSlots);
        table[NextSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, uint*, int>)&NextThunk;
        table[SkipSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&SkipThunk;
        table[ResetSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ResetThunk;
        table[CloneSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&CloneThunk;
        return table;
    }

    /// <summary>The <c>IEnumUnknown::Next</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="count">The number of objects asked for.</param>
    /// <param name="objects">Receives the objects.</param>
    /// <param name="fetched">Receives the number of objects copied.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int NextThunk(nint self, uint count, nint* objects, uint* fetched)
    {
        try
        {
            return objects is null ? OleConstants.InvalidPointer : ComCallable.Resolve<ActiveXEnumUnknown>(self)?.Next(count, objects, fetched) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IEnumUnknown::Skip</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="count">The number of objects to skip.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SkipThunk(nint self, uint count)
    {
        try
        {
            return ComCallable.Resolve<ActiveXEnumUnknown>(self)?.Skip(count) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IEnumUnknown::Reset</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ResetThunk(nint self)
    {
        try
        {
            ComCallable.Resolve<ActiveXEnumUnknown>(self)?.Reset();
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IEnumUnknown::Clone</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="clone">Receives the new enumerator.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int CloneThunk(nint self, nint* clone)
    {
        try
        {
            if (clone is null)
            {
                return OleConstants.InvalidPointer;
            }

            var target = ComCallable.Resolve<ActiveXEnumUnknown>(self);
            *clone = target is null ? 0 : target.Clone();
            return target is null ? OleConstants.InvalidPointer : OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>Releases the objects of the enumerator.</summary>
    private void ReleaseItems()
    {
        for (var i = 0; i < _items.Length; i++)
        {
            _ = ComClient.Release(_items[i]);
        }
    }
}

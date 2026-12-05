// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A managed object that native code calls through the interface pointers of one or more interfaces.</summary>
/// <remarks>All of them share one reference count, and the native blocks live while references are held.</remarks>
internal sealed unsafe class UiaComObject
{
    /// <summary>The number of pointers in the native block of an interface: the function table and the handle.</summary>
    private const int BlockPointers = 2;

    /// <summary>The index of the object handle in a native block.</summary>
    private const int HandleIndex = 1;

    /// <summary>Serializes the changes of the reference count and of the native blocks.</summary>
    private readonly Lock _gate = new();

    /// <summary>The object that answers the calls.</summary>
    private readonly IUiaTarget _target;

    /// <summary>The interfaces that the object implements; the first one answers <c>IUnknown</c>.</summary>
    private readonly (Guid Iid, nint Vtable)[] _interfaces;

    /// <summary>The native blocks, one per interface, while references are held.</summary>
    private readonly nint[] _blocks;

    /// <summary>The handle that keeps this object alive while native code holds references.</summary>
    private GCHandle _handle;

    /// <summary>The number of references that native code holds.</summary>
    private int _references;

    /// <summary>Initializes a new instance of the <see cref="UiaComObject"/> class with one interface.</summary>
    /// <param name="target">The object that answers the calls.</param>
    /// <param name="iid">The interface id.</param>
    /// <param name="vtable">The function table of the interface.</param>
    internal UiaComObject(IUiaTarget target, in Guid iid, nint* vtable)
        : this(target, [(iid, (nint)vtable)])
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UiaComObject"/> class.</summary>
    /// <param name="target">The object that answers the calls.</param>
    /// <param name="interfaces">The interfaces, the first of which answers <c>IUnknown</c>.</param>
    internal UiaComObject(IUiaTarget target, (Guid Iid, nint Vtable)[] interfaces)
    {
        _target = target;
        _interfaces = interfaces;
        _blocks = new nint[interfaces.Length];
    }

    /// <summary>Gets the object that answers the calls.</summary>
    internal IUiaTarget Target => _target;

    /// <summary>Gets the number of references that native code holds.</summary>
    internal int References
    {
        get
        {
            lock (_gate)
            {
                return _references;
            }
        }
    }

    /// <summary>Creates a function table with the slots of <c>IUnknown</c> filled in.</summary>
    /// <param name="slots">The total number of slots of the interface.</param>
    /// <returns>The table, which is never freed.</returns>
    internal static nint* NewVtable(int slots)
    {
        var table = (nint*)NativeMemory.AllocZeroed((nuint)(slots * sizeof(nint)));
        table[ComCallable.QueryInterfaceSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&QueryInterface;
        table[ComCallable.AddRefSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&AddRefThunk;
        table[ComCallable.ReleaseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&ReleaseThunk;
        return table;
    }

    /// <summary>Finds the object behind an interface pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The object, or null when the pointer is null.</returns>
    internal static UiaComObject? From(nint self) =>
        self == 0 ? null : GCHandle.FromIntPtr(((nint*)self)[HandleIndex]).Target as UiaComObject;

    /// <summary>Tells whether an interface pointer belongs to an object of this class, as opposed to a native object of another component.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns><see langword="true"/> when the function table of the interface is one of ours: every table shares the <c>QueryInterface</c> thunk of this class.</returns>
    internal static bool IsOwned(nint self) =>
        self != 0 && (*(nint**)self)[ComCallable.QueryInterfaceSlot] == (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&QueryInterface;

    /// <summary>Finds the typed target behind an interface pointer.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The target, or null.</returns>
    internal static T? Resolve<T>(nint self)
        where T : class => From(self)?._target as T;

    /// <summary>Gets the interface pointer of an interface and adds a reference for the caller.</summary>
    /// <param name="iid">The interface id, or <c>IUnknown</c> for the identity of the object.</param>
    /// <returns>The interface pointer, which the caller releases, or zero when the object does not implement the interface.</returns>
    internal nint Acquire(in Guid iid)
    {
        lock (_gate)
        {
            var index = IndexOf(iid);
            if (index < 0)
            {
                return 0;
            }

            if (_references == 0)
            {
                Allocate();
            }

            _references++;
            return _blocks[index];
        }
    }

    /// <summary>Adds a reference.</summary>
    /// <returns>The new count.</returns>
    internal int AddRef()
    {
        lock (_gate)
        {
            _references++;
            return _references;
        }
    }

    /// <summary>Releases a reference and frees the native blocks with the last one.</summary>
    /// <returns>The new count.</returns>
    internal int Release()
    {
        lock (_gate)
        {
            if (_references == 0)
            {
                return 0;
            }

            _references--;
            if (_references == 0)
            {
                Free();
            }

            return _references;
        }
    }

    /// <summary>The <c>IUnknown::QueryInterface</c> call of every interface.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="iid">The requested interface id.</param>
    /// <param name="result">Receives the interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int QueryInterface(nint self, Guid* iid, nint* result)
    {
        if (result is null)
        {
            return OleConstants.InvalidPointer;
        }

        *result = 0;
        try
        {
            var owner = From(self);
            if (iid is null || owner is null)
            {
                return OleConstants.InvalidPointer;
            }

            *result = owner.Acquire(*iid);
            return *result == 0 ? OleConstants.NoInterface : OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IUnknown::AddRef</c> call of every interface.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The new count.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint AddRefThunk(nint self)
    {
        try
        {
            return (uint)(From(self)?.AddRef() ?? 0);
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return 0;
        }
    }

    /// <summary>The <c>IUnknown::Release</c> call of every interface.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The new count.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint ReleaseThunk(nint self)
    {
        try
        {
            return (uint)(From(self)?.Release() ?? 0);
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return 0;
        }
    }

    /// <summary>Finds an interface.</summary>
    /// <param name="iid">The interface id.</param>
    /// <returns>The index of the interface, or minus one.</returns>
    private int IndexOf(in Guid iid)
    {
        if (iid == OleConstants.IUnknown)
        {
            return 0;
        }

        for (var index = 0; index < _interfaces.Length; index++)
        {
            if (_interfaces[index].Iid == iid)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Creates the native blocks and the handle that they point to.</summary>
    private void Allocate()
    {
        _handle = GCHandle.Alloc(this);
        for (var index = 0; index < _interfaces.Length; index++)
        {
            var block = (nint*)NativeMemory.Alloc((nuint)(BlockPointers * sizeof(nint)));
            block[0] = _interfaces[index].Vtable;
            block[HandleIndex] = GCHandle.ToIntPtr(_handle);
            _blocks[index] = (nint)block;
        }
    }

    /// <summary>Frees the native blocks and the handle.</summary>
    private void Free()
    {
        for (var index = 0; index < _blocks.Length; index++)
        {
            NativeMemory.Free((void*)_blocks[index]);
            _blocks[index] = 0;
        }

        _handle.Free();
    }
}

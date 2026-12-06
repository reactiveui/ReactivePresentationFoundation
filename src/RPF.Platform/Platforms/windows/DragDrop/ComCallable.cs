// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A managed object that native code calls through an interface pointer: a block that holds the address of a function table and a handle to this object, with a reference count.</summary>
internal sealed unsafe class ComCallable
{
    /// <summary>The slot of <c>QueryInterface</c> in every interface.</summary>
    internal const int QueryInterfaceSlot = 0;

    /// <summary>The slot of <c>AddRef</c> in every interface.</summary>
    internal const int AddRefSlot = 1;

    /// <summary>The slot of <c>Release</c> in every interface.</summary>
    internal const int ReleaseSlot = 2;

    /// <summary>The number of slots of <c>IUnknown</c>.</summary>
    internal const int UnknownSlots = 3;

    /// <summary>The number of pointers in the native block: the function table and the handle.</summary>
    private const int BlockPointers = 2;

    /// <summary>The index of the object handle in the native block.</summary>
    private const int HandleIndex = 1;

    /// <summary>The native block the interface pointer addresses.</summary>
    private readonly nint* _block;

    /// <summary>The object that answers the calls.</summary>
    private readonly IComTarget _target;

    /// <summary>The callable whose reference count this one shares, or null when it counts its own references.</summary>
    private readonly ComCallable? _owner;

    /// <summary>The handle that keeps this object alive while native code holds references.</summary>
    private GCHandle _handle;

    /// <summary>The number of references.</summary>
    private int _references = 1;

    /// <summary>Initializes a new instance of the <see cref="ComCallable"/> class with one reference, which the creator owns.</summary>
    /// <param name="target">The object that answers the calls.</param>
    /// <param name="vtable">The function table of the interface.</param>
    /// <param name="owner">The callable that counts the references of an object that offers several interfaces, or null.</param>
    internal ComCallable(IComTarget target, nint* vtable, ComCallable? owner = null)
    {
        _owner = owner;
        _target = target;
        _block = (nint*)NativeMemory.Alloc((nuint)(BlockPointers * sizeof(nint)));
        _handle = GCHandle.Alloc(this);
        _block[0] = (nint)vtable;
        _block[HandleIndex] = GCHandle.ToIntPtr(_handle);
    }

    /// <summary>Gets the last failure that a call swallowed, for diagnostics.</summary>
    internal static Exception? LastFailure { get; private set; }

    /// <summary>Gets the interface pointer to give to native code.</summary>
    internal nint Pointer => (nint)_block;

    /// <summary>Gets the object that answers the calls.</summary>
    internal IComTarget Target => _target;

    /// <summary>Gets whether the last reference was released.</summary>
    internal bool IsDestroyed { get; private set; }

    /// <summary>Gets or sets the action that runs when the last reference is released.</summary>
    internal Action? Destroyed { get; set; }

    /// <summary>Creates a function table with the slots of <c>IUnknown</c> filled in.</summary>
    /// <param name="slots">The total number of slots of the interface.</param>
    /// <returns>The table, which is never freed.</returns>
    internal static nint* NewVtable(int slots)
    {
        var table = (nint*)NativeMemory.AllocZeroed((nuint)(slots * sizeof(nint)));
        table[QueryInterfaceSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&QueryInterface;
        table[AddRefSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&AddRefThunk;
        table[ReleaseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&ReleaseThunk;
        return table;
    }

    /// <summary>Finds the object behind an interface pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The callable, or null when the pointer is null.</returns>
    internal static ComCallable? From(nint self) =>
        self == 0 ? null : GCHandle.FromIntPtr(((nint*)self)[HandleIndex]).Target as ComCallable;

    /// <summary>Finds the typed target behind an interface pointer.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The target, or null.</returns>
    internal static T? Resolve<T>(nint self)
        where T : class => From(self)?._target as T;

    /// <summary>Answers a call that the object failed with, so that no exception crosses the native boundary.</summary>
    /// <param name="error">The failure.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    internal static bool Swallow(Exception error)
    {
        LastFailure = error;
        return true;
    }

    /// <summary>Adds a reference.</summary>
    /// <returns>The new count.</returns>
    internal int AddRef() => _owner is null ? Interlocked.Increment(ref _references) : _owner.AddRef();

    /// <summary>Frees the native block of a callable that shares the reference count of its owner, when the owner is destroyed.</summary>
    internal void FreeShared()
    {
        IsDestroyed = true;
        _handle.Free();
        NativeMemory.Free(_block);
    }

    /// <summary>Releases a reference and frees the native block with the last one.</summary>
    /// <returns>The new count.</returns>
    internal int Release()
    {
        if (_owner is not null)
        {
            return _owner.Release();
        }

        var remaining = Interlocked.Decrement(ref _references);
        if (remaining != 0)
        {
            return remaining;
        }

        IsDestroyed = true;
        _handle.Free();
        NativeMemory.Free(_block);
        Destroyed?.Invoke();
        return 0;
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
            var callable = From(self);
            if (iid is null || callable is null)
            {
                return OleConstants.InvalidPointer;
            }

            if (callable._target is IComInterfaceSource source)
            {
                var found = source.Find(*iid);
                if (found == 0)
                {
                    return OleConstants.NoInterface;
                }

                _ = ComClient.AddRef(found);
                *result = found;
                return OleConstants.Ok;
            }

            var answer = callable._target.Find(*iid, callable);
            if (answer is null)
            {
                return OleConstants.NoInterface;
            }

            _ = answer.AddRef();
            *result = answer.Pointer;
            return OleConstants.Ok;
        }
        catch (Exception error) when (Swallow(error))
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
        catch (Exception error) when (Swallow(error))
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
        catch (Exception error) when (Swallow(error))
        {
            return 0;
        }
    }
}

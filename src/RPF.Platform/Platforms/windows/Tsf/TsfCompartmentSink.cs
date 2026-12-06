// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>An <c>ITfCompartmentEventSink</c> that tells which compartment of the keyboard changed.</summary>
internal sealed unsafe class TsfCompartmentSink : IComTarget, IDisposable
{
    /// <summary>The function table that all sinks share.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Called with the compartment that changed.</summary>
    private readonly Action<Guid> _changed;

    /// <summary>The sources and the cookies of the registrations.</summary>
    private readonly List<(nint Pointer, ComReference Source, uint Cookie)> _registrations = [with(3)];

    /// <summary>The object that native code calls through, created when the sink is first advised.</summary>
    private ComCallable? _callable;

    /// <summary>Initializes a new instance of the <see cref="TsfCompartmentSink"/> class.</summary>
    /// <param name="changed">Called with the compartment that changed.</param>
    internal TsfCompartmentSink(Action<Guid> changed) => _changed = changed;

    /// <summary>Gets the object that native code calls through.</summary>
    internal ComCallable Callable => _callable ??= new(this, Vtable);

    /// <summary>Gets the interface pointer of the sink.</summary>
    internal nint Pointer => Callable.Pointer;

    /// <inheritdoc />
    public bool Implements(in Guid iid) => iid == OleConstants.IUnknown || iid == TsfConstants.CompartmentEventSink;

    /// <inheritdoc />
    public void Dispose()
    {
        for (var i = 0; i < _registrations.Count; i++)
        {
            var (pointer, source, cookie) = _registrations[i];
            _ = ((delegate* unmanaged[Stdcall]<nint, uint, int>)TsfClient.Slot(pointer, TsfClient.SourceUnadviseSlot))(pointer, cookie);
            source.Dispose();
        }

        _registrations.Clear();
        _ = Callable.Release();
    }

    /// <summary>Starts listening to a compartment.</summary>
    /// <param name="compartment">The <c>ITfCompartment</c> to listen to.</param>
    /// <returns>True when the compartment accepted the sink.</returns>
    internal bool Advise(nint compartment)
    {
        if (OleConstants.Failed(ComClient.QueryInterface(compartment, TsfConstants.Source, out var found)) || found == 0)
        {
            return false;
        }

        var source = ComReference.Acquire(found);
        _ = ComClient.Release(found);
        uint cookie;
        var sinkId = TsfConstants.CompartmentEventSink;
        var adviseSlot = (delegate* unmanaged[Stdcall]<nint, Guid*, nint, uint*, int>)TsfClient.Slot(found, TsfClient.SourceAdviseSlot);
        if (OleConstants.Failed(adviseSlot(found, &sinkId, Pointer, &cookie)))
        {
            source.Dispose();
            return false;
        }

        _registrations.Add((found, source, cookie));
        return true;
    }

    /// <summary>Builds the function table of <c>ITfCompartmentEventSink</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        var table = ComCallable.NewVtable(TsfConstants.CompartmentSinkSlots);
        table[TsfConstants.CompartmentChangeSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, int>)&OnChangeThunk;
        return table;
    }

    /// <summary>The <c>ITfCompartmentEventSink::OnChange</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="compartment">The compartment that changed.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int OnChangeThunk(nint self, Guid* compartment)
    {
        try
        {
            ComCallable.Resolve<TsfCompartmentSink>(self)?._changed(*compartment);
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Ok;
        }
    }
}

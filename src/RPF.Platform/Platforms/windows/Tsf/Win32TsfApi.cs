// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextServicesHost.cs.
using System.Diagnostics.CodeAnalysis;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The thread manager of the Text Services Framework of the process, called through its function table.</summary>
internal sealed unsafe class Win32TsfApi : ITsfApi
{
    /// <summary>The <c>CLSCTX_INPROC_SERVER</c> context.</summary>
    private const uint InProcessServer = 1;

    /// <summary>The size of a <c>VARIANT</c> in eight-byte units.</summary>
    private const int VariantWords = 2;

    /// <summary>The index of the value in a <c>VARIANT</c>, in eight-byte units.</summary>
    private const int VariantValueIndex = 1;

    /// <summary>The client id that the thread manager gave this client.</summary>
    private readonly uint _client;

    /// <summary>The interface pointer of the thread manager, which <see cref="_manager"/> keeps alive.</summary>
    private readonly nint _managerPointer;

    /// <summary>The interface pointer of the compartment manager of the thread, or zero when the thread manager has none.</summary>
    private readonly nint _compartmentsPointer;

    /// <summary>The reference that keeps the thread manager alive.</summary>
    private readonly ComReference _manager;

    /// <summary>The reference that keeps the compartment manager alive, or null.</summary>
    private readonly ComReference? _compartments;

    /// <summary>Whether the object was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="Win32TsfApi"/> class.</summary>
    /// <param name="manager">The interface pointer of the thread manager.</param>
    /// <param name="managerReference">The reference to the thread manager, which this instance releases.</param>
    /// <param name="client">The client id.</param>
    /// <param name="compartments">The interface pointer of the compartment manager, or zero.</param>
    /// <param name="compartmentsReference">The reference to the compartment manager, which this instance releases, or null.</param>
    private Win32TsfApi(nint manager, ComReference managerReference, uint client, nint compartments, ComReference? compartmentsReference)
    {
        _managerPointer = manager;
        _manager = managerReference;
        _client = client;
        _compartmentsPointer = compartments;
        _compartments = compartmentsReference;
    }

    /// <summary>Gets the interface pointer of the thread manager.</summary>
    internal nint Manager => _managerPointer;

    /// <summary>Gets the client id.</summary>
    internal uint Client => _client;

    /// <inheritdoc />
    public ITsfDocument? CreateDocument(TsfTextStore store, nint window)
    {
        nint document;
        if (_disposed || OleConstants.Failed(TsfClient.Call(Manager, TsfClient.ThreadCreateDocumentSlot, (nint)(&document))))
        {
            return null;
        }

        var owned = ComReference.Acquire(document);
        _ = ComClient.Release(document);
        nint context;
        uint cookie;
        var createContext = (delegate* unmanaged[Stdcall]<nint, uint, uint, nint, nint*, uint*, int>)TsfClient.Slot(document, TsfClient.DocumentCreateContextSlot);
        if (OleConstants.Failed(createContext(document, _client, 0, store.Pointer, &context, &cookie)))
        {
            owned.Dispose();
            return null;
        }

        var ownedContext = ComReference.Acquire(context);
        _ = ComClient.Release(context);
        if (OleConstants.Failed(TsfClient.Call(document, TsfClient.DocumentPushSlot, context)))
        {
            ownedContext.Dispose();
            owned.Dispose();
            return null;
        }

        return new Win32TsfDocument(this, (document, owned), (context, ownedContext), cookie, window);
    }

    /// <inheritdoc />
    public bool TryReadCompartment(Guid compartment, out int value)
    {
        value = 0;
        if (!TryGetCompartment(compartment, out var pointer, out var holder))
        {
            return false;
        }

        using (holder)
        {
            var variant = stackalloc long[VariantWords];
            var result = TsfClient.Call(pointer, TsfClient.CompartmentGetValueSlot, (nint)variant);
            if (OleConstants.Failed(result) || (ushort)variant[0] != TsfConstants.VariantInt)
            {
                return false;
            }

            value = (int)variant[VariantValueIndex];
            return true;
        }
    }

    /// <inheritdoc />
    public bool TryWriteCompartment(Guid compartment, int value)
    {
        if (!TryGetCompartment(compartment, out var pointer, out var holder))
        {
            return false;
        }

        using (holder)
        {
            var variant = stackalloc long[VariantWords];
            variant[0] = TsfConstants.VariantInt;
            variant[VariantValueIndex] = value;
            var setValue = (delegate* unmanaged[Stdcall]<nint, uint, nint, int>)TsfClient.Slot(pointer, TsfClient.CompartmentSetValueSlot);
            return !OleConstants.Failed(setValue(pointer, _client, (nint)variant));
        }
    }

    /// <inheritdoc />
    public IDisposable? AdviseCompartments(Action<Guid> changed)
    {
        TsfCompartmentSink sink = new(changed);
        var advised = Advise(sink, TsfConstants.CompartmentOpenClose);
        advised |= Advise(sink, TsfConstants.CompartmentConversion);
        advised |= Advise(sink, TsfConstants.CompartmentSentence);
        if (advised)
        {
            return sink;
        }

        sink.Dispose();
        return null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _compartments?.Dispose();
        _ = TsfClient.Call(Manager, TsfClient.ThreadDeactivateSlot);
        _manager.Dispose();
    }

    /// <summary>Creates the thread manager of the calling thread and activates it.</summary>
    /// <returns>The api, or null when the text services are not available.</returns>
    internal static Win32TsfApi? Create()
    {
        var classId = TsfConstants.ClassThreadManager;
        var interfaceId = TsfConstants.ThreadManager;
        if (OleConstants.Failed(UnsafeNativeMethods.CoCreateInstance(&classId, 0, InProcessServer, &interfaceId, out var created)) || created == 0)
        {
            return null;
        }

        var manager = ComReference.Acquire(created);
        _ = ComClient.Release(created);
        uint client;
        var activate = (delegate* unmanaged[Stdcall]<nint, uint*, int>)TsfClient.Slot(created, TsfClient.ThreadActivateSlot);
        if (OleConstants.Failed(activate(created, &client)))
        {
            manager.Dispose();
            return null;
        }

        ComReference? compartments = null;
        nint compartmentsPointer = 0;
        if (!OleConstants.Failed(ComClient.QueryInterface(created, TsfConstants.CompartmentManager, out var found)) && found != 0)
        {
            compartments = ComReference.Acquire(found);
            compartmentsPointer = found;
            _ = ComClient.Release(found);
        }

        return new(created, manager, client, compartmentsPointer, compartments);
    }

    /// <summary>Gets a compartment of the thread.</summary>
    /// <param name="compartment">The compartment id.</param>
    /// <param name="pointer">Receives the interface pointer of the <c>ITfCompartment</c>.</param>
    /// <param name="reference">Receives the reference that keeps the compartment alive; the caller disposes it.</param>
    /// <returns>True when the thread has the compartment.</returns>
    private bool TryGetCompartment(Guid compartment, out nint pointer, [NotNullWhen(true)] out ComReference? reference)
    {
        pointer = 0;
        reference = null;
        if (_disposed || _compartments is null)
        {
            return false;
        }

        nint holder;
        var get = (delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)TsfClient.Slot(_compartmentsPointer, TsfClient.CompartmentMgrGetSlot);
        if (OleConstants.Failed(get(_compartmentsPointer, &compartment, &holder)))
        {
            return false;
        }

        reference = ComReference.Acquire(holder);
        pointer = holder;
        _ = ComClient.Release(holder);
        return true;
    }

    /// <summary>Starts a sink listening to a compartment.</summary>
    /// <param name="sink">The sink.</param>
    /// <param name="compartment">The compartment id.</param>
    /// <returns>True when the compartment accepted the sink.</returns>
    private bool Advise(TsfCompartmentSink sink, Guid compartment)
    {
        if (!TryGetCompartment(compartment, out var pointer, out var holder))
        {
            return false;
        }

        using (holder)
        {
            return sink.Advise(pointer);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>A fake ActiveX control that implements the OLE interfaces of a hosted control through function tables, as a native control does, and records the calls it receives.</summary>
internal sealed unsafe class FakeActiveXOleControl : IComInterfaceSource
{
    /// <summary>The cookie that <c>Advise</c> answers.</summary>
    internal const uint Cookie = 7;

    /// <summary>The number of slots of <c>IOleObject</c>.</summary>
    private const int ObjectSlots = 24;

    /// <summary>The number of slots of <c>IOleInPlaceObject</c>.</summary>
    private const int InPlaceSlots = 9;

    /// <summary>The number of slots of <c>IOleInPlaceActiveObject</c>.</summary>
    private const int ActiveSlots = 10;

    /// <summary>The number of slots of <c>IConnectionPointContainer</c>.</summary>
    private const int PointContainerSlots = 5;

    /// <summary>The number of slots of <c>IConnectionPoint</c>.</summary>
    private const int PointSlots = 8;

    /// <summary>The function table of <c>IOleObject</c>.</summary>
    private static readonly nint* ObjectTable = BuildObjectTable();

    /// <summary>The function table of <c>IOleInPlaceObject</c>.</summary>
    private static readonly nint* InPlaceTable = BuildInPlaceTable();

    /// <summary>The function table of <c>IOleInPlaceActiveObject</c>.</summary>
    private static readonly nint* ActiveTable = BuildActiveTable();

    /// <summary>The function table of <c>IConnectionPointContainer</c>.</summary>
    private static readonly nint* PointContainerTable = BuildPointContainerTable();

    /// <summary>The function table of <c>IConnectionPoint</c>.</summary>
    private static readonly nint* PointTable = BuildPointTable();

    /// <summary>The <c>IOleObject</c> interface, which also answers <c>IUnknown</c>.</summary>
    private ComCallable? _object;

    /// <summary>The <c>IOleInPlaceObject</c> interface.</summary>
    private ComCallable? _inPlace;

    /// <summary>The <c>IOleInPlaceActiveObject</c> interface.</summary>
    private ComCallable? _active;

    /// <summary>The <c>IConnectionPointContainer</c> interface.</summary>
    private ComCallable? _pointContainer;

    /// <summary>The <c>IConnectionPoint</c> interface.</summary>
    private ComCallable? _point;

    /// <summary>Gets the calls in the order they were made.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets or sets the status bits that <c>GetMiscStatus</c> answers.</summary>
    internal int MiscStatus { get; set; }

    /// <summary>Gets or sets the window that <c>GetWindow</c> answers.</summary>
    internal nint WindowHandle { get; set; }

    /// <summary>Gets or sets the <c>HRESULT</c> of <c>GetWindow</c>.</summary>
    internal int GetWindowResult { get; set; }

    /// <summary>Gets or sets the <c>HRESULT</c> of <c>DoVerb</c>.</summary>
    internal int DoVerbResult { get; set; }

    /// <summary>Gets or sets whether <c>TranslateAccelerator</c> handles the message.</summary>
    internal bool AcceleratorHandled { get; set; }

    /// <summary>Gets or sets whether the control implements <c>IOleInPlaceObjectWindowless</c>.</summary>
    internal bool IsWindowless { get; set; }

    /// <summary>Gets or sets whether the control leaves out <c>IOleInPlaceActiveObject</c>.</summary>
    internal bool OmitActiveObject { get; set; }

    /// <summary>Gets or sets whether the control leaves out the connection points.</summary>
    internal bool OmitConnectionPoints { get; set; }

    /// <summary>Gets the site of the last <c>SetClientSite</c> call.</summary>
    internal nint LastClientSite { get; private set; }

    /// <summary>Gets the verb of the last <c>DoVerb</c> call.</summary>
    internal int LastVerb { get; private set; }

    /// <summary>Gets the active site of the last <c>DoVerb</c> call.</summary>
    internal nint LastActiveSite { get; private set; }

    /// <summary>Gets the parent window of the last <c>DoVerb</c> call.</summary>
    internal nint LastParent { get; private set; }

    /// <summary>Gets the position of the last <c>DoVerb</c> call.</summary>
    internal NativeRect LastVerbRect { get; private set; }

    /// <summary>Gets the position of the last <c>SetObjectRects</c> call.</summary>
    internal NativeRect LastPosition { get; private set; }

    /// <summary>Gets the clip rectangle of the last <c>SetObjectRects</c> call.</summary>
    internal NativeRect LastClip { get; private set; }

    /// <summary>Gets the message of the last <c>TranslateAccelerator</c> call.</summary>
    internal Msg LastMessage { get; private set; }

    /// <summary>Gets the interface that the last <c>FindConnectionPoint</c> call asked for.</summary>
    internal Guid LastPointInterface { get; private set; }

    /// <summary>Gets the sink of the last <c>Advise</c> call.</summary>
    internal nint LastSink { get; private set; }

    /// <summary>Gets the cookie of the last <c>Unadvise</c> call.</summary>
    internal uint LastUnadvised { get; private set; }

    /// <summary>Gets the <c>IUnknown</c> interface pointer.</summary>
    internal nint Pointer => Object.Pointer;

    /// <summary>Gets the <c>IOleInPlaceObject</c> interface pointer.</summary>
    internal nint InPlacePointer => InPlace.Pointer;

    /// <summary>Gets the callable of the interface, which is created on first use.</summary>
    private ComCallable Object => _object ??= new(this, ObjectTable);

    /// <summary>Gets the callable of the interface, which is created on first use.</summary>
    private ComCallable InPlace => _inPlace ??= new(this, InPlaceTable);

    /// <summary>Gets the callable of the interface, which is created on first use.</summary>
    private ComCallable Active => _active ??= new(this, ActiveTable);

    /// <summary>Gets the callable of the interface, which is created on first use.</summary>
    private ComCallable PointContainer => _pointContainer ??= new(this, PointContainerTable);

    /// <summary>Gets the callable of the interface, which is created on first use.</summary>
    private ComCallable Point => _point ??= new(this, PointTable);

    /// <inheritdoc/>
    public bool Implements(in Guid iid) => Find(iid) != 0;

    /// <inheritdoc/>
    public nint Find(in Guid iid)
    {
        if (iid == OleConstants.IUnknown || iid == ActiveXOle.IOleObject)
        {
            return Object.Pointer;
        }

        if (iid == ActiveXOle.IOleInPlaceObject || (iid == ActiveXOle.IOleInPlaceObjectWindowless && IsWindowless))
        {
            return InPlace.Pointer;
        }

        if (iid == ActiveXOle.IOleInPlaceActiveObject)
        {
            return OmitActiveObject ? 0 : Active.Pointer;
        }

        return iid == ActiveXOle.IConnectionPointContainer && !OmitConnectionPoints ? PointContainer.Pointer : 0;
    }

    /// <summary>Builds the function table of <c>IOleObject</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildObjectTable()
    {
        var table = ComCallable.NewVtable(ObjectSlots);
        for (var slot = ComCallable.UnknownSlots; slot < ObjectSlots; slot++)
        {
            table[slot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.NotImplemented0;
        }

        table[ActiveXOle.ObjectSetClientSiteSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetClientSite;
        table[ActiveXOle.ObjectDoVerbSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int, Msg*, nint, int, nint, NativeRect*, int>)&DoVerb;
        table[ActiveXOle.ObjectGetMiscStatusSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int*, int>)&GetMiscStatus;
        return table;
    }

    /// <summary>Builds the function table of <c>IOleInPlaceObject</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildInPlaceTable()
    {
        var table = ComCallable.NewVtable(InPlaceSlots);
        for (var slot = ComCallable.UnknownSlots; slot < InPlaceSlots; slot++)
        {
            table[slot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.NotImplemented0;
        }

        table[ActiveXOle.WindowGetWindowSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetWindow;
        table[ActiveXOle.InPlaceDeactivateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&InPlaceDeactivate;
        table[ActiveXOle.InPlaceUIDeactivateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&UIDeactivate;
        table[ActiveXOle.InPlaceSetObjectRectsSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, NativeRect*, NativeRect*, int>)&SetObjectRects;
        return table;
    }

    /// <summary>Builds the function table of <c>IOleInPlaceActiveObject</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildActiveTable()
    {
        var table = ComCallable.NewVtable(ActiveSlots);
        for (var slot = ComCallable.UnknownSlots; slot < ActiveSlots; slot++)
        {
            table[slot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.NotImplemented0;
        }

        table[ActiveXOle.ActiveTranslateAcceleratorSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, Msg*, int>)&TranslateAccelerator;
        return table;
    }

    /// <summary>Builds the function table of <c>IConnectionPointContainer</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildPointContainerTable()
    {
        var table = ComCallable.NewVtable(PointContainerSlots);
        table[ComCallable.UnknownSlots] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.NotImplemented0;
        table[ActiveXOle.ContainerFindConnectionPointSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&FindConnectionPoint;
        return table;
    }

    /// <summary>Builds the function table of <c>IConnectionPoint</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildPointTable()
    {
        var table = ComCallable.NewVtable(PointSlots);
        for (var slot = ComCallable.UnknownSlots; slot < PointSlots; slot++)
        {
            table[slot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.NotImplemented0;
        }

        table[ActiveXOle.PointAdviseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, uint*, int>)&Advise;
        table[ActiveXOle.PointUnadviseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&Unadvise;
        return table;
    }

    /// <summary>The <c>IOleObject::SetClientSite</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="site">The site.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetClientSite(nint self, nint site)
    {
        var fake = ComCallable.Resolve<FakeActiveXOleControl>(self)!;
        fake.LastClientSite = site;
        fake.Calls.Add(site == 0 ? "SetClientSite:none" : "SetClientSite:site");
        return OleConstants.Ok;
    }

    /// <summary>The <c>IOleObject::DoVerb</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="verb">The verb.</param>
    /// <param name="message">The message that caused the verb, or null.</param>
    /// <param name="activeSite">The site.</param>
    /// <param name="index">The piece of the object.</param>
    /// <param name="parent">The parent window.</param>
    /// <param name="position">The position of the control.</param>
    /// <returns>The configured <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int DoVerb(nint self, int verb, Msg* message, nint activeSite, int index, nint parent, NativeRect* position)
    {
        var fake = ComCallable.Resolve<FakeActiveXOleControl>(self)!;
        fake.LastVerb = verb;
        fake.LastActiveSite = activeSite;
        fake.LastParent = parent;
        fake.LastVerbRect = *position;
        fake.Calls.Add($"DoVerb:{verb}");
        return fake.DoVerbResult;
    }

    /// <summary>The <c>IOleObject::GetMiscStatus</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="aspect">The aspect.</param>
    /// <param name="status">Receives the status bits.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetMiscStatus(nint self, uint aspect, int* status)
    {
        *status = ComCallable.Resolve<FakeActiveXOleControl>(self)!.MiscStatus;
        return OleConstants.Ok;
    }

    /// <summary>The <c>IOleWindow::GetWindow</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="window">Receives the window.</param>
    /// <returns>The configured <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetWindow(nint self, nint* window)
    {
        var fake = ComCallable.Resolve<FakeActiveXOleControl>(self)!;
        *window = fake.WindowHandle;
        return fake.GetWindowResult;
    }

    /// <summary>The <c>IOleInPlaceObject::InPlaceDeactivate</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int InPlaceDeactivate(nint self)
    {
        ComCallable.Resolve<FakeActiveXOleControl>(self)!.Calls.Add("InPlaceDeactivate");
        return OleConstants.Ok;
    }

    /// <summary>The <c>IOleInPlaceObject::UIDeactivate</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int UIDeactivate(nint self)
    {
        ComCallable.Resolve<FakeActiveXOleControl>(self)!.Calls.Add("UIDeactivate");
        return OleConstants.Ok;
    }

    /// <summary>The <c>IOleInPlaceObject::SetObjectRects</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="position">The position.</param>
    /// <param name="clip">The clip rectangle.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetObjectRects(nint self, NativeRect* position, NativeRect* clip)
    {
        var fake = ComCallable.Resolve<FakeActiveXOleControl>(self)!;
        fake.LastPosition = *position;
        fake.LastClip = *clip;
        fake.Calls.Add("SetObjectRects");
        return OleConstants.Ok;
    }

    /// <summary>The <c>IOleInPlaceActiveObject::TranslateAccelerator</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="message">The message.</param>
    /// <returns><c>S_OK</c> when handled, <c>S_FALSE</c> otherwise.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int TranslateAccelerator(nint self, Msg* message)
    {
        var fake = ComCallable.Resolve<FakeActiveXOleControl>(self)!;
        fake.LastMessage = *message;
        fake.Calls.Add("TranslateAccelerator");
        return fake.AcceleratorHandled ? OleConstants.Ok : OleConstants.False;
    }

    /// <summary>The <c>IConnectionPointContainer::FindConnectionPoint</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="iid">The interface the connection point serves.</param>
    /// <param name="point">Receives the connection point.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int FindConnectionPoint(nint self, Guid* iid, nint* point)
    {
        var fake = ComCallable.Resolve<FakeActiveXOleControl>(self)!;
        fake.LastPointInterface = *iid;
        if (*iid != ActiveXOle.IPropertyNotifySink)
        {
            *point = 0;
            return OleConstants.NoInterface;
        }

        *point = fake.Point.Pointer;
        _ = fake.Point.AddRef();
        return OleConstants.Ok;
    }

    /// <summary>The <c>IConnectionPoint::Advise</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="sink">The sink.</param>
    /// <param name="cookie">Receives the cookie.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Advise(nint self, nint sink, uint* cookie)
    {
        var fake = ComCallable.Resolve<FakeActiveXOleControl>(self)!;
        fake.LastSink = sink;
        *cookie = Cookie;
        fake.Calls.Add("Advise");
        return OleConstants.Ok;
    }

    /// <summary>The <c>IConnectionPoint::Unadvise</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="cookie">The cookie.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Unadvise(nint self, uint cookie)
    {
        var fake = ComCallable.Resolve<FakeActiveXOleControl>(self)!;
        fake.LastUnadvised = cookie;
        fake.Calls.Add("Unadvise");
        return OleConstants.Ok;
    }
}

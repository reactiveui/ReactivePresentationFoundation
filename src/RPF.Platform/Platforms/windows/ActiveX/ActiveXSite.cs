// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/ActiveXSite.cs.
using RPF.Platform.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>The site of a hosted ActiveX control: the object that implements <c>IOleClientSite</c>, <c>IOleInPlaceSite</c>, <c>IOleControlSite</c> and <c>IPropertyNotifySink</c> for it.</summary>
internal sealed unsafe partial class ActiveXSite : IComInterfaceSource, IDisposable
{
    /// <summary>The host the site reports to.</summary>
    private readonly IActiveXControlOwner _owner;

    /// <summary>The services the site needs from the operating system.</summary>
    private readonly IActiveXOleApi _api;

    /// <summary>The control the site serves.</summary>
    private readonly ActiveXNativeControl _control;

    /// <summary>The container of the control.</summary>
    private readonly ActiveXContainer _container;

    /// <summary>The <c>IOleClientSite</c> interface, which also answers <c>IUnknown</c>.</summary>
    private ComCallable? _clientSite;

    /// <summary>The <c>IOleInPlaceSite</c> interface.</summary>
    private ComCallable? _inPlaceSite;

    /// <summary>The <c>IOleControlSite</c> interface.</summary>
    private ComCallable? _controlSite;

    /// <summary>The <c>IPropertyNotifySink</c> interface.</summary>
    private ComCallable? _notifySink;

    /// <summary>Records that the interfaces were released.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="ActiveXSite"/> class.</summary>
    /// <param name="owner">The host the site reports to.</param>
    /// <param name="api">The services the site needs from the operating system.</param>
    /// <param name="control">The control the site serves.</param>
    internal ActiveXSite(IActiveXControlOwner owner, IActiveXOleApi api, ActiveXNativeControl control)
    {
        _owner = owner;
        _api = api;
        _control = control;
        _container = new(owner, control);
    }

    /// <summary>Gets the container of the control.</summary>
    internal ActiveXContainer Container => _container;

    /// <summary>Gets the <c>IOleClientSite</c> interface pointer, which the site owns.</summary>
    internal nint ClientSitePointer => ClientSite.Pointer;

    /// <summary>Gets the <c>IPropertyNotifySink</c> interface pointer, which the site owns.</summary>
    internal nint NotifySinkPointer => NotifySink.Pointer;

    /// <summary>Gets the <c>IOleClientSite</c> callable, which is created on first use.</summary>
    private ComCallable ClientSite => _clientSite ??= new(this, ClientSiteTable);

    /// <summary>Gets the <c>IOleInPlaceSite</c> callable, which is created on first use.</summary>
    private ComCallable InPlaceSite => _inPlaceSite ??= new(this, InPlaceSiteTable);

    /// <summary>Gets the <c>IOleControlSite</c> callable, which is created on first use.</summary>
    private ComCallable ControlSite => _controlSite ??= new(this, ControlSiteTable);

    /// <summary>Gets the <c>IPropertyNotifySink</c> callable, which is created on first use.</summary>
    private ComCallable NotifySink => _notifySink ??= new(this, NotifySinkTable);

    /// <inheritdoc/>
    public bool Implements(in Guid iid) => Find(iid) != 0;

    /// <inheritdoc/>
    public nint Find(in Guid iid)
    {
        if (iid == OleConstants.IUnknown || iid == ActiveXOle.IOleClientSite)
        {
            return ClientSite.Pointer;
        }

        if (iid == ActiveXOle.IOleInPlaceSite || iid == ActiveXOle.IOleWindow)
        {
            return InPlaceSite.Pointer;
        }

        if (iid == ActiveXOle.IOleControlSite)
        {
            return ControlSite.Pointer;
        }

        return iid == ActiveXOle.IPropertyNotifySink ? NotifySink.Pointer : 0;
    }

    /// <summary>Releases the interfaces of the site and its container.</summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _ = _clientSite?.Release();
        _ = _inPlaceSite?.Release();
        _ = _controlSite?.Release();
        _ = _notifySink?.Release();
        _container.Dispose();
    }

    /// <summary>Answers <c>IOleClientSite::GetContainer</c>.</summary>
    /// <param name="container">Receives the <c>IOleContainer</c> interface of the container, with a reference for the caller.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int GetContainer(nint* container)
    {
        if (container is null)
        {
            return OleConstants.InvalidPointer;
        }

        *container = _container.ContainerPointer;
        _ = ComClient.AddRef(*container);
        return OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleClientSite::ShowObject</c>: when the control has a new window, the host takes it over and tells the control where it is.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int ShowObject()
    {
        if (_owner.State < ActiveXHostState.InPlaceActive)
        {
            return OleConstants.Ok;
        }

        if (_control.GetWindow(out var window) >= 0)
        {
            if (_owner.ControlHandle != window && window != 0)
            {
                _owner.AttachWindow(window);
                MoveControl(_owner.Bounds);
            }

            return OleConstants.Ok;
        }

        return _control.IsWindowless ? OleConstants.Unexpected : OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleWindow::GetWindow</c>.</summary>
    /// <param name="window">Receives the parent window of the control.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int GetWindow(nint* window)
    {
        if (window is null)
        {
            return OleConstants.InvalidPointer;
        }

        *window = _owner.ParentHandle;
        return OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleInPlaceSite::OnInPlaceActivate</c>.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int OnInPlaceActivate()
    {
        _owner.State = ActiveXHostState.InPlaceActive;
        if (!_owner.Bounds.IsEmpty)
        {
            MoveControl(_owner.Bounds);
        }

        return OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleInPlaceSite::OnUIActivate</c>.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int OnUIActivate()
    {
        _owner.State = ActiveXHostState.UIActive;
        _container.OnUIActivate();
        return OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleInPlaceSite::GetWindowContext</c>: the frame is the container, there is no document window, and the position and clip are the bounds of the host.</summary>
    /// <param name="frame">Receives the <c>IOleInPlaceFrame</c> interface, with a reference for the caller.</param>
    /// <param name="document">Receives zero: there is no document window.</param>
    /// <param name="position">Receives the position of the control.</param>
    /// <param name="clip">Receives the clip rectangle.</param>
    /// <param name="frameInfo">Receives the frame information, or is null.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int GetWindowContext(nint* frame, nint* document, NativeRect* position, NativeRect* clip, OleInPlaceFrameInfo* frameInfo)
    {
        if (frame is null || document is null || position is null || clip is null)
        {
            return OleConstants.InvalidPointer;
        }

        *document = 0;
        *frame = _container.FramePointer;
        _ = ComClient.AddRef(*frame);
        var rect = ActiveXNativeControl.ToRect(_owner.Bounds);
        *position = rect;
        *clip = rect;
        if (frameInfo is not null)
        {
            *frameInfo = new()
            {
                Size = (uint)sizeof(OleInPlaceFrameInfo),
                IsMdiApplication = 0,
                FrameWindow = _owner.ParentHandle,
                Accelerators = 0,
                AcceleratorCount = 0,
            };
        }

        return OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleInPlaceSite::OnUIDeactivate</c>.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int OnUIDeactivate()
    {
        _container.OnUIDeactivate();
        if (_owner.State > ActiveXHostState.InPlaceActive)
        {
            _owner.State = ActiveXHostState.InPlaceActive;
        }

        return OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleInPlaceSite::OnInPlaceDeactivate</c>.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int OnInPlaceDeactivate()
    {
        if (_owner.State == ActiveXHostState.UIActive)
        {
            _ = OnUIDeactivate();
        }

        _owner.State = ActiveXHostState.Running;
        return OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleInPlaceSite::DeactivateAndUndo</c>.</summary>
    /// <returns>The <c>HRESULT</c> of the deactivation.</returns>
    internal int DeactivateAndUndo() => _control.UIDeactivate();

    /// <summary>Answers <c>IOleInPlaceSite::OnPosRectChange</c>: the control asks for a new position.</summary>
    /// <param name="position">The new position.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int OnPosRectChange(NativeRect* position)
    {
        if (position is null)
        {
            return OleConstants.InvalidPointer;
        }

        MoveControl(new(position->Left, position->Top, position->Right, position->Bottom));
        return OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleControlSite::TransformCoords</c> between HIMETRIC units and pixels.</summary>
    /// <param name="himetric">The point in HIMETRIC units.</param>
    /// <param name="container">The point in pixels.</param>
    /// <param name="flags">The direction and the kind of the point.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int TransformCoords(PointL* himetric, PointF* container, uint flags)
    {
        if (himetric is null || container is null)
        {
            return OleConstants.InvalidPointer;
        }

        if ((flags & (ActiveXOle.TransformPosition | ActiveXOle.TransformSize)) == 0)
        {
            return OleConstants.InvalidArgument;
        }

        if ((flags & ActiveXOle.TransformHimetricToContainer) != 0)
        {
            container->X = ActiveXUnits.HimetricToPixels(himetric->X, _api.LogPixelsX);
            container->Y = ActiveXUnits.HimetricToPixels(himetric->Y, _api.LogPixelsY);
            return OleConstants.Ok;
        }

        if ((flags & ActiveXOle.TransformContainerToHimetric) == 0)
        {
            return OleConstants.InvalidArgument;
        }

        himetric->X = ActiveXUnits.PixelsToHimetric((int)container->X, _api.LogPixelsX);
        himetric->Y = ActiveXUnits.PixelsToHimetric((int)container->Y, _api.LogPixelsY);
        return OleConstants.Ok;
    }

    /// <summary>Tells the in-place control where it is and remembers the position in the host, as <c>ActiveXSite.OnActiveXRectChange</c> does in WPF.</summary>
    /// <param name="bounds">The new position, which is also the clip rectangle.</param>
    private void MoveControl(ActiveXBounds bounds)
    {
        _control.SetObjectRects(bounds);
        _owner.Bounds = bounds;
    }
}

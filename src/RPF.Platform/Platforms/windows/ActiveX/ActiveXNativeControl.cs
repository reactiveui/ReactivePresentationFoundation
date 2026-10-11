// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Interop/ActiveXHost.cs.
using System.Windows.Interop;
using RPF.Platform.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>An ActiveX control object that is driven through its OLE interfaces: <c>IOleObject</c>, <c>IOleInPlaceObject</c> and <c>IOleInPlaceActiveObject</c>.</summary>
internal sealed class ActiveXNativeControl : IActiveXControl
{
    /// <summary>The services the control needs from the operating system.</summary>
    private readonly IActiveXOleApi _api;

    /// <summary>The host the site reports to.</summary>
    private readonly IActiveXControlOwner _owner;

    /// <summary>The site and container that serve the control, which are created on first use.</summary>
    private ActiveXSite? _site;

    /// <summary>The <c>IUnknown</c> interface of the control, which this object owns.</summary>
    private nint _unknown;

    /// <summary>The <c>IOleObject</c> interface of the control, which this object owns.</summary>
    private nint _oleObject;

    /// <summary>The <c>IOleInPlaceObject</c> interface of the control, which this object owns.</summary>
    private nint _inPlaceObject;

    /// <summary>The <c>IOleInPlaceActiveObject</c> interface of the control, which this object owns.</summary>
    private nint _activeObject;

    /// <summary>The <c>IConnectionPoint</c> of the property change notifications, which this object owns while it is connected.</summary>
    private nint _connectionPoint;

    /// <summary>The cookie of the connection to <see cref="_connectionPoint"/>.</summary>
    private uint _cookie;

    /// <summary>Records that the control was released.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="ActiveXNativeControl"/> class by creating the object of a class.</summary>
    /// <param name="api">The services the control needs from the operating system.</param>
    /// <param name="clsid">The class identifier of the control.</param>
    /// <param name="owner">The host the site reports to.</param>
    /// <exception cref="COMException">The object could not be created.</exception>
    /// <exception cref="InvalidCastException">The object does not implement the interfaces of an in-place control.</exception>
    internal ActiveXNativeControl(IActiveXOleApi api, Guid clsid, IActiveXControlOwner owner)
    {
        _api = api;
        _owner = owner;
        var hr = api.CreateInstance(clsid, out _unknown);
        if (hr < 0)
        {
            Marshal.ThrowExceptionForHR(hr);
        }

        try
        {
            _oleObject = Acquire(ActiveXOle.IOleObject);
            _inPlaceObject = Acquire(ActiveXOle.IOleInPlaceObject);
            _activeObject = Acquire(ActiveXOle.IOleInPlaceActiveObject);
        }
        catch (InvalidCastException)
        {
            ReleaseInterfaces();
            throw;
        }
    }

    /// <inheritdoc/>
    public bool NeedsClientSiteFirst => ActiveXClient.GetMiscStatus(_oleObject, out var status) >= 0 && (status & ActiveXOle.MiscSetClientSiteFirst) != 0;

    /// <inheritdoc/>
    public bool IsWindowless
    {
        get
        {
            if (ComClient.QueryInterface(_unknown, ActiveXOle.IOleInPlaceObjectWindowless, out var windowless) < 0)
            {
                return false;
            }

            _ = ComClient.Release(windowless);
            return true;
        }
    }

    /// <summary>Gets the <c>IUnknown</c> interface of the control, which the caller does not own.</summary>
    internal nint Unknown => _unknown;

    /// <summary>Gets the site that serves the control.</summary>
    internal ActiveXSite Site => _site ??= new(_owner, _api, this);

    /// <inheritdoc/>
    public void SetClientSite(bool attach) => _ = ActiveXClient.SetClientSite(_oleObject, attach ? Site.ClientSitePointer : 0);

    /// <inheritdoc/>
    public void Run() => _ = _api.Run(_unknown);

    /// <inheritdoc/>
    public int DoVerb(int verb, nint parentWindow, ActiveXBounds bounds) =>
        ActiveXClient.DoVerb(_oleObject, verb, Site.ClientSitePointer, parentWindow, ToRect(bounds));

    /// <inheritdoc/>
    public void InPlaceDeactivate() => _ = ActiveXClient.InPlaceDeactivate(_inPlaceObject);

    /// <inheritdoc/>
    public int UIDeactivate() => ActiveXClient.UIDeactivate(_inPlaceObject);

    /// <inheritdoc/>
    public int GetWindow(out nint window) => ActiveXClient.GetWindow(_inPlaceObject, out window);

    /// <inheritdoc/>
    public void SetObjectRects(ActiveXBounds bounds)
    {
        var rect = ToRect(bounds);
        _ = ActiveXClient.SetObjectRects(_inPlaceObject, rect, rect);
    }

    /// <inheritdoc/>
    public void SetWindowParent(nint window, nint parent) => _api.SetParent(window, parent);

    /// <inheritdoc/>
    public bool TranslateAccelerator(ref MSG message)
    {
        Msg native = new()
        {
            Window = message.hwnd,
            Message = (uint)message.message,
            WordParameter = (nuint)message.wParam,
            LongParameter = message.lParam,
            Time = (uint)message.time,
            Position = new() { X = message.pt_x, Y = message.pt_y },
        };
        return ActiveXClient.TranslateAccelerator(_activeObject, native) == OleConstants.Ok;
    }

    /// <inheritdoc/>
    public void StartEvents()
    {
        if (_connectionPoint != 0)
        {
            return;
        }

        if (ComClient.QueryInterface(_unknown, ActiveXOle.IConnectionPointContainer, out var container) < 0)
        {
            return;
        }

        try
        {
            if (ActiveXClient.FindConnectionPoint(container, ActiveXOle.IPropertyNotifySink, out var point) < 0)
            {
                return;
            }

            if (ActiveXClient.Advise(point, Site.NotifySinkPointer, out var cookie) < 0)
            {
                _ = ComClient.Release(point);
                return;
            }

            _connectionPoint = point;
            _cookie = cookie;
        }
        finally
        {
            _ = ComClient.Release(container);
        }
    }

    /// <inheritdoc/>
    public void StopEvents()
    {
        if (_connectionPoint == 0)
        {
            return;
        }

        var point = _connectionPoint;
        _connectionPoint = 0;
        _ = ActiveXClient.Unadvise(point, _cookie);
        _ = ComClient.Release(point);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        StopEvents();
        ReleaseInterfaces();
        _site?.Dispose();
    }

    /// <summary>Converts a rectangle to the Win32 form.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <returns>The same edges as a <c>RECT</c>.</returns>
    internal static NativeRect ToRect(ActiveXBounds bounds) => new() { Left = bounds.Left, Top = bounds.Top, Right = bounds.Right, Bottom = bounds.Bottom };

    /// <summary>Releases an interface once.</summary>
    /// <param name="pointer">The interface, which is cleared.</param>
    private static void ReleaseOne(ref nint pointer)
    {
        var found = pointer;
        pointer = 0;
        if (found != 0)
        {
            _ = ComClient.Release(found);
        }
    }

    /// <summary>Asks the control for an interface that it must implement.</summary>
    /// <param name="iid">The interface id.</param>
    /// <returns>The interface, which this object owns.</returns>
    /// <exception cref="InvalidCastException">The control does not implement the interface.</exception>
    private nint Acquire(in Guid iid)
    {
        if (ComClient.QueryInterface(_unknown, iid, out var found) < 0 || found == 0)
        {
            throw new InvalidCastException($"The ActiveX control does not implement the interface {iid}.");
        }

        return found;
    }

    /// <summary>Releases the interfaces of the control.</summary>
    private void ReleaseInterfaces()
    {
        ReleaseOne(ref _activeObject);
        ReleaseOne(ref _inPlaceObject);
        ReleaseOne(ref _oleObject);
        ReleaseOne(ref _unknown);
    }
}

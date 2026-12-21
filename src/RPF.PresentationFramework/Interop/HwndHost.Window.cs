// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Interop/HwndHost.cs.
using System.Windows.Media;
using System.Windows.Threading;
using RPF.Presentation;

namespace System.Windows.Interop;

/// <summary>Builds, places and destroys the window of an <see cref="HwndHost"/>.</summary>
public abstract partial class HwndHost
{
    /// <summary>The last bounding box sent to the hosted window, in device pixels.</summary>
    private Rect _lastBoundingBox;

    /// <summary>The visible part last sent to the hosted window, relative to its left top corner, or empty when all of it shows.</summary>
    private Rect _lastClip;

    /// <summary>Records that the hosted window is shown.</summary>
    private bool _isChildShown;

    /// <summary>Records that <see cref="_lastBoundingBox"/> was sent to the hosted window.</summary>
    private bool _hasBoundingBox;

    /// <summary>Records that the element handlers of the hosted window are subscribed.</summary>
    private bool _hasElementHandlers;

    /// <summary>The window being shown whose native window the hosted window waits for, or null.</summary>
    private Window? _awaitedWindow;

    /// <summary>Updates the hosted window to the position, size, clip and visibility of this element.</summary>
    public void UpdateWindowPos()
    {
        if (_isDisposed || _hwnd == 0 || _site is not { } site)
        {
            return;
        }

        if (!TryReadPlacement(out var bounds, out var clip))
        {
            ShowChild(site, false);
            return;
        }

        if (!_hasBoundingBox || _lastBoundingBox != bounds)
        {
            _lastBoundingBox = bounds;
            _hasBoundingBox = true;
            OnWindowPositionChanged(bounds);
        }

        ApplyClip(site, bounds, clip);
        ShowChild(site, HasArea(bounds) && HasArea(clip));
    }

    /// <summary>Sends the bounding box to the hosted window. This is what <see cref="OnWindowPositionChanged"/> does unless a derived class overrides it.</summary>
    /// <param name="boundingBox">The bounding box of the element in device pixels, relative to the left top corner of the client area of the host window.</param>
    internal void PlaceChild(Rect boundingBox)
    {
        if (_isDisposed || _hwnd == 0 || _site is not { } site)
        {
            return;
        }

        site.SetChildBounds(_hwnd, (int)boundingBox.X, (int)boundingBox.Y, (int)boundingBox.Width, (int)boundingBox.Height);
    }

    /// <summary>Works out the size of the element: the size the hosted window was created with, limited by the available size.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size of the element.</returns>
    internal Size MeasureChild(Size availableSize)
    {
        if (!BuildsNativeWindow)
        {
            return new(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, double.IsFinite(availableSize.Height) ? availableSize.Height : 0);
        }

        return Handle == 0 ? default : new(Math.Min(_desiredSize.Width, availableSize.Width), Math.Min(_desiredSize.Height, availableSize.Height));
    }

    /// <summary>Tells whether a rectangle covers any pixels.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns><see langword="true"/> if width and height are positive.</returns>
    private static bool HasArea(Rect rect) => rect.Width > 0 && rect.Height > 0;

    /// <summary>Gets the hosting site of the native window of the presentation source of an element: the host of a shown <see cref="Window"/> or the window of an <see cref="HwndSource"/>.</summary>
    /// <param name="source">The presentation source, or null.</param>
    /// <returns>The site, or null when the source has no native window that carries child windows.</returns>
    private static INativeChildWindowHost? FindSite(PresentationSource? source) => source switch
    {
        { RootVisual: Window { NativeHost: INativeChildWindowHost { SupportsNativeChildWindows: true } site } } => site,
        HwndSource { NativeWindow: INativeChildWindowHost { SupportsNativeChildWindows: true } site } => site,
        _ => null,
    };

    /// <summary>Raises the exception for a hosted window that does not fit its parent.</summary>
    /// <param name="result">The result of the attach.</param>
    private static void ThrowForAttach(NativeChildAttachResult result)
    {
        var message = result switch
        {
            NativeChildAttachResult.NotAWindow => "BuildWindowCore failed to return the hosted child window handle.",
            NativeChildAttachResult.NotAChildWindow => "Hosted HWND must be a child window.",
            NativeChildAttachResult.WrongParent => "Hosted HWND must be a child window of the specified parent.",
            _ => null,
        };
        if (message is not null)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Builds the window when the source gives the element a parent window, moves it to a new parent, or hides it when there is no parent.</summary>
    private void BuildOrReparentWindow()
    {
        if (_isBuildingWindow || _isDisposed || !BuildsNativeWindow)
        {
            return;
        }

        _isBuildingWindow = true;
        try
        {
            var site = FindSite(PresentationSource.FromVisual(this));
            var parent = site?.ChildParentHandle ?? 0;
            if (site is not null && parent != 0)
            {
                PlaceWindow(site, parent);
            }
            else if (_hwnd != 0 && _site is not null)
            {
                ParkWindow();
            }
        }
        finally
        {
            _isBuildingWindow = false;
        }
    }

    /// <summary>Builds the window under a parent, or moves the window that exists to it.</summary>
    /// <param name="site">The presentation host that carries the parent window.</param>
    /// <param name="parent">The handle of the parent window.</param>
    private void PlaceWindow(INativeChildWindowHost site, nint parent)
    {
        if (_hwnd == 0)
        {
            BuildWindow(site, parent);
            SubscribeElementHandlers();
            return;
        }

        if (ReferenceEquals(_site, site))
        {
            return;
        }

        _site?.DetachChildWindow(_hwnd);
        ThrowForAttach(site.AttachChildWindow(_hwnd, SubclassWndProc));
        _site = site;
        ResetPlacement();
        UpdateWindowPos();
    }

    /// <summary>Hides the window and takes it away from its parent so a later source can adopt it.</summary>
    private void ParkWindow()
    {
        _site?.DetachChildWindow(_hwnd);
        _site = null;
        ResetPlacement();
    }

    /// <summary>Forgets what was sent to the hosted window, so the next update sends everything.</summary>
    private void ResetPlacement()
    {
        _hasBoundingBox = false;
        _isChildShown = false;
        _lastClip = Rect.Empty;
    }

    /// <summary>Asks the derived class for the window and attaches it.</summary>
    /// <param name="site">The presentation host that carries the parent window.</param>
    /// <param name="parent">The handle of the parent window.</param>
    private void BuildWindow(INativeChildWindowHost site, nint parent)
    {
        _hwnd = BuildWindowCore(new(null, parent)).Handle;
        if (_hwnd == 0)
        {
            throw new InvalidOperationException("BuildWindowCore failed to return the hosted child window handle.");
        }

        ThrowForAttach(site.AttachChildWindow(_hwnd, SubclassWndProc));
        _site = site;
        ResetPlacement();
        site.SetChildVisible(_hwnd, false);
        ReadDesiredSize(site);
        InvalidateMeasure();
    }

    /// <summary>Takes the size of the new window as the desired size, in device independent units.</summary>
    /// <param name="site">The presentation host that carries the window.</param>
    private void ReadDesiredSize(INativeChildWindowHost site)
    {
        if (!site.TryGetChildSize(_hwnd, out var width, out var height))
        {
            _desiredSize = default;
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        _desiredSize = new(width / dpi.DpiScaleX, height / dpi.DpiScaleY);
    }

    /// <summary>Subscribes the element events that keep the window in step with the element, once.</summary>
    private void SubscribeElementHandlers()
    {
        if (_hasElementHandlers)
        {
            return;
        }

        _hasElementHandlers = true;
        LayoutUpdated += OnLayoutUpdated;
        IsEnabledChanged += OnEnabledChanged;
        IsVisibleChanged += OnVisibleChanged;
    }

    /// <summary>Unsubscribes the element events.</summary>
    private void UnsubscribeElementHandlers()
    {
        if (!_hasElementHandlers)
        {
            return;
        }

        _hasElementHandlers = false;
        LayoutUpdated -= OnLayoutUpdated;
        IsEnabledChanged -= OnEnabledChanged;
        IsVisibleChanged -= OnVisibleChanged;
    }

    /// <summary>Destroys the hosted window, on the thread of the dispatcher.</summary>
    private void DestroyWindow()
    {
        if (_hwnd == 0)
        {
            return;
        }

        if (!CheckAccess())
        {
            _ = Dispatcher.BeginInvoke(DestroyWindow, DispatcherPriority.Normal);
            return;
        }

        var hwnd = _hwnd;
        var site = _site;
        _hwnd = 0;
        _site = null;
        UnsubscribeElementHandlers();
        site?.DetachChildWindow(hwnd);
        DestroyWindowCore(new(this, hwnd));
    }

    /// <summary>Handles a change of the presentation source: registers with the keyboard site of the new source and moves the hosted window.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The event data.</param>
    private void OnSourceChanged(object sender, SourceChangedEventArgs e)
    {
        UpdateKeyboardSite();
        SubscribeElementHandlers();
        BuildOrReparentWindow();
        AwaitShownWindow();
    }

    /// <summary>Waits for a window that is being shown to show its native window, when the source was set before the window had one to build or adopt the hosted window.</summary>
    /// <remarks>A window lays out its content before it shows its native window, and a settled layout raises no LayoutUpdated, as in WPF.</remarks>
    private void AwaitShownWindow()
    {
        if (_awaitedWindow is { } previous)
        {
            _awaitedWindow = null;
            previous.ContentRendered -= OnAwaitedWindowRendered;
        }

        if (_isDisposed || (_hwnd != 0 && _site is not null) || !BuildsNativeWindow || PresentationSource.FromVisual(this)?.RootVisual is not Window { HasShownHost: false } window)
        {
            return;
        }

        _awaitedWindow = window;
        window.ContentRendered += OnAwaitedWindowRendered;
    }

    /// <summary>Builds the hosted window once the window that was being shown shows its native window.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The event data.</param>
    private void OnAwaitedWindowRendered(object? sender, EventArgs e)
    {
        if (_awaitedWindow is { } window)
        {
            _awaitedWindow = null;
            window.ContentRendered -= OnAwaitedWindowRendered;
        }

        BuildOrReparentWindow();
    }

    /// <summary>Updates the hosted window after layout, or builds it when the native window of the source was not ready at the time the source changed.</summary>
    /// <param name="sender">The layout manager.</param>
    /// <param name="e">The event data.</param>
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (_hwnd == 0 || _site is null)
        {
            BuildOrReparentWindow();
            return;
        }

        UpdateWindowPos();
    }

    /// <summary>Passes the enabled state of the element to the hosted window.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The event data.</param>
    private void OnEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_isDisposed || _hwnd == 0)
        {
            return;
        }

        _site?.SetChildEnabled(_hwnd, (bool)e.NewValue);
    }

    /// <summary>Shows or hides the hosted window with the element.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The event data.</param>
    private void OnVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_isDisposed || _hwnd == 0 || _site is not { } site)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            UpdateWindowPos();
            return;
        }

        ShowChild(site, false);
    }

    /// <summary>Shows or hides the hosted window if that is not its state.</summary>
    /// <param name="site">The presentation host that carries the window.</param>
    /// <param name="shown">Whether the window is to be shown.</param>
    private void ShowChild(INativeChildWindowHost site, bool shown)
    {
        if (_isChildShown == shown)
        {
            return;
        }

        _isChildShown = shown;
        site.SetChildVisible(_hwnd, shown);
    }

    /// <summary>Sends the visible part of the hosted window if it changed.</summary>
    /// <param name="site">The presentation host that carries the window.</param>
    /// <param name="bounds">The bounding box in device pixels.</param>
    /// <param name="clip">The part of the bounding box the ancestors leave visible, in the coordinates of the bounding box.</param>
    private void ApplyClip(INativeChildWindowHost site, Rect bounds, Rect clip)
    {
        var all = clip.X <= 0 && clip.Y <= 0 && clip.Width >= bounds.Width && clip.Height >= bounds.Height;
        var requested = all ? Rect.Empty : clip;
        if (requested == _lastClip)
        {
            return;
        }

        _lastClip = requested;
        if (all)
        {
            site.ClearChildClip(_hwnd);
            return;
        }

        if (clip.Width <= 0 || clip.Height <= 0)
        {
            return;
        }

        site.SetChildClip(_hwnd, (int)clip.X, (int)clip.Y, (int)clip.Width, (int)clip.Height);
    }

    /// <summary>Reads the placement of the element when it is visible and has a position.</summary>
    /// <param name="bounds">Receives the bounding box in device pixels.</param>
    /// <param name="clip">Receives the visible part, relative to the left top corner of the bounding box.</param>
    /// <returns><see langword="true"/> if the element is visible and has a position.</returns>
    private bool TryReadPlacement(out Rect bounds, out Rect clip)
    {
        bounds = default;
        clip = default;
        return PresentationSource.FromVisual(this)?.RootVisual is Visual root && IsShownIn(root) && TryGetAssignedBounds(root, out bounds, out clip);
    }

    /// <summary>Tells whether the element shows under a root visual. Only a window marks its content as visible, so the content of an <see cref="HwndSource"/> is checked up to its root.</summary>
    /// <param name="root">The root visual of the presentation source.</param>
    /// <returns><see langword="true"/> if the element is visible, or each element up to the root of an <see cref="HwndSource"/> has <see cref="Visibility.Visible"/>.</returns>
    private bool IsShownIn(Visual root)
    {
        if (IsVisible)
        {
            return true;
        }

        if (PresentationSource.FromVisual(this) is not HwndSource)
        {
            return false;
        }

        for (var visual = (Visual?)this; visual is not null; visual = VisualTreeHelper.GetParent(visual) as Visual)
        {
            if (visual is UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }

            if (ReferenceEquals(visual, root))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Works out where layout put the element, in device pixels of the client area, and which part the ancestors leave visible.</summary>
    /// <param name="root">The root visual of the presentation source.</param>
    /// <param name="bounds">Receives the bounding box in device pixels.</param>
    /// <param name="clip">Receives the visible part, relative to the left top corner of the bounding box.</param>
    /// <returns><see langword="true"/> if the element has a position.</returns>
    private bool TryGetAssignedBounds(Visual root, out Rect bounds, out Rect clip)
    {
        bounds = default;
        clip = default;
        if (!IsDescendantOf(root))
        {
            return false;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        var toRoot = TransformToAncestor(root);
        bounds = HwndHostGeometry.ToDevice(toRoot.TransformBounds(new(RenderSize)), dpi.DpiScaleX, dpi.DpiScaleY);
        var visible = bounds;
        for (var ancestor = VisualTreeHelper.GetParent(this) as Visual; ancestor is not null; ancestor = VisualTreeHelper.GetParent(ancestor) as Visual)
        {
            if (VisualTreeHelper.GetClip(ancestor) is not { } geometry)
            {
                continue;
            }

            var inRoot = ReferenceEquals(ancestor, root) ? geometry.Bounds : ancestor.TransformToAncestor(root).TransformBounds(geometry.Bounds);
            visible = HwndHostGeometry.Intersect(visible, HwndHostGeometry.ToDevice(inRoot, dpi.DpiScaleX, dpi.DpiScaleY));
        }

        clip = HwndHostGeometry.RelativeTo(visible, bounds);
        return true;
    }
}

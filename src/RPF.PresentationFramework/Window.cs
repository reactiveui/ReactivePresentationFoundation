// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows;

/// <summary>Provides window behavior.</summary>
public partial class Window : ContentControl
{
    /// <summary>The initial client width before an explicit size is assigned.</summary>
    private const int DefaultClientWidth = 800;

    /// <summary>The initial client height before an explicit size is assigned.</summary>
    private const int DefaultClientHeight = 600;

    /// <summary>Stores owned windows.</summary>
    private readonly WindowCollection _ownedWindows = new();

    /// <summary>Stores the host.</summary>
    private RPF.Presentation.IWindowHost? _host;

    /// <summary>The latest native client size used for presentation-root layout.</summary>
    private Size? _clientLayoutSize;

    /// <summary>The outer dimensions paired with the latest native client layout.</summary>
    private Size? _nativeOuterLayoutSize;

    /// <summary>Tracks whether a newer client layout is waiting to be applied.</summary>
    private bool _clientLayoutPending;

    /// <summary>Serializes client-size updates across property and layout callbacks.</summary>
    private bool _updatingClientLayout;

    /// <summary>The native dimension currently being published to the corresponding property.</summary>
    private (DependencyProperty Property, double Value)? _publishingClientDimension;

    /// <summary>Retires the presentation source that presents this window while its native host is attached.</summary>
    private Action? _retirePresentationSource;

    /// <summary>Guards host creation against reentrant Show callbacks.</summary>
    private bool _showInProgress;

    /// <summary>Records whether the native source initialization notification has been raised.</summary>
    private bool _sourceInitialized;

    /// <summary>Retains host retirement without independently rooting the Window visual tree.</summary>
    private DispatcherHostRegistration? _dispatcherShutdownRegistration;

    /// <summary>Stores the application that registered the window.</summary>
    private Application? _application;

    /// <summary>Stores the owning window.</summary>
    private Window? _owner;

    /// <summary>Stores the borrowed native owner handle shared by interop helpers.</summary>
    private IntPtr _ownerHandle;

    /// <summary>Stores whether close has been accepted and the window can no longer reopen.</summary>
    private bool _closed;

    /// <summary>Guards cleanup while user notifications can request another close.</summary>
    private bool _closeInProgress;

    /// <summary>Stores whether every mandatory close phase has been attempted.</summary>
    private bool _closeCompleted;

    /// <summary>Tracks a normal Closing callback that can request mandatory application shutdown.</summary>
    private bool _closingInProgress;

    /// <summary>Prevents repeated presentation disconnect notifications during close recovery.</summary>
    private bool _presentationDisconnectAttempted;

    /// <summary>Prevents repeated Closed notifications after a callback throws or reenters cleanup.</summary>
    private bool _closedNotificationAttempted;

    /// <summary>Initializes the default window navigation scope.</summary>
    static Window()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Window), new FrameworkPropertyMetadata(typeof(Window)));
        VisibilityProperty.OverrideMetadata(typeof(Window), new FrameworkPropertyMetadata(Visibility.Collapsed));
        IsTabStopProperty.OverrideMetadata(typeof(Window), new FrameworkPropertyMetadata(false));
        Input.FocusManager.IsFocusScopeProperty.OverrideMetadata(typeof(Window), new FrameworkPropertyMetadata(true));
        Input.KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(Window), new FrameworkPropertyMetadata(Input.KeyboardNavigationMode.Cycle));
        Input.KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(typeof(Window), new FrameworkPropertyMetadata(Input.KeyboardNavigationMode.Cycle));
        Input.KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(Window), new FrameworkPropertyMetadata(Input.KeyboardNavigationMode.Cycle));
        RegisterPanningFeedbackHandlers();
    }

    /// <summary>Initializes a new instance of the <see cref="Window"/> class.</summary>
    public Window()
    {
        SetValue(IWindowServiceProperty, (IWindowService)this);
        Width = DefaultClientWidth;
        Height = DefaultClientHeight;
        Invalidated += HandleInvalidated;
    }

    /// <summary>Notifies subscribers when the closed changes.</summary>
    public event EventHandler? Closed;

    /// <summary>Occurs when the native source for this window is initialized.</summary>
    public event EventHandler? SourceInitialized;

    /// <summary>Notifies internal lifetime owners as soon as closing is committed.</summary>
    internal event EventHandler? CloseCommitted;

    /// <summary>Notifies native lifetime owners before this window's presentation source is retired.</summary>
    internal event EventHandler? NativeSourceRetiring;

    /// <summary>Gets the windows owned by this window.</summary>
    public WindowCollection OwnedWindows => _ownedWindows;

    /// <summary>Gets or sets the owner that closes this window when it closes.</summary>
    [DefaultValue(null)]
    public Window? Owner
    {
        get => _owner;
        set => SetOwner(value);
    }

    /// <summary>Gets the native host.</summary>
    public object? NativeHost => _host;

    /// <summary>Gets the current native client layout size, when one has been supplied.</summary>
    internal Size? ClientLayoutSize => _clientLayoutSize;

    /// <summary>Gets whether the window has committed to closing.</summary>
    internal bool IsCloseCommitted => _closed;

    /// <inheritdoc/>
    internal override bool IsPresentationRoot => _host is not null || (!_closed && base.IsPresentationRoot);

    /// <summary>Shows the window while its owner dispatcher remains live.</summary>
    public void Show()
    {
        VerifyAccess();
        VerifyCanShow();
        VerifyShowConsistency();
        if (_showInProgress)
        {
            return;
        }

        _showInProgress = true;
        try
        {
            Visibility = Visibility.Visible;
            if (Application.CurrentOrNull?.IsApplicationShutdownAdmitted == true || _closed || (_host is not null && _retirePresentationSource is not null))
            {
                return;
            }

            ShowCore();
        }
        finally
        {
            _showInProgress = false;
        }
    }

    /// <summary>Performs the close operation.</summary>
    public void Close()
    {
        VerifyAccess();
        CloseCore(false);
    }

    /// <summary>Performs the set client size operation.</summary>
    /// <param name = "size">The size value.</param>
    public void SetClientSize(Size size)
    {
        VerifyAccess();
        SetClientSizeCore(size, GetNativeOuterLayoutSize());
    }

    /// <summary>Performs the pump host operation.</summary>
    internal void PumpHost()
    {
        _host?.Pump();
        SynchronizeNativeWindowState();
        SynchronizeNativePosition();
        TrackRestoreBounds();
        if (_host?.IsOpen != false)
        {
            return;
        }

        CloseForShutdown();
    }

    /// <summary>Closes regardless of cancellation during owner or application shutdown.</summary>
    internal void CloseForShutdown() => CloseCore(true);

    /// <summary>Gets the stored native owner on the window's dispatcher.</summary>
    /// <returns>The borrowed owner handle.</returns>
    internal IntPtr GetOwnerHandle()
    {
        VerifyAccess();
        return _ownerHandle;
    }

    /// <summary>Updates native ownership requested through window interop.</summary>
    /// <param name="ownerHandle">The borrowed native owner handle.</param>
    internal void SetInteropOwnerHandle(IntPtr ownerHandle)
    {
        VerifyAccess();
        SetOwnerHandle(ownerHandle, true);
    }

    /// <summary>Creates an unshown native host when the registered platform supports one.</summary>
    internal void EnsureNativeHost()
    {
        VerifyAccess();
        VerifyCanShow();
        if (_closingInProgress)
        {
            throw new InvalidOperationException("A window cannot create a native source while it is closing.");
        }

        if (_host is not null || RPF.Presentation.PresentationRuntime.HostFactory is not RPF.Presentation.IHiddenWindowHostFactory factory)
        {
            return;
        }

        var host = factory.CreateHidden(this);
        if (host is null)
        {
            return;
        }

        var attached = false;
        try
        {
            VerifyCanShow();
            attached = true;
            AttachHost(host);
        }
        catch (Exception exception)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            if (attached)
            {
                CaptureCleanup(CloseForShutdown, ref failure);
            }
            else
            {
                CaptureCleanup(host.Dispose, ref failure);
            }

            failure?.Throw();
        }

        NotifySourceInitialized();
    }

    /// <summary>Raises the <see cref="SourceInitialized"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSourceInitialized(EventArgs e) => SourceInitialized?.Invoke(this, e);

    /// <summary>Raises the <see cref="Closed"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnClosed(EventArgs e) => Closed?.Invoke(this, e);

    /// <summary>Creates the automation peer for this window.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.WindowAutomationPeer(this);

    /// <inheritdoc />
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (ReferenceEquals(e.Property, TemplateProperty) || ReferenceEquals(e.Property, FlowDirectionProperty))
        {
            QueueChromeFixup();
            return;
        }

        if (!ReferenceEquals(e.Property, WidthProperty) && !ReferenceEquals(e.Property, HeightProperty))
        {
            return;
        }

        RequestNativeDimension(e);
    }

    /// <summary>Reads a managed owner's current borrowed native handle.</summary>
    /// <param name="owner">The managed owner, if any.</param>
    /// <returns>The current handle or zero.</returns>
    private static IntPtr GetOwnerWindowHandle(Window? owner) =>
        owner?._host is RPF.Presentation.IWin32WindowHost { IsOpen: true } host ? host.WindowHandle : IntPtr.Zero;

    /// <summary>Checks whether an owner has a usable presentation or native handle.</summary>
    /// <param name="owner">The prospective owner.</param>
    /// <returns>Whether ownership can be assigned.</returns>
    private static bool CanUseOwner(Window? owner) => owner?.IsVisible != false || GetOwnerWindowHandle(owner) != IntPtr.Zero;

    /// <summary>Checks that a reported layout size is finite and not empty.</summary>
    /// <param name="size">The reported size.</param>
    /// <returns>Whether the size is valid.</returns>
    private static bool IsFiniteLayoutSize(Size size) =>
        !size.IsEmpty && double.IsFinite(size.Width) && double.IsFinite(size.Height);

    /// <summary>Attempts one cleanup operation while preserving the first failure.</summary>
    /// <param name="cleanup">The independent cleanup operation.</param>
    /// <param name="failure">The first captured failure, when any.</param>
    private static void CaptureCleanup(Action cleanup, ref System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception)
        {
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Reads normal outer dimensions when the host can report them.</summary>
    /// <returns>The native outer size, or null when unavailable.</returns>
    private Size? GetNativeOuterLayoutSize()
    {
        if (WindowState != WindowState.Normal || RPF.Presentation.PopupPresentationRuntime.TryGetPopupBounds(this, out _) ||
            _host is not RPF.Presentation.IWindowPlacementHost placement ||
            !placement.TryGetNativeBounds(out var bounds) || bounds.IsEmpty)
        {
            return null;
        }

        var size = new Size(bounds.Width, bounds.Height);
        return IsFiniteLayoutSize(size) ? size : null;
    }

    /// <summary>Forwards application dimension changes to the native host.</summary>
    /// <param name="e">The effective property change.</param>
    private void RequestNativeDimension(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsValueChange || _host is not RPF.Presentation.IWindowResizeHost resizeHost ||
            e.NewValue is not double value || !double.IsFinite(value) || !Equals(GetValue(e.Property), value))
        {
            return;
        }

        if (IsClientDimensionPublication(e.Property, value) || IsDeferredUntilRestore(e.Property, value))
        {
            return;
        }

        if (ReferenceEquals(e.Property, WidthProperty))
        {
            resizeHost.RequestSize(value, double.NaN);
        }
        else if (ReferenceEquals(e.Property, HeightProperty))
        {
            resizeHost.RequestSize(double.NaN, value);
        }
    }

    /// <summary>
    /// Records a dimension that the application set while the window is minimized or maximized in the restore bounds, and tells whether the host
    /// cannot keep it for the restore, in which case the window sends it when it is restored and the property holds it until then.
    /// </summary>
    /// <param name="property">The changed property.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Whether the request to the host waits for the restore.</returns>
    private bool IsDeferredUntilRestore(DependencyProperty property, double value)
    {
        if (IsNativeStateNormal)
        {
            return false;
        }

        UpdateRestoreBounds(property, value);
        return !HostReportsRestoreBounds;
    }

    /// <summary>Determines whether a change came from the native geometry currently being published.</summary>
    /// <param name="property">The changed property.</param>
    /// <param name="value">The published value.</param>
    /// <returns>Whether this is the matching native publication.</returns>
    private bool IsClientDimensionPublication(DependencyProperty property, double value) =>
        _publishingClientDimension is { } publication && ReferenceEquals(publication.Property, property) &&
        BitConverter.DoubleToInt64Bits(publication.Value) == BitConverter.DoubleToInt64Bits(value);

    /// <summary>Accepts a cancelable close or completes mandatory close without recursive notifications.</summary>
    /// <param name="force">Whether cancellation is ignored.</param>
    /// <param name="raiseClosing">Whether the closing event is raised.</param>
    private void CloseCore(bool force, bool raiseClosing = true)
    {
        VerifyAccess();
        if (IsCloseBlocked(force))
        {
            return;
        }

        RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).VerifyNoPresentingDialogs(this);
        _application?.VerifyWindowCloseAllowed(this);
        if (force)
        {
            CloseCommittedCore(raiseClosing && !_closingInProgress && !_closed);
            return;
        }

        if (!CanClose(false, raiseClosing) || _closed)
        {
            return;
        }

        RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).VerifyNoPresentingDialogs(this);
        _application?.VerifyWindowCloseAllowed(this);
        CloseCommittedCore(false);
    }

    /// <summary>Completes each accepted close phase despite callback failures, retaining the first exception.</summary>
    /// <param name="raiseClosing">Whether mandatory close needs a Closing notification.</param>
    private void CloseCommittedCore(bool raiseClosing)
    {
        _closed = true;
        _closeInProgress = true;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            CaptureCleanup(() => CloseCommitted?.Invoke(this, EventArgs.Empty), ref failure);
            if (raiseClosing)
            {
                CaptureCleanup(() => _ = CanClose(true, true), ref failure);
            }

            foreach (Window owned in _ownedWindows.Snapshot())
            {
                CaptureCleanup(() => owned.CloseCore(true, false), ref failure);
            }

            var application = RetirePresentation(ref failure);

            if (!_closedNotificationAttempted)
            {
                _closedNotificationAttempted = true;
                CaptureCleanup(() => OnClosed(EventArgs.Empty), ref failure);
            }

            CaptureCleanup(() => application?.UnregisterWindow(this), ref failure);
            _closeCompleted = true;
        }
        finally
        {
            _closeInProgress = false;
        }

        failure?.Throw();
    }

    /// <summary>Raises the cancellation event when requested.</summary>
    /// <param name="force">Whether cancellation is ignored.</param>
    /// <param name="raiseClosing">Whether the event is raised.</param>
    /// <returns>Whether close can continue.</returns>
    private bool CanClose(bool force, bool raiseClosing)
    {
        if (!raiseClosing)
        {
            return true;
        }

        var closing = new CancelEventArgs();
        _closingInProgress = true;
        try
        {
            OnClosing(closing);
            return force || !closing.Cancel;
        }
        finally
        {
            _closingInProgress = false;
        }
    }

    /// <summary>Checks whether a completed, active, or normal unaccepted close must stop.</summary>
    /// <param name="force">Whether accepted but incomplete cleanup may resume.</param>
    /// <returns>Whether this close request must return without changing state.</returns>
    private bool IsCloseBlocked(bool force) => _closeCompleted || _closeInProgress || (!force && (_closed || _closingInProgress));

    /// <summary>Validates and records a window owner.</summary>
    /// <param name="value">The new owner.</param>
    private void SetOwner(Window? value)
    {
        VerifyAccess();
        value?.VerifyAccess();
        if (value is not null && (_closed || value._closed))
        {
            throw new InvalidOperationException("Closed windows cannot acquire or provide window ownership.");
        }

        for (var ancestor = value; ancestor is not null; ancestor = ancestor._owner)
        {
            if (ReferenceEquals(ancestor, this))
            {
                throw new ArgumentException("Window ownership cannot contain a cycle.", nameof(value));
            }
        }

        if (!CanUseOwner(value))
        {
            throw new InvalidOperationException("An owner must have a native handle or be shown before ownership is assigned.");
        }

        _owner?._ownedWindows.Remove(this);
        _owner = value;
        _owner?._ownedWindows.Add(this);
        SetOwnerHandle(GetOwnerWindowHandle(value), false);
    }

    /// <summary>Stores an owner and applies it to an existing native source.</summary>
    /// <param name="ownerHandle">The borrowed native owner handle.</param>
    /// <param name="clearManagedOwner">Whether an incompatible managed owner is detached.</param>
    private void SetOwnerHandle(IntPtr ownerHandle, bool clearManagedOwner)
    {
        if (_ownerHandle == IntPtr.Zero && ownerHandle == IntPtr.Zero)
        {
            return;
        }

        _ownerHandle = ownerHandle;
        if (_host is null)
        {
            return;
        }

        if (_host is RPF.Presentation.IWin32WindowOwnerHost ownerHost)
        {
            ownerHost.SetOwner(ownerHandle);
        }

        if (!clearManagedOwner || _owner is null || GetOwnerWindowHandle(_owner) == ownerHandle)
        {
            return;
        }

        _owner._ownedWindows.Remove(this);
        _owner = null;
    }

    /// <summary>Queues the latest client layout with its corresponding outer dimensions.</summary>
    /// <param name="size">The client area.</param>
    /// <param name="outerSize">The native outer dimensions when available.</param>
    private void SetClientSizeCore(Size size, Size? outerSize)
    {
        if (!IsFiniteLayoutSize(size) || (outerSize is { } outer && !IsFiniteLayoutSize(outer)))
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        if (ShouldIgnoreClientLayout(size, outerSize))
        {
            return;
        }

        _clientLayoutSize = size;
        _nativeOuterLayoutSize = outerSize;
        _clientLayoutPending = true;
        if (_updatingClientLayout)
        {
            return;
        }

        _updatingClientLayout = true;
        try
        {
            DrainClientLayouts();
        }
        catch
        {
            InvalidateMeasure();
            throw;
        }
        finally
        {
            _updatingClientLayout = false;
        }
    }

    /// <summary>Checks whether a native layout repeats the current or requested geometry.</summary>
    /// <param name="size">The reported client area.</param>
    /// <param name="outerSize">The reported outer size, when available.</param>
    /// <returns>Whether no layout update is required.</returns>
    private bool ShouldIgnoreClientLayout(Size size, Size? outerSize)
    {
        var sameOuter = _nativeOuterLayoutSize == outerSize;
        return (!IsInitialContentGeometry(size, outerSize) && IsSizeToContentEcho(size) && sameOuter) ||
            (_updatingClientLayout && _clientLayoutSize == size && sameOuter);
    }

    /// <summary>Recognizes the first framed client report for a one-axis content request.</summary>
    /// <param name="size">The reported client size.</param>
    /// <param name="outerSize">The reported outer size.</param>
    /// <returns>Whether only the fixed axis acquired a native frame.</returns>
    private bool IsInitialContentGeometry(Size size, Size? outerSize)
    {
        if (_nativeOuterLayoutSize is not null || outerSize is not { } outer || _sizeToContentRequested is not { } requested)
        {
            return false;
        }

        return SizeToContent switch
        {
            SizeToContent.Width => Math.Abs(size.Width - requested.Width) < NativeSizeTolerance && Math.Abs(outer.Height - Height) < NativeSizeTolerance,
            SizeToContent.Height => Math.Abs(size.Height - requested.Height) < NativeSizeTolerance && Math.Abs(outer.Width - Width) < NativeSizeTolerance,
            _ => false,
        };
    }

    /// <summary>Applies the latest client request after any reentrant property or layout callbacks.</summary>
    private void DrainClientLayouts()
    {
        while (_clientLayoutPending && !_closed)
        {
            _clientLayoutPending = false;
            var requested = _nativeOuterLayoutSize ?? _clientLayoutSize!.Value;
            InvalidateMeasure();
            SetClientDimension(WidthProperty, requested.Width);
            if (_clientLayoutPending)
            {
                continue;
            }

            SetClientDimension(HeightProperty, requested.Height);
            if (_clientLayoutPending)
            {
                continue;
            }

            LayoutClientSurface();
            if (!_clientLayoutPending && !_closed)
            {
                UpdateLayout();
            }
        }
    }

    /// <summary>Publishes a native dimension without treating it as an application resize request.</summary>
    /// <param name="property">The dimension property.</param>
    /// <param name="value">The client dimension.</param>
    private void SetClientDimension(DependencyProperty property, double value)
    {
        var previous = _publishingClientDimension;
        _publishingClientDimension = (property, value);
        try
        {
            SetValue(property, value);
        }
        finally
        {
            _publishingClientDimension = previous;
        }
    }

    /// <summary>Accepts the current host client size before the dispatcher flushes retained layout requests.</summary>
    private void LayoutClientSurface()
    {
        var width = Width;
        var height = Height;
        var size = _clientLayoutSize ?? new Size(double.IsNaN(width) ? ActualWidth : width, double.IsNaN(height) ? ActualHeight : height);
        size = ApplySizeToContent(size);
        Measure(size);
        Arrange(new(default(Point), size));
    }

    /// <summary>Completes initial layout before applying client sizes requested by its callbacks.</summary>
    private void LayoutInitialClientSurface()
    {
        if (_updatingClientLayout)
        {
            LayoutClientSurface();
            UpdateLayout();
            return;
        }

        _updatingClientLayout = true;
        try
        {
            LayoutClientSurface();
            UpdateLayout();
            if (!_closed)
            {
                DrainClientLayouts();
            }
        }
        finally
        {
            _updatingClientLayout = false;
        }
    }

    /// <summary>Acquires one real host and preserves the original show failure through mandatory cleanup.</summary>
    private void ShowCore()
    {
        VerifyCanShow();
        var host = AcquireHost(out var prepared);

        var attached = _host is not null;
        var notifyingSource = false;
        try
        {
            VerifyCanShow();
            if (!attached)
            {
                attached = true;
                AttachHost(host);
                if (prepared)
                {
                    notifyingSource = true;
                    NotifySourceInitialized();
                    notifyingSource = false;
                }
            }

            if (_closed)
            {
                return;
            }

            if (!PrepareShowPresentationSource())
            {
                return;
            }

            host.Topmost = Topmost;
            if (_closed)
            {
                return;
            }

            host.Show();
            if (!_closed)
            {
                ApplyShownState(host);
                SynchronizeNativePosition();
                RegisterAutomationRoot();
                notifyingSource = true;
                NotifySourceInitialized();
                notifyingSource = false;
                SetPresentationConnected(true);
                notifyingSource = true;
                NotifyContentRendered();
                notifyingSource = false;
            }

            _host?.Invalidate();
        }
        catch (Exception exception) when (!notifyingSource)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            CaptureCleanup(CloseForShutdown, ref failure);
            if (!attached)
            {
                CaptureCleanup(host.Dispose, ref failure);
            }

            failure?.Throw();
        }
    }

    /// <summary>Completes layout and publishes the presentation source if reentrant callbacks leave the window open.</summary>
    /// <returns>Whether the acquired host may continue showing.</returns>
    private bool PrepareShowPresentationSource()
    {
        // The default font of a window that is shown is the one the desktop has now, not the one it had when the framework started.
        CoerceSystemFonts();
        InitializeSubtree(this);
        LayoutInitialClientSurface();
        if (_closed && !Dispatcher.HasShutdownStarted)
        {
            return false;
        }

        VerifyCanShow();
        _retirePresentationSource = new WindowPresentationSource(this).Dispose;
        UpdateIsVisibleCache();
        return !_closed;
    }

    /// <summary>Acquires the existing, prepared, or new host for a show request.</summary>
    /// <param name="prepared">Whether a hidden host was newly prepared.</param>
    /// <returns>The host to show.</returns>
    private RPF.Presentation.IWindowHost AcquireHost(out bool prepared)
    {
        prepared = false;
        if (_host is not null)
        {
            return _host;
        }

        SystemMetrics.Apply();
        var factory = RPF.Presentation.PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Register a presentation host factory before showing a window.");
        var host = (factory as RPF.Presentation.IHiddenWindowHostFactory)?.CreateHidden(this);
        prepared = host is not null;
        return host ?? factory.Create(this);
    }

    /// <summary>Attaches a host and registers its mandatory lifetime cleanup.</summary>
    /// <param name="host">The host owned by this window.</param>
    private void AttachHost(RPF.Presentation.IWindowHost host)
    {
        _host = host;
        _dispatcherShutdownRegistration = new(this, host);
        _application = Application.CurrentOrNull;
        _application?.RegisterWindow(this);
        if (_ownerHandle == IntPtr.Zero || host is not RPF.Presentation.IWin32WindowOwnerHost ownerHost)
        {
            return;
        }

        ownerHost.SetOwner(_ownerHandle);
    }

    /// <summary>Raises source initialization once, including during reentrant callbacks.</summary>
    private void NotifySourceInitialized()
    {
        if (_sourceInitialized)
        {
            return;
        }

        _sourceInitialized = true;
        ApplyFluentThemeOnSourceInitialized();
        FixupChromeTemplate();
        OnSourceInitialized(EventArgs.Empty);
    }

    /// <summary>Rejects closed windows and stopped dispatchers before creating or attaching a host.</summary>
    private void VerifyCanShow()
    {
        if (_closed)
        {
            throw new InvalidOperationException("A closed window cannot be shown again.");
        }

        if (!Dispatcher.HasShutdownStarted)
        {
            return;
        }

        throw new InvalidOperationException("A window requires a live owner dispatcher.");
    }

    /// <summary>Releases dispatcher cleanup and its retained host before invoking close callbacks.</summary>
    private void DetachDispatcherShutdown()
    {
        var registration = _dispatcherShutdownRegistration;
        _dispatcherShutdownRegistration = null;
        registration?.Detach();
    }

    /// <summary>Performs the handle invalidated operation.</summary>
    /// <param name = "sender">The sender value.</param>
    /// <param name = "args">The args value.</param>
    private void HandleInvalidated(object? sender, EventArgs args)
    {
        _host?.Invalidate();
        Dispatcher.WakePresentationLoop();
    }

    /// <summary>Owns a host shutdown backstop with a weak reference to its optional surviving Window.</summary>
    private sealed class DispatcherHostRegistration
    {
        /// <summary>Stores the actual owner dispatcher of the returned host.</summary>
        private readonly Threading.Dispatcher _dispatcher;

        /// <summary>Stores the target without retaining a host-independent visual tree.</summary>
        private readonly WeakReference<Window> _window;

        /// <summary>Retains mandatory resource retirement until shutdown or explicit close detaches it.</summary>
        private RPF.Presentation.IWindowHost? _host;

        /// <summary>Initializes a new instance of the <see cref="DispatcherHostRegistration"/> class.</summary>
        /// <param name="window">The actual target Window.</param>
        /// <param name="host">The actual host returned by its factory.</param>
        internal DispatcherHostRegistration(Window window, RPF.Presentation.IWindowHost host)
        {
            _dispatcher = window.Dispatcher;
            _window = new(window);
            _host = host;
            _dispatcher.ShutdownResources += HandleShutdown;
        }

        /// <summary>Unsubscribes and clears retained host ownership before any user callback.</summary>
        internal void Detach()
        {
            _host = null;
            _dispatcher.ShutdownResources -= HandleShutdown;
        }

        /// <summary>Closes a surviving target or directly retires the host of a collected target.</summary>
        /// <param name="sender">The owning dispatcher.</param>
        /// <param name="args">The shutdown notification.</param>
        private void HandleShutdown(object? sender, EventArgs args)
        {
            var host = _host;
            if (host is null)
            {
                return;
            }

            if (_window.TryGetTarget(out var window))
            {
                window.RetireForDispatcherShutdown();
                return;
            }

            Detach();
            host.Dispose();
        }
    }
}

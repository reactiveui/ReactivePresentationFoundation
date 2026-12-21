// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Input;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Provides rust wpf window behavior.</summary>
public sealed partial class PlatformWpfWindow : IPopupWindowHost, IWin32WindowHost, IWin32WindowOwnerHost, IWaylandDialogParentHost,
    IActiveWindowHost, IDialogOwnerFocusHost, IDialogModalHost, IDialogInputModalHost, IWindowResizeHost, ITextInputWindowHost
{
    /// <summary>The native pointer button press event kind.</summary>
    private const int PointerButtonPressed = 4;

    /// <summary>The maximum logical client-size jitter ignored between native geometry samples.</summary>
    private const double ClientGeometryTolerance = 0.000001;

    /// <summary>The native pointer leave event kind.</summary>
    private const int PointerExited = 6;

    /// <summary>The native pointer capture cancellation event kind.</summary>
    private const int PointerCanceled = 7;

    /// <summary>The native pointer motion event kind.</summary>
    private const int PointerMoved = 3;

    /// <summary>The native pointer button release event kind.</summary>
    private const int PointerButtonReleased = 5;

    /// <summary>The window dimension used when a requested size is not finite.</summary>
    private const int DefaultWindowDimension = 640;

    /// <summary>The largest dimension supported by the native window host.</summary>
    private const int MaximumWindowDimension = 8192;

    /// <summary>The version-one ordered input packet size in bytes.</summary>
    private const uint EventPacketSize = 48;

    /// <summary>The native popup configuration packet size in bytes.</summary>
    private const uint PopupPacketSize = 48;

    /// <summary>The native screen geometry packet size in bytes.</summary>
    private const uint GeometryPacketSize = 80;

    /// <summary>The native geometry version supporting local client scale.</summary>
    private const uint LocalGeometryVersion = 2;

    /// <summary>The ordered keyboard packet category.</summary>
    private const uint KeyboardCategory = 1;

    /// <summary>The ordered pointer packet category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The ordered wheel packet category.</summary>
    private const uint WheelCategory = 3;

    /// <summary>The native input overflow result.</summary>
    private const int InputQueueOverflow = -3;

    /// <summary>The native capability value for owner-relative compositor popups.</summary>
    private const int OwnerRelativePopupSupport = 2;

    /// <summary>Stores the window.</summary>
    private readonly Window _window;

    /// <summary>Supplies the platform window services.</summary>
    private readonly INativeWindowBackend _backend;

    /// <summary>Routes keyboard and focus input.</summary>
    private readonly WindowInputDispatcher _input;

    /// <summary>Stores the owner thread.</summary>
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;

    /// <summary>Coalesces redraw requests between native event-pump iterations.</summary>
    private readonly PresentationInvalidationState _presentationInvalidation = new();

    /// <summary>Stores the renderer.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>Caches pointer cancellation dispatch for this host's lifetime.</summary>
    private readonly Action<NativePointerEvent> _pointerCanceled;

    /// <summary>Caches pointer exit dispatch for this host's lifetime.</summary>
    private readonly Action<NativePointerEvent> _pointerExited;

    /// <summary>Caches pointer motion dispatch without allocating per packet.</summary>
    private readonly Action<NativePointerEvent> _pointerMoved;

    /// <summary>Caches left-button press dispatch without allocating per packet.</summary>
    private readonly Action<NativePointerEvent> _pointerPressed;

    /// <summary>Caches left-button release dispatch without allocating per packet.</summary>
    private readonly Action<NativePointerEvent> _pointerReleased;

    /// <summary>The renderer invoked by the backend while the frame's graphics context is current.</summary>
    private readonly Action<SKCanvas>? _renderNativeFrame;

    /// <summary>Whether software drivers can be selected for direct presentation.</summary>
    private readonly bool _allowSoftwareGpu;

    /// <summary>Stores the handle.</summary>
    private ulong _handle;

    /// <summary>Stores a borrowed owner HWND until the native window is created.</summary>
    private nint _nativeOwner;

    /// <summary>Records that the native window exists but has not yet been shown.</summary>
    private bool _prepared;

    /// <summary>Stores the GPU context shared with other windows of this thread, or null once GPU rendering is unavailable.</summary>
    private GpuContext? _gpu;

    /// <summary>Stores the GPU surface frames are drawn on before they are read back into the bitmap.</summary>
    private SKSurface? _gpuSurface;

    /// <summary>Supplies the readback context only if direct presentation is not available.</summary>
    private GpuRendering? _gpuFallback;

    /// <summary>Stores the bitmap.</summary>
    private SKBitmap? _bitmap;

    /// <summary>The canvas that draws into <see cref="_bitmap"/>, kept with it so that a frame creates no canvas.</summary>
    private SKCanvas? _bitmapCanvas;

    /// <summary>Converts native client pixels to logical screen units.</summary>
    private double _scale = 1;

    /// <summary>Stores popup configuration supplied before native creation.</summary>
    private NativePopupConfiguration? _popupConfiguration;

    /// <summary>Records whether the backend can report absolute screen geometry.</summary>
    private bool _hasScreenGeometry;

    /// <summary>Records whether the native client has supplied an initial layout slot.</summary>
    private bool _hasClientLayout;

    /// <summary>The most recent client and outer dimensions applied together.</summary>
    private (Size Client, Size Outer)? _pairedLayoutSize;

    /// <summary>The last size constraints sent to this native window.</summary>
    private (double MinWidth, double MinHeight, double MaxWidth, double MaxHeight)? _nativeSizeConstraints;

    /// <summary>Tracks activation transitions for popup dismissal.</summary>
    private bool _wasActive;

    /// <summary>Counts independent dialog-owner input suppression scopes.</summary>
    private int _dialogInputDepth;

    /// <summary>Tracks the suppression last applied to this host's native input queue.</summary>
    private bool _inputSuppressed;

    /// <summary>Invalidates a native pointer operation when input suppression begins during a callback.</summary>
    private ulong _inputSuppressionEpoch;

    /// <summary>Stores the disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="PlatformWpfWindow"/> class over a specific platform backend.</summary>
    /// <param name="window">The window value.</param>
    /// <param name="backend">The native window services.</param>
    internal PlatformWpfWindow(Window window, INativeWindowBackend backend)
        : this(window, backend, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PlatformWpfWindow"/> class that renders on a GPU when one is supplied.</summary>
    /// <param name="window">The window value.</param>
    /// <param name="backend">The native window services.</param>
    /// <param name="gpu">The GPU context shared by the windows of this thread, or null to render on the CPU.</param>
    /// <param name="gpuFallback">The optional context factory for this window's renderer preference.</param>
    internal PlatformWpfWindow(Window window, INativeWindowBackend backend, GpuContext? gpu, GpuRendering? gpuFallback = null)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(backend);
        _window = window;
        _backend = backend;
        _gpu = gpu;
        _gpuFallback = gpuFallback;
        if (gpuFallback is { IsEnabled: true } && backend is INativeGpuFrameBackend)
        {
            _renderNativeFrame = RenderFrame;
            _allowSoftwareGpu = gpuFallback.AllowSoftware;
        }

        _input = new(window);
        _input.ResetNativeTextInput = ResetNativeTextInput;
        _pointerCanceled = _ => _input.PointerCanceled();
        _pointerExited = _ => DispatchPointerExit();
        _pointerMoved = pointer => DispatchPointerMove(new(pointer.X / _scale, pointer.Y / _scale));
        _pointerPressed = pointer => DispatchPointerPress(new(pointer.X / _scale, pointer.Y / _scale), ButtonOf(pointer));
        _pointerReleased = pointer => DispatchPointerRelease(new(pointer.X / _scale, pointer.Y / _scale), ButtonOf(pointer));
        _window.IsEnabledChanged += OnEnabledChanged;
    }

    /// <summary>Gets the is open.</summary>
    public bool IsOpen { get; private set; }

    /// <inheritdoc />
    void IWindowResizeHost.RequestSize(double width, double height)
    {
        VerifyAccess();
        if (!IsOpen || _handle == 0 || _backend is not INativeWindowResizeBackend backend ||
            PopupPresentationRuntime.TryGetPopupBounds(_window, out _))
        {
            return;
        }

        SynchronizeSizeConstraints();
        if (!IsOpen || _handle == 0)
        {
            return;
        }

        backend.SetRequestedSize(_handle, width, height);
        _presentationInvalidation.Invalidate();
    }

    /// <inheritdoc />
    bool IActiveWindowHost.IsActive
    {
        get
        {
            VerifyAccess();
            return CanPump && _backend.IsActive(_handle) == 1;
        }
    }

    /// <inheritdoc />
    bool? IDialogOwnerFocusHost.HasDialogOwnerFocus
    {
        get
        {
            VerifyAccess();
            return CanPump && _backend is IDialogOwnerFocusBackend provider
                ? provider.HasDialogOwnerFocus(_handle)
                : null;
        }
    }

    /// <inheritdoc />
    IntPtr IWin32WindowHost.WindowHandle
    {
        get
        {
            VerifyAccess();
            return IsOpen && _handle != 0 ? NativeHandle() : IntPtr.Zero;
        }
    }

    /// <inheritdoc />
    void IWin32WindowOwnerHost.SetOwner(IntPtr owner)
    {
        VerifyAccess();
        _nativeOwner = owner;
        ApplyNativeOwner();
    }

    /// <inheritdoc />
    IDisposable? IWaylandDialogParentHost.TryExportDialogParent(Action<string> handleReady)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(handleReady);
        return IsOpen && _handle != 0 && _backend is IWaylandDialogParentBackend exporter
            ? exporter.TryExportDialogParent(_handle, handleReady)
            : null;
    }

    /// <inheritdoc />
    IDisposable? IDialogModalHost.EnterDialogModal()
    {
        VerifyAccess();
        return IsOpen && _handle != 0 && _backend is IDialogModalBackend backend ? backend.EnterDialogModal(_handle) : null;
    }

    /// <inheritdoc />
    IDisposable? IDialogInputModalHost.EnterDialogInputModal()
    {
        VerifyAccess();
        if (!IsOpen || _handle == 0 || _backend is not IInputSuppressionBackend)
        {
            return null;
        }

        _dialogInputDepth = checked(_dialogInputDepth + 1);
        var lease = new DialogInputLease(ReleaseDialogInput, VerifyAccess);
        try
        {
            SynchronizeInputSuppression();
            return lease;
        }
        catch
        {
            lease.Dispose();
            throw;
        }
    }

    /// <summary>Gets whether transient coordinates are desktop-absolute or owner-relative.</summary>
    public PopupCoordinateSpace CoordinateSpace
    {
        get
        {
            VerifyAccess();
            return _handle != 0 && _backend.SupportsPopup(_handle) == OwnerRelativePopupSupport
                ? PopupCoordinateSpace.OwnerClient
                : PopupCoordinateSpace.Screen;
        }
    }

    /// <summary>Gets the presented frames.</summary>
    public long PresentedFrames { get; private set; }

    /// <summary>Gets or sets the topmost.</summary>
    public bool Topmost
    {
        get => field;
        set
        {
            VerifyAccess();
            field = value;
            ApplyTopmost(value);
        }
    }

    /// <summary>Gets the client origin in logical screen coordinates.</summary>
    public Point ClientOrigin
    {
        get
        {
            if (CoordinateSpace == PopupCoordinateSpace.OwnerClient)
            {
                return default;
            }

            var geometry = GetGeometry();
            return new(geometry.ClientX, geometry.ClientY);
        }
    }

    /// <summary>Gets the monitor work area in logical screen coordinates.</summary>
    public Rect WorkArea
    {
        get
        {
            if (CoordinateSpace == PopupCoordinateSpace.OwnerClient)
            {
                throw new PlatformNotSupportedException("The native backend cannot report an absolute monitor work area.");
            }

            var geometry = GetGeometry();
            return new(geometry.WorkX, geometry.WorkY, geometry.WorkWidth, geometry.WorkHeight);
        }
    }

    /// <summary>Gets whether dialog-owner input suppression is active.</summary>
    internal bool IsDialogInputSuppressed => _dialogInputDepth != 0;

    /// <summary>Gets whether the most recent frame was handed directly to the native compositor.</summary>
    internal bool PresentedNativeGpuFrame { get; private set; }

    /// <summary>Gets the identity of the native window in the backend, or zero when the window is not open.</summary>
    internal ulong WindowIdentity => IsOpen ? _handle : 0;

    /// <summary>Gets whether callbacks have left a valid open host to pump.</summary>
    private bool CanPump => IsOpen && _handle != 0 && !_prepared;

    /// <summary>Gets whether pointer packets can be compared in the transient host's coordinate space.</summary>
    private bool CanRouteTransientPointer => SupportsTransientPointerRouting(_hasScreenGeometry, CoordinateSpace);

    /// <summary>Places a popup client rectangle without changing regular window styles.</summary>
    /// <param name="bounds">The client bounds in logical screen coordinates.</param>
    /// <param name="activate">Whether the popup should receive native activation.</param>
    public void ConfigurePopup(Rect bounds, bool activate)
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        var configuration = CreatePopupConfiguration(bounds, activate);
        _popupConfiguration = configuration;
        var owner = (_window.Owner?.NativeHost as PlatformWpfWindow)?._handle ?? 0;
        if (_handle == 0 && _backend.SupportsPopup(owner) <= 0)
        {
            throw new PlatformNotSupportedException("This native backend does not support popup presentation.");
        }

        if (_handle == 0 || _backend.ConfigurePopup(_handle, 1, PopupPacketSize, configuration) == 0)
        {
            return;
        }

        throw new PlatformNotSupportedException("The native backend cannot place this popup rectangle.");
    }

    /// <summary>Performs the show operation.</summary>
    public void Show()
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (IsOpen && !_prepared)
        {
            return;
        }

        if (OperatingSystem.IsMacOS() && _backend.IsMainThread() == 0)
        {
            throw new InvalidOperationException("macOS presentation requires the process main thread.");
        }

        if (_prepared)
        {
            if (!ShowPreparedWindow())
            {
                return;
            }
        }
        else if (!OpenNativeWindow())
        {
            return;
        }

        if (_handle == 0)
        {
            throw new InvalidOperationException("The native window could not be created.");
        }

        _hasClientLayout = false;
        _pairedLayoutSize = null;
        IsOpen = true;
        SynchronizeSizeConstraints();
        RegisterDragDrop();
        RegisterAccessibility();
        if (!CanPump)
        {
            return;
        }

        SynchronizeInputSuppression();
        SynchronizeSystemGestureSource();
        ApplyInitialPlacementOnce();
        ApplyApplicationIcon();
        ApplyWindowIcon();
        Topmost = _window.Topmost;
        Pump();
    }

    /// <summary>Performs the pump operation.</summary>
    public void Pump()
    {
        VerifyAccess();
        if (!CanPump)
        {
            return;
        }

        SynchronizeSizeConstraints();
        if (!CanPump)
        {
            return;
        }

        if (_backend.Poll(_handle, out var state) != 0 || state.Open == 0)
        {
            IsOpen = false;
            return;
        }

        RefreshClientGeometry(state);
        if (!CanPump)
        {
            return;
        }

        UpdateActivation();
        if (!CanPump)
        {
            return;
        }

        DrainOrderedInput();
        DrainTextInput();
        if (!CanPump)
        {
            return;
        }

        if (!_presentationInvalidation.TryBegin(state.Width, state.Height))
        {
            return;
        }

        try
        {
            if (Present(state.Width, state.Height))
            {
                _presentationInvalidation.Complete(state.Width, state.Height);
            }
            else
            {
                _presentationInvalidation.Invalidate();
            }
        }
        catch
        {
            _presentationInvalidation.Invalidate();
            throw;
        }
    }

    /// <summary>Performs the invalidate operation.</summary>
    public void Invalidate()
    {
        VerifyAccess();
        _presentationInvalidation.Invalidate();
    }

    /// <summary>Performs the dispose operation.</summary>
    public void Dispose()
    {
        VerifyAccess();
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        IsOpen = false;
        _window.IsEnabledChanged -= OnEnabledChanged;
        ExceptionDispatchInfo? failure = null;
        CaptureDisposeFailure(_input.Deactivate, ref failure);
        CaptureDisposeFailure(() => _penTouch?.Dispose(), ref failure);
        CaptureDisposeFailure(() => ViewportTargetRetirement.Retire(_window), ref failure);
        if (_handle != 0)
        {
            var handle = _handle;
            _handle = 0;
            CaptureDisposeFailure(() => UnregisterDragDrop(handle), ref failure);
            CaptureDisposeFailure(UnregisterAccessibility, ref failure);
            CaptureDisposeFailure(() => CloseNativeWindow(_backend, handle), ref failure);
        }

        var canvas = _bitmapCanvas;
        _bitmapCanvas = null;
        CaptureDisposeFailure(() => canvas?.Dispose(), ref failure);
        var bitmap = _bitmap;
        _bitmap = null;
        CaptureDisposeFailure(() => bitmap?.Dispose(), ref failure);
        var surface = _gpuSurface;
        _gpuSurface = null;
        CaptureDisposeFailure(() => surface?.Dispose(), ref failure);
        failure?.Throw();
    }

    /// <summary>Resolves owner keyboard packets to a focused registered transient tree.</summary>
    /// <param name="source">The native window that received the packet.</param>
    /// <returns>The source window or its focused registered popup descendant.</returns>
    internal static Window ResolveKeyboardRecipient(Window source)
    {
        ArgumentNullException.ThrowIfNull(source);
        source.VerifyAccess();
        for (var visual = InputTargetTraversal.GetContainingVisual(Keyboard.FocusedElement); visual is not null; visual = VisualTreeHelper.GetParent(visual) as Visual)
        {
            if (visual is Window focused)
            {
                return ResolveFocusedPopup(source, focused);
            }
        }

        return source;
    }

    /// <summary>Determines whether pointer coordinates can be compared with registered transient bounds.</summary>
    /// <param name="hasScreenGeometry">Whether the host reports absolute desktop geometry.</param>
    /// <param name="coordinateSpace">The popup coordinate convention used by the host.</param>
    /// <returns><see langword="true"/> when pointer routing has a coherent coordinate space.</returns>
    internal static bool SupportsTransientPointerRouting(bool hasScreenGeometry, PopupCoordinateSpace coordinateSpace) =>
        hasScreenGeometry || coordinateSpace == PopupCoordinateSpace.OwnerClient;

    /// <summary>Uses native local scale without claiming absolute screen coordinates.</summary>
    /// <param name="status">Zero for screen geometry, one for local geometry, or a negative failure.</param>
    /// <param name="nativeScale">The scale of the sampled framebuffer.</param>
    /// <param name="previousScale">The scale retained when geometry is unavailable.</param>
    /// <returns>The absolute geometry capability and current pixel scale.</returns>
    internal static (bool HasScreenGeometry, double Scale) ResolveClientScale(int status, double nativeScale, double previousScale) =>
        (status == 0, status is 0 or 1 ? nativeScale : previousScale);

    /// <summary>Gets the path of the apphost that sits beside the application when it runs from its DLL.</summary>
    /// <param name="assembly">The assembly that defines the window type.</param>
    /// <returns>The apphost path, built from the application directory so that bundled and Native AOT applications need no assembly location.</returns>
    internal static string GetApplicationExecutablePath(Assembly assembly) => Path.Combine(AppContext.BaseDirectory, $"{assembly.GetName().Name}.exe");

    /// <summary>Updates managed layout only when native geometry changes its logical client size.</summary>
    /// <param name="window">The managed window.</param>
    /// <param name="size">The sampled logical client size.</param>
    /// <returns>Whether layout was updated.</returns>
    internal static bool ApplyClientSize(Window window, Size size)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (Math.Abs(window.Width - size.Width) <= ClientGeometryTolerance &&
            Math.Abs(window.Height - size.Height) <= ClientGeometryTolerance &&
            (window.Visibility != Visibility.Visible ||
                (window.IsMeasureValid && window.IsArrangeValid &&
                 Math.Abs(window.RenderSize.Width - size.Width) <= ClientGeometryTolerance &&
                 Math.Abs(window.RenderSize.Height - size.Height) <= ClientGeometryTolerance)))
        {
            return false;
        }

        window.SetClientSize(size);
        return true;
    }

    /// <summary>Creates a hidden native window without pumping events or presenting content.</summary>
    /// <param name="owner">The borrowed Win32 owner handle, when present.</param>
    internal void PrepareHidden(nint owner = 0)
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_backend is not IHiddenNativeWindowBackend hidden)
        {
            throw new PlatformNotSupportedException("This native backend cannot create a hidden window.");
        }

        var title = Encoding.UTF8.GetBytes(_window.Title ?? string.Empty);
        _nativeOwner = owner;
        var width = ConstrainedDimension(_window.Width, _window.MinWidth, _window.MaxWidth);
        var height = ConstrainedDimension(_window.Height, _window.MinHeight, _window.MaxHeight);
        _handle = CreatePreparedWindow(hidden, title, width, height, owner);
        ApplyMessageHook();
        if (_handle == 0)
        {
            throw new InvalidOperationException("The hidden native window could not be created.");
        }

        _prepared = true;
        IsOpen = true;
        SynchronizeSizeConstraints();
        ApplyInitialOuterSize();
        SynchronizeInputSuppression();
        SynchronizeSystemGestureSource();
    }

    /// <summary>Gets this host's live backend identity only for its owning backend.</summary>
    /// <param name="backend">The expected backend instance.</param>
    /// <returns>The backend-local identity, or zero when unavailable.</returns>
    internal ulong GetBackendHandle(INativeWindowBackend backend)
    {
        VerifyAccess();
        return IsOpen && _handle != 0 && ReferenceEquals(_backend, backend) ? _handle : 0;
    }

    /// <summary>Gets the mouse button a pointer packet reports, which is the primary button for an identity that names none.</summary>
    /// <param name="pointer">The packet.</param>
    /// <returns>The mouse button.</returns>
    private static MouseButton ButtonOf(NativePointerEvent pointer) => PointerButtonMapping.TryMap(pointer.Button, out var button) ? button : MouseButton.Left;

    /// <summary>Checks the native owned-handle close result so disposal can report a failed shutdown phase.</summary>
    /// <param name="backend">The backend that owns the handle.</param>
    /// <param name="handle">The native handle detached from this host before cleanup.</param>
    private static void CloseNativeWindow(INativeWindowBackend backend, ulong handle)
    {
        if (backend.Close(handle) == 0)
        {
            return;
        }

        throw new InvalidOperationException("The native window close operation rejected its owned handle.");
    }

    /// <summary>Completes each host shutdown phase while preserving the first callback failure.</summary>
    /// <param name="cleanup">The shutdown operation.</param>
    /// <param name="failure">The first captured exception.</param>
    private static void CaptureDisposeFailure(Action cleanup, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            cleanup();
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }
    }

    /// <summary>Rejects ordinary and unrelated owned windows when forwarding popup input.</summary>
    /// <param name="source">The native packet's source window.</param>
    /// <param name="focused">The focused visual's containing window.</param>
    /// <returns>The registered owned popup, or the source window.</returns>
    private static Window ResolveFocusedPopup(Window source, Window focused)
    {
        if (!PopupPresentationRuntime.TryGetPopupBounds(focused, out _))
        {
            return source;
        }

        for (var owner = focused.Owner; owner is not null; owner = owner.Owner)
        {
            if (ReferenceEquals(owner, source))
            {
                return focused;
            }
        }

        return source;
    }

    /// <summary>Performs the dimension operation.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The operation result.</returns>
    private static uint Dimension(double value) => checked((uint)Math.Clamp(double.IsFinite(value) ? value : DefaultWindowDimension, 1, MaximumWindowDimension));

    /// <summary>Constrains an initial dimension before creating the native window.</summary>
    /// <param name="value">The requested dimension.</param>
    /// <param name="minimum">The managed minimum.</param>
    /// <param name="maximum">The managed maximum.</param>
    /// <returns>The bounded native dimension.</returns>
    private static uint ConstrainedDimension(double value, double minimum, double maximum)
    {
        var requested = double.IsFinite(value) ? value : DefaultWindowDimension;
        var lower = Math.Clamp(Math.Ceiling(minimum), 1, MaximumWindowDimension);
        var upper = Math.Clamp(Math.Floor(maximum), lower, MaximumWindowDimension);
        return Dimension(Math.Clamp(requested, lower, upper));
    }

    /// <summary>Builds a validated versioned popup configuration packet.</summary>
    /// <param name="bounds">The logical screen client bounds.</param>
    /// <param name="activate">Whether native activation is requested.</param>
    /// <returns>The native configuration.</returns>
    private static NativePopupConfiguration CreatePopupConfiguration(Rect bounds, bool activate)
    {
        if (!double.IsFinite(bounds.X) || !double.IsFinite(bounds.Y) ||
            !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height) || bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bounds));
        }

        return new() { Version = 1, Activate = activate ? 1U : 0U, X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height, Reserved = 0 };
    }

    /// <summary>Converts an ordered native event to a pointer packet.</summary>
    /// <param name="input">The ordered native event.</param>
    /// <returns>The pointer packet.</returns>
    private static NativePointerEvent CreatePointerPacket(NativeWindowEvent input) =>
        new()
        {
            Kind = checked((int)input.Kind),
            X = input.X,
            Y = input.Y,
            Button = input.Button,
            Device = input.Device,
            PointerId = input.PointerId,
            Pressure = input.Pressure,
            TiltX = input.TiltX,
            TiltY = input.TiltY,
            PenFlags = input.PenFlags,
            ContactWidth = input.ContactWidth,
            ContactHeight = input.ContactHeight,
        };

    /// <summary>Shows a prepared native window after applying its latest constraints.</summary>
    /// <returns>Whether the window is still available to show.</returns>
    private bool ShowPreparedWindow()
    {
        SynchronizeSizeConstraints();
        if (!IsOpen || _handle == 0)
        {
            return false;
        }

        ApplyInitialPlacementOnce();
        var status = _backend is INativeWindowShowBackend show
            ? show.ShowPrepared(_handle, _window.ShowActivated)
            : ((IHiddenNativeWindowBackend)_backend).ShowPrepared(_handle);
        if (status != 0)
        {
            throw new InvalidOperationException("The prepared native window could not be shown.");
        }

        _prepared = false;
        return true;
    }

    /// <summary>Creates the hidden native window that a prepared host owns.</summary>
    /// <param name="hidden">The hidden-window backend.</param>
    /// <param name="title">The UTF-8 title.</param>
    /// <param name="width">The client width.</param>
    /// <param name="height">The client height.</param>
    /// <param name="owner">The borrowed Win32 owner handle, or zero.</param>
    /// <returns>The native window identity, or zero on failure.</returns>
    private ulong CreatePreparedWindow(IHiddenNativeWindowBackend hidden, byte[] title, uint width, uint height, nint owner)
    {
        if (_backend is INativeWindowChromeBackend chrome)
        {
            var created = chrome.CreateWindow(title, width, height, CurrentChrome(), hidden: true);
            if (created != 0 && owner != 0)
            {
                _handle = created;
                ApplyNativeOwner();
            }

            return created;
        }

        return owner != 0 && _backend is IWin32OwnedHiddenWindowBackend owned
            ? owned.CreateHiddenOwned(title, width, height, owner)
            : hidden.CreateHidden(title, width, height);
    }

    /// <summary>Creates regular or registered popup windows with their initial native policy.</summary>
    /// <returns>The private native window identity.</returns>
    private ulong CreateNativeWindow()
    {
        var title = Encoding.UTF8.GetBytes(_window.Title ?? string.Empty);
        if (!PopupPresentationRuntime.TryGetPopupBounds(_window, out var bounds))
        {
            var width = ConstrainedDimension(_window.Width, _window.MinWidth, _window.MaxWidth);
            var height = ConstrainedDimension(_window.Height, _window.MinHeight, _window.MaxHeight);
            return _backend is INativeWindowChromeBackend chrome
                ? chrome.CreateWindow(title, width, height, CurrentChrome(), hidden: false)
                : _backend.Create(title, width, height);
        }

        var configuration = _popupConfiguration ?? CreatePopupConfiguration(bounds, false);
        var owner = (_window.Owner?.NativeHost as PlatformWpfWindow)?._handle ?? 0;
        var status = _backend.CreatePopup(owner, title, 1, PopupPacketSize, configuration, out var handle);
        if (status == 0)
        {
            return handle;
        }

        throw new PlatformNotSupportedException($"The native backend cannot create this popup (status {status}).");
    }

    /// <summary>Applies the stored HWND when this backend supports native Windows ownership.</summary>
    private void ApplyNativeOwner()
    {
        if (_handle == 0 || _backend is not IWin32WindowOwnerBackend ownerBackend)
        {
            return;
        }

        _ = ownerBackend.SetOwner(_handle, _nativeOwner);
    }

    /// <summary>Forwards changed managed limits before native input is processed.</summary>
    private void SynchronizeSizeConstraints()
    {
        if (_handle == 0 || _backend is not INativeWindowSizeConstraintsBackend backend ||
            PopupPresentationRuntime.TryGetPopupBounds(_window, out _))
        {
            return;
        }

        var current = (_window.MinWidth, _window.MinHeight, _window.MaxWidth, _window.MaxHeight);
        if (_nativeSizeConstraints == current)
        {
            return;
        }

        backend.SetSizeConstraints(_handle, current.MinWidth, current.MinHeight, current.MaxWidth, current.MaxHeight);
        _nativeSizeConstraints = current;
    }

    /// <summary>Updates logical layout dimensions from native geometry and framebuffer pixels.</summary>
    /// <param name="state">The sampled native client dimensions.</param>
    private void RefreshClientGeometry(NativeWindowState state)
    {
        var status = _backend.GetGeometry(_handle, LocalGeometryVersion, GeometryPacketSize, out var geometry);
        (_hasScreenGeometry, _scale) = ResolveClientScale(status, geometry.Scale, _scale);

        // A window that moves to an output of another scale reports it to its tree: DpiChanged of the window, of its images, and OnDpiChanged of its visuals.
        VisualTreeHelper.SetRootDpi(_window, new(_scale, _scale));

        var size = ResolveClientSize(status, geometry.ClientWidth, geometry.ClientHeight, state.Width, state.Height, _scale);
        if (TryApplyNativeClientSize(size))
        {
            _hasClientLayout = true;
            return;
        }

        _pairedLayoutSize = null;
        if (!_hasClientLayout)
        {
            _window.SetClientSize(size);
            _hasClientLayout = true;
            return;
        }

        _ = ApplyClientSize(_window, size);
    }

    /// <summary>Applies client geometry with a native outer size when the normal bounds are available.</summary>
    /// <param name="size">The logical client size.</param>
    /// <returns>Whether paired geometry was available.</returns>
    private bool TryApplyNativeClientSize(Size size)
    {
        if (!TryGetNormalOuterSize(out var outerSize))
        {
            return false;
        }

        if (NeedsPairedClientLayout(size, outerSize))
        {
            _window.SetClientSize(size);
            _pairedLayoutSize = (size, outerSize);
        }

        return true;
    }

    /// <summary>Checks whether paired geometry or the client layout needs updating.</summary>
    /// <param name="client">The current client dimensions.</param>
    /// <param name="outer">The current outer dimensions.</param>
    /// <returns>Whether layout must be applied.</returns>
    private bool NeedsPairedClientLayout(Size client, Size outer) =>
        !_hasClientLayout || _pairedLayoutSize != (client, outer) ||
        !_window.IsMeasureValid || !_window.IsArrangeValid ||
        Math.Abs(_window.RenderSize.Width - client.Width) > ClientGeometryTolerance ||
        Math.Abs(_window.RenderSize.Height - client.Height) > ClientGeometryTolerance;

    /// <summary>Reads normal outer dimensions when the backend reports them.</summary>
    /// <param name="size">The resulting outer dimensions.</param>
    /// <returns>Whether a usable size was reported.</returns>
    private bool TryGetNormalOuterSize(out Size size)
    {
        size = default;
        if (_window.WindowState != WindowState.Normal ||
            PopupPresentationRuntime.TryGetPopupBounds(_window, out _) ||
            _backend is not INativeWindowPlacementBackend placement ||
            !placement.TryGetBounds(_handle, out var bounds) ||
            !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height) || bounds.Width < 0 || bounds.Height < 0)
        {
            return false;
        }

        size = new(bounds.Width, bounds.Height);
        return true;
    }

    /// <summary>Updates input admission when the managed window changes its enabled state.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The property change.</param>
    private void OnEnabledChanged(object sender, DependencyPropertyChangedEventArgs args) => SynchronizeInputSuppression();

    /// <summary>Suppresses native packets and retires an active pointer gesture while disabled.</summary>
    private void SynchronizeInputSuppression()
    {
        if (_handle == 0 || _backend is not IInputSuppressionBackend backend)
        {
            return;
        }

        var suppressed = !_window.IsEnabled || IsDialogInputSuppressed;
        backend.SetInputSuppressed(_handle, suppressed);
        var entered = suppressed && !_inputSuppressed;
        _inputSuppressed = suppressed;
        if (!entered)
        {
            return;
        }

        _inputSuppressionEpoch = unchecked(_inputSuppressionEpoch + 1);
        RetireNativeDropSession();
        _input.PointerCanceled();
    }

    /// <summary>Ends one dialog-owner input suppression scope.</summary>
    private void ReleaseDialogInput()
    {
        _dialogInputDepth--;
        SynchronizeInputSuppression();
    }

    /// <summary>Cancels logical input only when native activation actually leaves the host.</summary>
    private void UpdateActivation()
    {
        var active = _backend.IsActive(_handle) == 1;
        if (_wasActive && !active)
        {
            _input.Deactivate();
            PopupPresentationRuntime.NotifyWindowDeactivated(_window);
        }

        _wasActive = active;
    }

    /// <summary>Reads the current native geometry without exposing OS window handles.</summary>
    /// <returns>The client origin, monitor work area and pixel scale.</returns>
    private NativeWindowGeometry GetGeometry()
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_handle == 0 || _backend.GetGeometry(_handle, 1, GeometryPacketSize, out var geometry) != 0)
        {
            throw new PlatformNotSupportedException("The native backend cannot report absolute screen geometry.");
        }

        return geometry;
    }

    /// <summary>Uses the window application's apphost icon during DLL-based execution.</summary>
    private void ApplyApplicationIcon()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var executable = GetApplicationExecutablePath(_window.GetType().Assembly);
        if (!File.Exists(executable))
        {
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(executable);
        if (_backend.SetIconPath(_handle, bytes) == 0)
        {
            return;
        }

        throw new InvalidOperationException("The application icon could not be loaded from its executable.");
    }

    /// <summary>Forwards native owner keys to an open popup retaining logical keyboard focus.</summary>
    /// <param name="packet">The ordered native keyboard packet.</param>
    private void DispatchKeyboard(NativeInputEvent packet)
    {
        var window = ResolveKeyboardRecipient(_window);
        if (window.NativeHost is PlatformWpfWindow recipient && recipient.CanPump)
        {
            if (!recipient._inputSuppressed)
            {
                recipient._input.Dispatch(packet);
            }

            return;
        }

        _input.Dispatch(packet);
    }

    /// <summary>Routes captured keyboard, pointer and wheel packets in arrival order.</summary>
    private void DrainOrderedInput()
    {
        var status = 0;
        while (CanPump && (status = _backend.NextEvent(_handle, 1, EventPacketSize, out var input)) == 1)
        {
            if (_inputSuppressed)
            {
                continue;
            }

            if (input.Category == PointerCategory)
            {
                DispatchPointer(CreatePointerPacket(input));
                continue;
            }

            switch (input.Category)
            {
                case KeyboardCategory:
                    {
                        var packet = new NativeInputEvent
                        {
                            Version = input.Version,
                            Kind = input.Kind,
                            Key = input.Key,
                            Scalar = input.Scalar,
                            Modifiers = input.Modifiers,
                            Repeat = input.Repeat,
                        };
                        DispatchKeyboard(packet);
                        break;
                    }

                case WheelCategory:
                    {
                        var wheel = CreateWheelPacket(input);
                        WindowPointerRouter.SourceActivated(_window);
                        _input.DispatchWheel(wheel);
                        break;
                    }

                default:
                    throw new InvalidOperationException("The native input ABI returned an unknown event category.");
            }
        }

        if (status >= 0)
        {
            return;
        }

        throw new InvalidOperationException(status == InputQueueOverflow
            ? "The native input queue overflowed; pending input was discarded."
            : "The native ordered input ABI rejected the poll request.");
    }

    /// <summary>Converts an ordered native event to a scaled wheel packet.</summary>
    /// <param name="input">The ordered native event.</param>
    /// <returns>The wheel packet.</returns>
    private NativeWheelEvent CreateWheelPacket(NativeWindowEvent input) =>
        new()
        {
            Version = input.Version,
            X = (float)(input.X / _scale),
            Y = (float)(input.Y / _scale),
            Horizontal = input.Horizontal,
            Vertical = input.Vertical,
            Modifiers = input.Modifiers,
        };

    /// <summary>Preserves ordered pointer button transitions and routes focus.</summary>
    /// <param name="pointer">The captured pointer transition.</param>
    private void DispatchPointer(NativePointerEvent pointer)
    {
        if (PenTouchMapping.IsPenOrTouch(pointer))
        {
            DispatchPenTouch(pointer);
            return;
        }

        if (pointer.Kind is PointerMoved or PointerButtonPressed or PointerButtonReleased && float.IsFinite(pointer.X) && float.IsFinite(pointer.Y))
        {
            WindowPointerRouter.SourceActivated(_window);
        }

        if (TryDispatchNativeCapturePointer(pointer))
        {
            return;
        }

        var dispatch = pointer.Kind switch
        {
            PointerCanceled => _pointerCanceled,
            PointerExited => _pointerExited,
            PointerMoved => _pointerMoved,
            PointerButtonPressed when PointerButtonMapping.TryMap(pointer.Button, out _) => _pointerPressed,
            PointerButtonReleased when PointerButtonMapping.TryMap(pointer.Button, out _) => _pointerReleased,
            _ => null,
        };
        dispatch?.Invoke(pointer);
    }

    /// <summary>Clears tooltip and input hover while retaining a captured gesture.</summary>
    private void DispatchPointerExit()
    {
        var epoch = _inputSuppressionEpoch;
        PopupPresentationRuntime.NotifyPointerExited(_window);
        if (!CanPump || _inputSuppressed || epoch != _inputSuppressionEpoch)
        {
            return;
        }

        _input.PointerExited();
    }

    /// <summary>Reports tooltip motion before routing an eligible captured or hovered target.</summary>
    /// <param name="position">The logical client point.</param>
    private void DispatchPointerMove(Point position)
    {
        var epoch = _inputSuppressionEpoch;
        if (CanRouteTransientPointer)
        {
            PopupPresentationRuntime.NotifyPointerMoved(_window, position);
        }

        if (!CanPump || _inputSuppressed || epoch != _inputSuppressionEpoch)
        {
            return;
        }

        _deferCursor = true;
        try
        {
            _input.PointerMoved(position);
        }
        finally
        {
            _deferCursor = false;
        }

        UpdateCursor(position);
    }

    /// <summary>Dismisses outside transient surfaces before beginning a pointer gesture.</summary>
    /// <param name="position">The logical client point.</param>
    /// <param name="button">The button that was pressed.</param>
    /// <param name="nativeGestureGeneration">The native button-gesture identity, when supplied by the backend.</param>
    private void DispatchPointerPress(Point position, MouseButton button = MouseButton.Left, ulong nativeGestureGeneration = 0)
    {
        var epoch = _inputSuppressionEpoch;
        if (CanRouteTransientPointer)
        {
            PopupPresentationRuntime.NotifyPointerPressed(_window, position);
        }

        if (!CanPump || _inputSuppressed || epoch != _inputSuppressionEpoch)
        {
            return;
        }

        if (button == MouseButton.Left && TryStartChromeGesture(position))
        {
            return;
        }

        _deferCursor = true;
        try
        {
            _input.PointerPressed(position, button, nativeGestureGeneration);
        }
        finally
        {
            _deferCursor = false;
        }

        UpdateCursor(position);
    }

    /// <summary>Completes a pointer gesture and shows the cursor of the element then under the pointer.</summary>
    /// <param name="position">The logical client point.</param>
    /// <param name="button">The button that was released.</param>
    private void DispatchPointerRelease(Point position, MouseButton button = MouseButton.Left)
    {
        _deferCursor = true;
        try
        {
            _input.PointerReleased(position, button);
        }
        finally
        {
            _deferCursor = false;
        }

        UpdateCursor(position);
    }

    /// <summary>Applies the topmost state to an existing native window.</summary>
    /// <param name="value">Whether the window should stay above other windows.</param>
    private void ApplyTopmost(bool value)
    {
        if (_handle == 0 || _backend.SetTopmost(_handle, value ? 1U : 0U) == 0)
        {
            return;
        }

        throw new InvalidOperationException("The native window rejected its topmost state.");
    }

    /// <summary>Performs the present operation.</summary>
    /// <param name="width">The width value.</param>
    /// <param name="height">The height value.</param>
    /// <returns>Whether a new frame reached the window.</returns>
    private bool Present(uint width, uint height)
    {
        _window.UpdateLayout();
        UpdateCompositionBackground();
        var status = PresentDirect(width, height);
        if (status == NativeGpuFrameStatus.Presented)
        {
            PresentedNativeGpuFrame = true;
            ReleaseBitmap();
            _gpuSurface?.Dispose();
            _gpuSurface = null;
            PresentedFrames++;
            return true;
        }

        return status != NativeGpuFrameStatus.Busy && PresentWithBitmap(width, height);
    }

    /// <summary>Tries the preferred GPU handoff without constructing a readback device.</summary>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <returns>The native handoff result.</returns>
    private NativeGpuFrameStatus PresentDirect(uint width, uint height) =>
        _renderNativeFrame is not null && _backend is INativeGpuFrameBackend direct
            ? direct.PresentGpu(_handle, checked((int)width), checked((int)height), _renderNativeFrame, _allowSoftwareGpu)
            : NativeGpuFrameStatus.Unsupported;

    /// <summary>Renders into the bitmap used by the portable presentation path.</summary>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <returns>Whether the frame was presented.</returns>
    private bool PresentWithBitmap(uint width, uint height)
    {
        PresentedNativeGpuFrame = false;
        if (_bitmap is null || _bitmap.Width != width || _bitmap.Height != height || _bitmap.AlphaType != FrameAlphaType())
        {
            ReleaseBitmap();
            _bitmap = new(checked((int)width), checked((int)height), SKColorType.Bgra8888, FrameAlphaType());
            _bitmapCanvas = new(_bitmap);
        }

        if (!TryRenderOnGpu(_bitmap))
        {
            var canvas = _bitmapCanvas ??= new(_bitmap);
            RenderFrame(canvas);
            canvas.Flush();
        }

        if (_backend.Present(_handle, _bitmap.GetPixels(), (ulong)width * height, width, height) != 0)
        {
            throw new InvalidOperationException("The native window rejected the rendered frame.");
        }

        PresentedFrames++;
        return true;
    }

    /// <summary>Disposes the frame bitmap and its canvas.</summary>
    private void ReleaseBitmap()
    {
        _bitmapCanvas?.Dispose();
        _bitmapCanvas = null;
        _bitmap?.Dispose();
        _bitmap = null;
    }

    /// <summary>Draws one frame without retaining its scale transform on a reused canvas.</summary>
    /// <param name="canvas">The canvas for this frame.</param>
    private void RenderFrame(SKCanvas canvas)
    {
        var saved = canvas.Save();
        try
        {
            canvas.Clear(_clearColor);
            canvas.Scale((float)_scale);
            _renderer.Render(_window, canvas);
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }

    /// <summary>Draws the frame on the GPU and reads it back into the bitmap that the platform presents.</summary>
    /// <param name="target">The bitmap that receives the pixels.</param>
    /// <returns>Whether the GPU drew the frame; false means the caller must draw it on the CPU.</returns>
    private bool TryRenderOnGpu(SKBitmap target)
    {
        if (_gpuFallback is { } fallback)
        {
            _gpuFallback = null;
            _gpu ??= fallback.ForCurrentThread();
        }

        var gpu = _gpu;
        if (gpu is null)
        {
            return false;
        }

        if (_gpuSurface is null || _gpuSurface.Canvas.DeviceClipBounds.Size != target.Info.Size)
        {
            _gpuSurface?.Dispose();
            _gpuSurface = null;
            try
            {
                _gpuSurface = gpu.CreateSurface(target.Width, target.Height);
            }
            catch (ArgumentNullException)
            {
                // The device cannot allocate this size; keep drawing on the CPU for this window.
                _gpu = null;
                return false;
            }
        }

        var canvas = _gpuSurface.Canvas;
        RenderFrame(canvas);
        canvas.Flush();
        gpu.Context.Flush();
        return _gpuSurface.ReadPixels(target.Info, target.GetPixels(), target.RowBytes, 0, 0);
    }

    /// <summary>Performs the verify access operation.</summary>
    private void VerifyAccess()
    {
        if (_ownerThread == Environment.CurrentManagedThreadId)
        {
            return;
        }

        throw new InvalidOperationException("The native window must be used on its creating thread.");
    }

    /// <summary>Releases a dialog-owner input scope exactly once.</summary>
    /// <param name="release">The release callback.</param>
    /// <param name="verifyAccess">The owner-thread check.</param>
    private sealed class DialogInputLease(Action release, Action verifyAccess) : IDisposable
    {
        /// <summary>The pending release callback.</summary>
        private Action? _release = release;

        /// <inheritdoc />
        public void Dispose()
        {
            if (Volatile.Read(ref _release) is null)
            {
                return;
            }

            verifyAccess();
            Interlocked.Exchange(ref _release, null)?.Invoke();
        }
    }
}

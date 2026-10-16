// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>A thread-affine experimental session for an externally supplied Servo engine.</summary>
public sealed partial class ServoBrowserSession : IDisposable
{
    /// <summary>The expected adapter ABI version.</summary>
    private const uint AbiVersion = 1;

    /// <summary>The fixed event packet size.</summary>
    private const uint EventPacketSize = 32;

    /// <summary>The largest permitted dimension.</summary>
    private const int MaximumDimension = 4096;

    /// <summary>The tightly packed RGBA pixel size.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The native load packet kind.</summary>
    private const uint LoadEventKind = 1;

    /// <summary>The native frame packet kind.</summary>
    private const uint FrameEventKind = 2;

    /// <summary>The native screenshot error kind.</summary>
    private const uint ErrorEventKind = 3;

    /// <summary>The value before any native load event arrives.</summary>
    private const int InitialNativeLoadStatus = -1;

    /// <summary>The native missing-engine error.</summary>
    private const int MissingEngineStatus = -2;

    /// <summary>The native missing-export error.</summary>
    private const int MissingExportStatus = -3;

    /// <summary>The native insufficient-buffer error.</summary>
    private const int InsufficientBufferStatus = -7;

    /// <summary>The bounded native error text capacity.</summary>
    private const int MaximumErrorBytes = 1_048_576;

    /// <summary>Identifies the requested URI.</summary>
    private static readonly ReactiveProperty<Uri?> RequestedUriProperty = new(nameof(RequestedUri), null);

    /// <summary>Identifies the unchanged native load status.</summary>
    private static readonly ReactiveProperty<int> NativeLoadStatusProperty = new(nameof(NativeLoadStatus), InitialNativeLoadStatus);

    /// <summary>Identifies the last owned frame.</summary>
    private static readonly ReactiveProperty<ServoFrame?> LastFrameProperty = new(nameof(LastFrame), null);

    /// <summary>Stores owner-thread reactive values.</summary>
    private readonly ReactivePropertyStore _properties = new();

    /// <summary>Measures elapsed owner-loop work using a monotonic clock.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Stores drained notifications until dispatch.</summary>
    private readonly ServoNotificationQueue _notifications = new();

    /// <summary>Stores the native handle until close succeeds.</summary>
    private ulong _handle;

    /// <summary>Guards observer reentrancy while dispatching a drained batch.</summary>
    private bool _pumping;

    /// <summary>Initializes a new instance of the <see cref="ServoBrowserSession"/> class.</summary>
    /// <param name="engineLibraryPath">An absolute path to the external engine library.</param>
    /// <param name="width">The initial width, between 1 and 4096.</param>
    /// <param name="height">The initial height, between 1 and 4096.</param>
    public ServoBrowserSession(string engineLibraryPath, int width, int height)
        : this(engineLibraryPath, width, height, TimeProvider.System)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ServoBrowserSession"/> class.</summary>
    /// <param name="engineLibraryPath">The external engine library path.</param>
    /// <param name="width">The viewport width.</param>
    /// <param name="height">The viewport height.</param>
    /// <param name="timeProvider">The monotonic clock.</param>
    internal ServoBrowserSession(string engineLibraryPath, int width, int height, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
        ArgumentException.ThrowIfNullOrWhiteSpace(engineLibraryPath);
        if (!Path.IsPathFullyQualified(engineLibraryPath) || engineLibraryPath.Contains('\0'))
        {
            throw new ArgumentException("An absolute engine library path without NUL characters is required.", nameof(engineLibraryPath));
        }

        ValidateDimension(width, nameof(width));
        ValidateDimension(height, nameof(height));
        if (NativeMethods.AbiVersion() != AbiVersion || NativeMethods.EventSize() != EventPacketSize || Marshal.SizeOf<NativeEvent>() != EventPacketSize)
        {
            throw new NotSupportedException("The Servo adapter ABI must be version 1 with 32-byte event packets.");
        }

        _handle = Open(engineLibraryPath, width, height);
    }

    /// <summary>Gets the most recently requested URI; this is not a redirected URI.</summary>
    public Uri? RequestedUri => _properties.GetValue(RequestedUriProperty);

    /// <summary>Gets the raw native load status, or -1 before any load event is received.</summary>
    public int NativeLoadStatus => _properties.GetValue(NativeLoadStatusProperty);

    /// <summary>Gets the latest owned RGBA8888 snapshot.</summary>
    public ServoFrame? LastFrame => _properties.GetValue(LastFrameProperty);

    /// <summary>Gets the current requested URI followed by changes.</summary>
    public IObservable<Uri?> RequestedUris => _properties.ObserveValue(RequestedUriProperty);

    /// <summary>Gets the current raw load status followed by changes.</summary>
    public IObservable<int> NativeLoadStatuses => _properties.ObserveValue(NativeLoadStatusProperty);

    /// <summary>Gets the current frame followed by frame changes.</summary>
    public IObservable<ServoFrame?> Frames => _properties.ObserveValue(LastFrameProperty);

    /// <summary>Requests an absolute URI on the owner thread.</summary>
    /// <exception cref="InvalidOperationException">Called from a notification dispatched by Pump.</exception>
    /// <param name="uri">The absolute URI to load.</param>
    public void Load(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri || uri.OriginalString.Contains('\0'))
        {
            throw new ArgumentException("An absolute URI without NUL characters is required.", nameof(uri));
        }

        VerifyAvailable();
        LoadCore(_handle, uri.AbsoluteUri);
        InvalidateScripts();
        _properties.SetValue(RequestedUriProperty, uri);
    }

    /// <summary>Dispatches pending notifications before pumping the native event loop and publishing its drained batch.</summary>
    /// <remarks>Notification observers must not call Load, Pump, or Dispose during dispatch. When an observer throws, the remaining notifications are retained for the next Pump call.</remarks>
    /// <exception cref="InvalidOperationException">Called during dispatch, or the native screenshot failed after the batch was published.</exception>
    public void Pump()
    {
        VerifyAvailable();
        _pumping = true;
        try
        {
            if (_notifications.HasPending)
            {
                DispatchNotifications();
            }

            PruneCanceledScripts();
            ThrowIfFailed(NativeMethods.Pump(_handle));
            DrainDialogs();
            UpdatePopupClosure();
            DrainScriptResults();
            while (true)
            {
                var result = NativeMethods.NextEvent(_handle, AbiVersion, EventPacketSize, out var packet);
                ThrowIfFailed(result);
                if (result == 0)
                {
                    break;
                }

                if (result != 1 || packet.Version != AbiVersion || packet.Kind is < LoadEventKind or > ErrorEventKind)
                {
                    throw new InvalidDataException("The adapter returned an invalid event packet.");
                }

                _notifications.Enqueue(in packet, packet.Kind == FrameEventKind ? ReadFrame(_handle, packet) : null);
            }

            DispatchNotifications();
        }
        finally
        {
            _pumping = false;
        }
    }

    /// <summary>Closes the session on its creating thread; repeated closes are harmless.</summary>
    /// <exception cref="InvalidOperationException">Called from a notification dispatched by Pump.</exception>
    public void Dispose()
    {
        _properties.VerifyAccess();
        if (_handle == 0)
        {
            return;
        }

        VerifyNotPumping();

        ThrowIfFailed(NativeMethods.Close(_handle));
        _handle = 0;
        CloseScripts();
        _notifications.Clear();
        _properties.ClearValue(LastFrameProperty);
    }

    /// <summary>Validates a bounded pixel dimension.</summary>
    /// <param name="value">The dimension.</param>
    /// <param name="name">The argument name.</param>
    private static void ValidateDimension(int value, string name)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value, 1, name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumDimension, name);
    }

    /// <summary>Creates a native session with a pinned UTF-8 path.</summary>
    /// <param name="path">The engine path.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The native handle.</returns>
    private static unsafe ulong Open(string path, int width, int height)
    {
        var bytes = new UTF8Encoding(false, true).GetBytes(path);
        fixed (byte* pointer = bytes)
        {
            ThrowIfFailed(NativeMethods.Open(pointer, (nuint)bytes.Length, (uint)width, (uint)height, out var handle));
            if (handle == 0)
            {
                throw new InvalidDataException("The adapter returned an empty session handle.");
            }

            return handle;
        }
    }

    /// <summary>Loads a URI with a pinned UTF-8 buffer.</summary>
    /// <param name="handle">The native handle.</param>
    /// <param name="url">The absolute URI text.</param>
    private static unsafe void LoadCore(ulong handle, string url)
    {
        var bytes = new UTF8Encoding(false, true).GetBytes(url);
        fixed (byte* pointer = bytes)
        {
            ThrowIfFailed(NativeMethods.Load(handle, pointer, (nuint)bytes.Length));
        }
    }

    /// <summary>Copies the native mailbox into an owned frame.</summary>
    /// <param name="handle">The native handle.</param>
    /// <param name="packet">The frame metadata.</param>
    /// <returns>The owned frame.</returns>
    private static unsafe ServoFrame ReadFrame(ulong handle, in NativeEvent packet)
    {
        if (packet.Width is < 1 or > MaximumDimension || packet.Height is < 1 or > MaximumDimension || packet.ByteLength != checked((ulong)packet.Width * packet.Height * BytesPerPixel))
        {
            throw new InvalidDataException("The adapter returned invalid frame dimensions or byte length.");
        }

        var pixels = new byte[checked((int)packet.ByteLength)];
        fixed (byte* pointer = pixels)
        {
            var result = NativeMethods.CopyFrame(handle, pointer, (nuint)pixels.Length, out var written);
            ThrowIfFailed(result);
            if (result != 1 || written != (nuint)pixels.Length)
            {
                throw new InvalidDataException("The native frame does not match its event packet.");
            }
        }

        return new((int)packet.Width, (int)packet.Height, packet.Sequence, pixels);
    }

    /// <summary>Reads thread-local error text before throwing a managed exception.</summary>
    /// <param name="status">The native result.</param>
    private static unsafe void ThrowIfFailed(int status)
    {
        if (status >= 0)
        {
            return;
        }

        var required = NativeMethods.LastError(null, 0);
        var message = $"The native Servo adapter failed with status {status}.";
        if (required is > 0 and <= MaximumErrorBytes)
        {
            var bytes = new byte[(int)required];
            fixed (byte* pointer = bytes)
            {
                var actual = NativeMethods.LastError(pointer, required);
                if (actual == required && bytes[^1] == 0)
                {
                    message = Encoding.UTF8.GetString(bytes, 0, bytes.Length - 1);
                }
            }
        }

        throw status switch
        {
            -1 => new ArgumentException(message),
            MissingEngineStatus => new DllNotFoundException(message),
            MissingExportStatus => new EntryPointNotFoundException(message),
            InsufficientBufferStatus => new InvalidDataException(message),
            _ => new InvalidOperationException(message),
        };
    }

    /// <summary>Publishes queued notifications through the owner-thread property store.</summary>
    private void DispatchNotifications() => _notifications.Dispatch(
        _properties,
        static (properties, status) => properties.SetValue(NativeLoadStatusProperty, status),
        static (properties, frame) => properties.SetValue(LastFrameProperty, frame));

    /// <summary>Rejects closed, foreign-thread and reentrant operations.</summary>
    private void VerifyAvailable()
    {
        _properties.VerifyAccess();
        ObjectDisposedException.ThrowIf(_handle == 0, this);
        VerifyNotPumping();
    }

    /// <summary>Rejects operations while notifications are being dispatched.</summary>
    private void VerifyNotPumping()
    {
        if (!_pumping)
        {
            return;
        }

        throw new InvalidOperationException("The session is already pumping notifications.");
    }
}

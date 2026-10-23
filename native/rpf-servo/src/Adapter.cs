// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace RPF.Servo.Native;

/// <summary>Implements the independently authored stable Servo native adapter ABI.</summary>
internal static unsafe partial class Adapter
{
    /// <summary>Reports invalid caller input.</summary>
    private const int InvalidArgument = -1;

    /// <summary>Reports an invalid or closed native handle.</summary>
    private const int InvalidHandle = -4;

    /// <summary>Reports a call from a thread other than the owner.</summary>
    private const int WrongThread = -5;

    /// <summary>Reports an unavailable rendering context or a runtime with live views.</summary>
    private const int Unavailable = -6;

    /// <summary>Reports insufficient caller-provided output capacity.</summary>
    private const int InsufficientCapacity = -7;

    /// <summary>Reports a native engine creation or protocol failure.</summary>
    private const int EngineFailure = -8;

    /// <summary>Reports lost notifications after the bounded queue fills.</summary>
    private const int QueueOverflow = -10;

    /// <summary>Limits either viewport dimension in pixels.</summary>
    private const uint MaximumViewportDimension = 4096;

    /// <summary>Identifies a load-state notification.</summary>
    private const uint LoadEvent = 1;

    /// <summary>Identifies a frame-available notification.</summary>
    private const uint FrameEvent = 2;

    /// <summary>Identifies a native frame capture error.</summary>
    private const uint CaptureErrorEvent = 3;

    /// <summary>Identifies the upstream initial browsing-context ready state.</summary>
    private const int InitialReadyStatus = 2;

    /// <summary>Describes the byte length of a four-channel frame pixel.</summary>
    private const uint BytesPerPixel = 4;

    /// <summary>Limits the number of pending native event notifications.</summary>
    private const int MaxEvents = 256;

    /// <summary>Preserves the stable text for an unexpected adapter failure.</summary>
    private const string AdapterPanicMessage = "Adapter panicked";

    /// <summary>Serializes process-wide handle, runtime and engine registries.</summary>
    private static readonly object RegistryLock = new();

    /// <summary>Records the owner thread of each live session token.</summary>
    private static readonly Dictionary<ulong, Thread> Owners = [];

    /// <summary>Permanently records initialized engine owners, including engines that cannot restart.</summary>
    private static readonly Dictionary<nint, Thread> RuntimeOwners = [];

    /// <summary>Pins validated engine modules by canonical absolute path.</summary>
    private static readonly Dictionary<string, Api> Engines = [with(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)];

    /// <summary>Rejects malformed UTF-8 rather than replacing invalid input.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Retains the current thread's most recent ABI error text.</summary>
    [ThreadStatic]
    private static byte[]? _error;

    /// <summary>Tracks the next process-unique session token.</summary>
    private static ulong _nextHandle = 1;

    /// <summary>Ensures process-global diagnostics initialize at most once.</summary>
    private static int _loggingInitialized;

    /// <summary>Rejects reentrant owner-thread session-table operations.</summary>
    [ThreadStatic]
    private static bool _sessionBorrowed;

    /// <summary>Gets the current thread's sessions.</summary>
    private static Dictionary<ulong, Session> Sessions => State.LocalSessions;

    /// <summary>Gets the current thread's inboxes.</summary>
    private static Dictionary<ulong, Inbox> Inboxes => State.LocalInboxes;

    /// <summary>Gets the current thread's runtimes.</summary>
    private static Dictionary<nint, Runtime> Runtimes => State.LocalRuntimes;

    /// <summary>Returns the stable adapter ABI version.</summary>
    /// <returns>The adapter ABI version, currently one.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_abi_version", CallConvs = [typeof(CallConvCdecl)])]
    internal static uint AbiVersion() => 1;

    /// <summary>Returns the native event packet size.</summary>
    /// <returns>The native event packet size in bytes.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_event_size", CallConvs = [typeof(CallConvCdecl)])]
    internal static uint EventSize() => (uint)sizeof(Event);

    /// <summary>Releases the current thread's runtimes after every view has closed, preventing restart.</summary>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_shutdown_thread", CallConvs = [typeof(CallConvCdecl)])]
    internal static int ShutdownThread() => Boundary(static () =>
    {
        if (Sessions.Count != 0)
        {
            throw Fail(Unavailable, "Close every Servo view before shutting down its runtime");
        }

        var old = new List<Runtime>(Runtimes.Values);
        Runtimes.Clear();
        foreach (var runtime in old)
        {
            var servo = runtime.Servo;
            runtime.Servo = 0;
            NativeMethods.UntrackNative((ulong)(nuint)runtime.Api.BuilderBuild, RuntimeResource);
            if (servo != 0)
            {
                ((delegate* unmanaged[Cdecl]<nint, void>)runtime.Api.ServoFree)(servo);
            }
        }

        return 0;
    });

    /// <summary>Opens a software-rendered native WebView from an absolute engine library path.</summary>
    /// <param name = "path">The readable UTF-8 engine path.</param>
    /// <param name = "length">The readable input byte count.</param>
    /// <param name = "width">The viewport width in pixels.</param>
    /// <param name = "height">The viewport height in pixels.</param>
    /// <param name = "output">The caller-provided writable output buffer.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_open", CallConvs = [typeof(CallConvCdecl)])]
    internal static int Open(byte* path, nuint length, uint width, uint height, ulong* output) => Boundary(() =>
    {
        if (output is null)
        {
            throw Fail(InvalidArgument, "Output handle pointer is null");
        }

        Unsafe.WriteUnaligned(output, 0UL);
        if (width is < 1 or > MaximumViewportDimension || height is < 1 or > MaximumViewportDimension)
        {
            throw Fail(InvalidArgument, "Viewport dimensions must be between 1 and 4096");
        }

        var bytes = String(path, length);
        var file = StrictUtf8.GetString(bytes, 0, bytes.Length - 1);
        if (!Path.IsPathFullyQualified(file))
        {
            throw Fail(InvalidArgument, "Engine path must be absolute");
        }

        var api = Api.LoadEngine(file);
        var runtime = AcquireRuntime(api);
        var id = AllocateHandle();
        var s = new Session
        {
            Api = api,
            Runtime = runtime,
            Id = id
        };
        var registered = false;
        try
        {
            if (Environment.GetEnvironmentVariable("RPF_SERVO_DIAGNOSTICS") == "1" && Interlocked.CompareExchange(ref _loggingInitialized, 1, 0) == 0)
            {
                ((delegate* unmanaged[Cdecl]<nint, void>)api.SetupLogging)(runtime.Servo);
            }

            Track(id, ViewResource, release: api.ViewFree);
            Inboxes.Add(id, s.Inbox);
            s.View = CreateView(s, width, height);
            NativeMethods.UpdateNative(id, 1, s.View);
            if (s.View == 0)
            {
                throw Fail(EngineFailure, "WebView creation failed");
            }

            RegisterSession(s);
            registered = true;
            Unsafe.WriteUnaligned(output, id);
            return 0;
        }
        finally
        {
            if (!registered)
            {
                DisposeSession(s);
            }
        }
    });

    /// <summary>Closes an owner-thread session and invalidates its handle.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_close", CallConvs = [typeof(CallConvCdecl)])]
    internal static int Close(ulong handle) => Boundary(() =>
    {
        Owner(handle);
        if (_sessionBorrowed)
        {
            throw Fail(ThreadCleanupFailure, AdapterPanicMessage);
        }

        if (!Sessions.Remove(handle, out var s))
        {
            throw Fail(InvalidHandle, "Servo session is unavailable");
        }

        DisposeSession(s);
        return 0;
    });

    /// <summary>Loads a URL or retains the latest request until the initial browsing context is ready.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "url">The readable UTF-8 URL.</param>
    /// <param name = "length">The readable input byte count.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_load", CallConvs = [typeof(CallConvCdecl)])]
    internal static int Load(ulong handle, byte* url, nuint length) => Boundary(() => WithSession(handle, s =>
    {
        var bytes = String(url, length);
        s.SetPendingHeaders(null);
        s.PendingNavigation = null;
        if (!s.Inbox.InitialReady)
        {
            s.SetPendingUrl(bytes);
            return 0;
        }

        fixed (byte* pointer = bytes)
        {
            if (((delegate* unmanaged[Cdecl]<nint, byte*, int>)s.Api.Load)(s.View, pointer) != 0)
            {
                throw Fail(InvalidArgument, "Servo rejected URL syntax");
            }
        }

        s.Inbox.Check();
        return 0;
    }));

    /// <summary>Pumps the native runtime, submits pending navigation and captures dirty frames.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_pump", CallConvs = [typeof(CallConvCdecl)])]
    internal static int Pump(ulong handle) => Boundary(() => WithSessionAny(handle, static s =>
    {
        s.Inbox.Check();
        s.Runtime.Pump();
        if (RefreshClosed(s))
        {
            return 0;
        }

        s.Inbox.Check();
        var ready = s.Inbox.InitialReady;
        if (ready)
        {
            SubmitPendingUrl(s);
        }

        if (ready && s.PendingNavigation is { } request)
        {
            s.PendingNavigation = null;
            SubmitRequest(s, request);
        }

        s.Inbox.Check();
        var dirty = s.Inbox.Dirty;
        s.Inbox.Dirty = false;
        if (dirty)
        {
            if (RefreshClosed(s))
            {
                return 0;
            }

            ((delegate* unmanaged[Cdecl]<nint, void>)s.Api.Paint)(s.View);
            if (RefreshClosed(s))
            {
                return 0;
            }

            var capture = (delegate* unmanaged[Cdecl]<nint, delegate* unmanaged[Cdecl]<byte*, uint, uint, int, nint, void>, nint, int>)s.Api.CaptureLive;
            EngineStatus(capture(s.View, (delegate* unmanaged[Cdecl]<byte*, uint, uint, int, nint, void>)GuardedCapture, (nint)s.Id), "live frame capture");
        }

        s.Inbox.Check();
        return 0;
    }));

    /// <summary>Removes the next queued event after validating the native packet ABI.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "version">The native ABI packet version.</param>
    /// <param name = "size">The native ABI packet size in bytes.</param>
    /// <param name = "output">The caller-provided writable output buffer.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_next_event", CallConvs = [typeof(CallConvCdecl)])]
    internal static int NextEvent(ulong handle, uint version, uint size, Event* output) => Boundary(() => WithSessionAny(handle, s =>
    {
        if (version != 1 || size != sizeof(Event) || output is null)
        {
            throw Fail(InvalidArgument, "Event ABI version, size or output pointer is invalid");
        }

        _ = RefreshClosed(s);
        s.Inbox.Check();
        if (s.Inbox.Events.Count == 0)
        {
            return 0;
        }

        var item = s.Inbox.Events[0];
        s.Inbox.Events.RemoveAt(0);
        Unsafe.WriteUnaligned(output, item);
        return 1;
    }));

    /// <summary>Copies and consumes the latest frame when the caller provides sufficient capacity.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "output">The caller-provided writable output buffer.</param>
    /// <param name = "capacity">The writable output capacity in bytes.</param>
    /// <param name = "written">Receives the required or written byte count.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_copy_frame", CallConvs = [typeof(CallConvCdecl)])]
    internal static int CopyFrame(ulong handle, byte* output, nuint capacity, nuint* written) => Boundary(() => WithSessionAny(handle, s =>
    {
        if (written is null || (output is null && capacity != 0) || capacity > (nuint)nint.MaxValue)
        {
            throw Fail(InvalidArgument, "Frame output pointers or capacity are invalid");
        }

        Unsafe.WriteUnaligned(written, (nuint)0);
        _ = RefreshClosed(s);
        s.Inbox.Check();
        if (s.Inbox.Pixels is not { } pixels)
        {
            return 0;
        }

        Unsafe.WriteUnaligned(written, (nuint)pixels.Length);
        if (capacity < (nuint)pixels.Length)
        {
            throw Fail(InsufficientCapacity, "Frame buffer is too small");
        }

        if (output is null)
        {
            throw Fail(InvalidArgument, "Frame output pointer is null");
        }

        pixels.CopyTo(new Span<byte>(output, pixels.Length));
        s.Inbox.SetPixels(null);
        _ = s.Inbox.Events.RemoveAll(static e => e.Kind == FrameEvent);
        return 1;
    }));

    /// <summary>Copies the current thread's last error and reports capacity including its trailing NUL.</summary>
    /// <param name = "output">The caller-provided writable output buffer.</param>
    /// <param name = "capacity">The writable output capacity in bytes.</param>
    /// <returns>The required UTF-8 capacity including the trailing NUL.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_last_error", CallConvs = [typeof(CallConvCdecl)])]
    internal static nuint LastError(byte* output, nuint capacity)
    {
        try
        {
            var bytes = _error ?? "\0"u8.ToArray();
            if (output is not null && capacity != 0)
            {
                var count = (int)Math.Min(capacity, (nuint)bytes.Length);
                bytes.AsSpan(0, count).CopyTo(new(output, count));
                output[count - 1] = 0;
            }

            return (nuint)bytes.Length;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    /// <summary>Resizes an open native view and requests a new frame.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "width">The viewport width in pixels.</param>
    /// <param name = "height">The viewport height in pixels.</param>
    /// <param name = "scale">The positive finite viewport scale.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_resize", CallConvs = [typeof(CallConvCdecl)])]
    internal static int Resize(ulong handle, uint width, uint height, float scale) => Boundary(() => WithSession(handle, s =>
    {
        if (width is < 1 or > MaximumViewportDimension || height is < 1 or > MaximumViewportDimension || !float.IsFinite(scale) || scale <= 0)
        {
            throw Fail(InvalidArgument, "Viewport dimensions or scale are invalid");
        }

        var call = Extension(s.Api.Resize, "rpf_servo_engine_resize");
        EngineStatus(((delegate* unmanaged[Cdecl]<nint, uint, uint, float, int>)call)(s.View, width, height, scale), "resize");
        InvalidateFrame(s);
        return 0;
    }));

    /// <summary>Queries history navigation capabilities for an open native view.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "output">The caller-provided writable output buffer.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_history_flags", CallConvs = [typeof(CallConvCdecl)])]
    internal static int HistoryFlags(ulong handle, uint* output) => Boundary(() => WithSession(handle, s =>
    {
        if (output is null)
        {
            throw Fail(InvalidArgument, "History output pointer is null");
        }

        Unsafe.WriteUnaligned(output, 0U);
        var call = Extension(s.Api.HistoryFlags, "rpf_servo_engine_history_flags");
        var flags = ((delegate* unmanaged[Cdecl]<nint, int>)call)(s.View);
        EngineStatus(flags, "history query");
        s.Inbox.Check();
        Unsafe.WriteUnaligned(output, (uint)flags);
        return 0;
    }));

    /// <summary>Navigates one history entry backward or forward.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "direction">The history direction, either minus one or one.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_traverse", CallConvs = [typeof(CallConvCdecl)])]
    internal static int Traverse(ulong handle, int direction) => Boundary(() => WithSession(handle, s =>
    {
        if (direction is not (-1 or 1))
        {
            throw Fail(InvalidArgument, "History direction must be -1 or 1");
        }

        var call = Extension(s.Api.Traverse, "rpf_servo_engine_traverse");
        EngineStatus(((delegate* unmanaged[Cdecl]<nint, int, int>)call)(s.View, direction), "history traversal");
        InvalidateFrame(s);
        return 0;
    }));

    /// <summary>Reloads the current native view and invalidates its frame.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_reload", CallConvs = [typeof(CallConvCdecl)])]
    internal static int Reload(ulong handle) => Boundary(() => WithSession(handle, static s =>
    {
        if (s.Api.ReloadNavigation != 0)
        {
            EngineStatus(((delegate* unmanaged[Cdecl]<nint, uint, int>)s.Api.ReloadNavigation)(s.View, 0), "reload");
        }
        else
        {
            EngineStatus(((delegate* unmanaged[Cdecl]<nint, int>)Extension(s.Api.Reload, "rpf_servo_engine_reload"))(s.View), "reload");
        }

        InvalidateFrame(s);
        return 0;
    }));

    /// <summary>Queries or copies the current native URL without a trailing NUL.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "output">The caller-provided writable output buffer.</param>
    /// <param name = "capacity">The writable output capacity in bytes.</param>
    /// <param name = "required">Receives the required output capacity.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_current_url", CallConvs = [typeof(CallConvCdecl)])]
    internal static int CurrentUrl(ulong handle, byte* output, nuint capacity, nuint* required) => Boundary(() => WithSession(handle, s =>
    {
        if (required is null || (output is null && capacity != 0) || capacity > (nuint)nint.MaxValue)
        {
            throw Fail(InvalidArgument, "URL output pointers or capacity are invalid");
        }

        Unsafe.WriteUnaligned(required, (nuint)0);
        var call = Extension(s.Api.CurrentUrl, "rpf_servo_engine_current_url");
        var length = ((delegate* unmanaged[Cdecl]<nint, byte*, nuint, nint>)call)(s.View, output, capacity);
        if (length < 0)
        {
            throw Fail(EngineFailure, "Servo current URL query failed");
        }

        s.Inbox.Check();
        Unsafe.WriteUnaligned(required, (nuint)length);
        if (capacity != 0 && capacity < (nuint)length)
        {
            throw Fail(InsufficientCapacity, "URL buffer is too small");
        }

        return 0;
    }));

    /// <summary>Adopts the oldest accepted auxiliary view without reconstructing its navigation.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "width">The viewport width in pixels.</param>
    /// <param name = "height">The viewport height in pixels.</param>
    /// <param name = "output">The caller-provided writable output buffer.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_popup_take", CallConvs = [typeof(CallConvCdecl)])]
    internal static int PopupTake(ulong handle, uint width, uint height, ulong* output) => Boundary(() =>
    {
        if (output is null)
        {
            throw Fail(InvalidArgument, "Popup output handle pointer is null");
        }

        Unsafe.WriteUnaligned(output, 0UL);
        if (width is < 1 or > MaximumViewportDimension || height is < 1 or > MaximumViewportDimension)
        {
            throw Fail(InvalidArgument, "Viewport dimensions must be between 1 and 4096");
        }

        var(parent, take) = PopupAdoption(handle);
        if (parent is null)
        {
            return 0;
        }

        var p = parent;
        var child = new Session
        {
            Id = AllocateHandle(),
            Api = p.Api,
            Runtime = p.Runtime
        };
        var registered = false;
        try
        {
            Track(child.Id, ViewResource, release: child.Api.ViewFree);
            Inboxes.Add(child.Id, child.Inbox);
            nint view = 0;
            var status = ((delegate* unmanaged[Cdecl]<ulong, ulong, uint, uint, Delegate, nint*, int>)take)(handle, child.Id, width, height, MakeDelegate(child.Id), &view);
            child.View = view;
            NativeMethods.UpdateNative(child.Id, 1, view);
            EngineStatus(status, "popup adoption");
            if (status == 0 && view == 0)
            {
                return 0;
            }

            if (status != 1 || view == 0)
            {
                throw Fail(EngineFailure, "Invalid Servo popup adoption result");
            }

            child.Inbox.Check();
            RegisterSession(child);
            registered = true;
            Unsafe.WriteUnaligned(output, child.Id);
            return 1;
        }
        finally
        {
            if (!registered)
            {
                DisposeSession(child);
            }
        }
    });

    /// <summary>Creates an adapter error for translation at the unmanaged boundary.</summary>
    /// <param name = "code">The stable adapter status code.</param>
    /// <param name = "message">The error text exposed by the ABI.</param>
    /// <returns>The adapter failure to translate at the unmanaged boundary.</returns>
    private static AdapterFailureException Fail(int code, string message) => new(code, message);

    /// <summary>Translates adapter failures and unexpected exceptions into stable ABI status values.</summary>
    /// <param name = "action">The owner-thread operation to invoke.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    private static int Boundary(Func<int> action)
    {
        try
        {
            RetireExitedOwners();
            return action();
        }
        catch (AdapterFailureException ex)
        {
            _error = Encoding.UTF8.GetBytes(ex.Message.Replace('\0', ' ') + '\0');
            return ex.StatusCode;
        }
        catch (Exception)
        {
            _error = "Adapter panicked\0"u8.ToArray();
            return ThreadCleanupFailure;
        }
    }

    /// <summary>Checks that a live handle belongs to the current owner thread.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    private static void Owner(ulong handle)
    {
        lock (RegistryLock)
        {
            if (!Owners.TryGetValue(handle, out var thread))
            {
                throw Fail(InvalidHandle, "Invalid or closed Servo handle");
            }

            if (thread != Thread.CurrentThread)
            {
                throw Fail(WrongThread, "Servo handle belongs to another thread");
            }
        }
    }

    /// <summary>Runs an operation on an owner-thread session, including one whose native view has closed.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "action">The owner-thread operation to invoke.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    private static int WithSessionAny(ulong handle, Func<Session, int> action)
    {
        Owner(handle);
        if (!Sessions.TryGetValue(handle, out var value))
        {
            throw Fail(InvalidHandle, "Servo session is unavailable");
        }

        // Rust RefCell rejects reentrant session-table access during engine calls.
        if (_sessionBorrowed)
        {
            throw Fail(ThreadCleanupFailure, AdapterPanicMessage);
        }

        _sessionBorrowed = true;
        try
        {
            return action(value);
        }
        finally
        {
            _sessionBorrowed = false;
        }
    }

    /// <summary>Allocates a process-unique callback token without wrapping.</summary>
    /// <returns>The new process-unique session token.</returns>
    private static ulong AllocateHandle()
    {
        lock (RegistryLock)
        {
            if (_nextHandle == ulong.MaxValue)
            {
                throw Fail(EngineFailure, "Handle identifiers exhausted");
            }

            var id = _nextHandle++;
            if (id > (ulong)nuint.MaxValue)
            {
                throw Fail(EngineFailure, "Callback identifiers exhausted");
            }

            return id;
        }
    }

    /// <summary>Validates caller-provided UTF-8 and creates a NUL-terminated native string.</summary>
    /// <param name = "pointer">The caller-provided readable byte buffer.</param>
    /// <param name = "length">The readable input byte count.</param>
    /// <returns>The validated UTF-8 bytes including a trailing NUL.</returns>
    private static byte[] String(byte* pointer, nuint length)
    {
        if (pointer is null || length == 0 || length > (nuint)nint.MaxValue)
        {
            throw Fail(InvalidArgument, "String pointer and length are invalid");
        }

        if (length > int.MaxValue)
        {
            throw Fail(ThreadCleanupFailure, AdapterPanicMessage);
        }

        var span = new ReadOnlySpan<byte>(pointer, (int)length);
        try
        {
            _ = StrictUtf8.GetCharCount(span);
        }
        catch (DecoderFallbackException)
        {
            throw Fail(InvalidArgument, "String must be valid UTF-8");
        }

        if (span.Contains((byte)0))
        {
            throw Fail(InvalidArgument, "String contains NUL");
        }

        var bytes = new byte[checked((int)length + 1)];
        span.CopyTo(bytes);
        return bytes;
    }

    /// <summary>Runs an operation only while the native view remains open.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <param name = "action">The owner-thread operation to invoke.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    private static int WithSession(ulong handle, Func<Session, int> action) => WithSessionAny(handle, s =>
    {
        if (RefreshClosed(s))
        {
            throw Fail(InvalidHandle, "Servo view is closed");
        }

        return action(s);
    });

    /// <summary>Requires an optional engine extension before invoking it.</summary>
    /// <param name = "value">The optional native function address.</param>
    /// <param name = "name">The required native export name.</param>
    /// <returns>The available extension function address.</returns>
    private static nint Extension(nint value, string name) => value != 0
        ? value
        : throw Fail(MissingExport, $"Missing optional Servo export {name}; rebuild the external capi engine with engine-extension.rs");

    /// <summary>Translates a negative engine status while preserving its value.</summary>
    /// <param name = "status">The native operation status.</param>
    /// <param name = "operation">The name of the failed engine operation.</param>
    private static void EngineStatus(int status, string operation)
    {
        if (status >= 0)
        {
            return;
        }

        throw Fail(status, $"Servo {operation} failed");
    }

    /// <summary>Pins one native runtime per initialized engine and owner thread.</summary>
    /// <param name = "api">The validated process-resident engine function table.</param>
    /// <returns>The owner-thread runtime pinned until shutdown or thread exit.</returns>
    private static Runtime AcquireRuntime(Api api)
    {
        lock (RegistryLock)
        {
            var key = api.BuilderBuild;
            if (RuntimeOwners.TryGetValue(key, out var owner))
            {
                if (owner != Thread.CurrentThread)
                {
                    throw Fail(WrongThread, "Servo runtime belongs to another thread");
                }

                return Runtimes.TryGetValue(key, out var runtime) ? runtime : throw Fail(WrongThread, "Servo runtime has shut down; initialized engines cannot restart");
            }

            _ = State;
            var builder = ((delegate* unmanaged[Cdecl]<nint>)api.BuilderCreate)();
            if (builder == 0)
            {
                throw Fail(EngineFailure, "Servo builder creation failed");
            }

            var servo = ((delegate* unmanaged[Cdecl]<nint, nint>)api.BuilderBuild)(builder);
            if (servo == 0)
            {
                throw Fail(EngineFailure, "Servo creation failed");
            }

            var result = new Runtime
            {
                Api = api,
                Servo = servo
            };
            try
            {
                Track((ulong)(nuint)key, RuntimeResource, servo, api.ServoFree);
            }
            catch
            {
                ((delegate* unmanaged[Cdecl]<nint, void>)api.ServoFree)(servo);
                throw;
            }

            RuntimeOwners.Add(key, Thread.CurrentThread);
            Runtimes.Add(key, result);
            return result;
        }
    }

    /// <summary>Observes native closure and releases pending notifications and script leases.</summary>
    /// <param name = "s">The owner-thread session.</param>
    /// <returns>The operation result, with negative ABI statuses reporting failures.</returns>
    private static bool RefreshClosed(Session s)
    {
        if (s.Inbox.Closed)
        {
            return true;
        }

        if (s.Api.IsClosed == 0)
        {
            return false;
        }

        var status = ((delegate* unmanaged[Cdecl]<ulong, int>)s.Api.IsClosed)(s.Id);
        EngineStatus(status, "closed state query");
        if (status > 1)
        {
            throw Fail(EngineFailure, "Invalid Servo closed state");
        }

        if (status == 1)
        {
            s.Inbox.Closed = true;
            s.Inbox.Dirty = false;
            s.Inbox.SetPixels(null);
            _ = s.Inbox.Events.RemoveAll(static e => e.Kind == FrameEvent);
            s.SetPendingUrl(null);
            s.SetPendingHeaders(null);
            s.PendingNavigation = null;
            CloseScripts(s.Scripts);
        }

        return status == 1;
    }

    /// <summary>Releases a native view while keeping its callback mailbox valid through release.</summary>
    /// <param name = "s">The owner-thread session.</param>
    private static void DisposeSession(Session s)
    {
        CloseScripts(s.Scripts);
        lock (RegistryLock)
        {
            _ = Owners.Remove(s.Id);
        }

        s.Inbox.Closed = true;
        s.Inbox.Events.Clear();
        s.Inbox.SetPixels(null);
        var view = s.View;
        s.View = 0;
        NativeMethods.UntrackNative(s.Id, 1);
        if (view != 0)
        {
            ((delegate* unmanaged[Cdecl]<nint, void>)s.Api.ViewFree)(view);
        }

        _ = Inboxes.Remove(s.Id);
    }

    /// <summary>Registers a fully initialized session with its owning thread.</summary>
    /// <param name = "s">The owner-thread session.</param>
    private static void RegisterSession(Session s)
    {
        lock (RegistryLock)
        {
            Owners.Add(s.Id, Thread.CurrentThread);
        }

        Sessions.Add(s.Id, s);
    }

    /// <summary>Resolves an opaque callback token on its owner thread and guards managed callback failures.</summary>
    /// <param name = "data">The opaque callback token.</param>
    /// <param name = "action">The owner-thread operation to invoke.</param>
    private static void Callback(nint data, Action<Inbox> action)
    {
        Inbox? inbox = null;
        try
        {
            if (data == 0 || _threadState is not { } state || !state.LocalInboxes.TryGetValue((ulong)(nuint)data, out inbox))
            {
                return;
            }

            action(inbox);
        }
        catch (Exception)
        {
            if (inbox is not null)
            {
                inbox.CallbackPanic = true;
            }
        }
    }

    /// <summary>Queues native load state notifications and observes initial browsing-context readiness.</summary>
    /// <param name = "view">The native view supplied by the engine callback.</param>
    /// <param name = "status">The native operation status.</param>
    /// <param name = "data">The opaque callback token.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void LoadCallback(nint view, int status, nint data) => Callback(data, inbox =>
    {
        if (inbox.Closed)
        {
            return;
        }

        if (status == InitialReadyStatus)
        {
            inbox.InitialReady = true;
        }

        inbox.Event(LoadEvent, status, 0, 0, 0);
    });

    /// <summary>Marks the owner view dirty after a native frame notification.</summary>
    /// <param name = "view">The native view supplied by the engine callback.</param>
    /// <param name = "data">The opaque callback token.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FrameCallback(nint view, nint data) => Callback(data, static inbox =>
    {
        if (inbox.Closed)
        {
            return;
        }

        inbox.Dirty = true;
    });

    /// <summary>Copies and leases the latest valid native frame while bounding the event queue.</summary>
    /// <param name = "pixels">The native frame pixel buffer.</param>
    /// <param name = "width">The viewport width in pixels.</param>
    /// <param name = "height">The viewport height in pixels.</param>
    /// <param name = "error">The native capture status.</param>
    /// <param name = "data">The opaque callback token.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void CaptureCallback(byte* pixels, uint width, uint height, int error, nint data) => Callback(data, inbox =>
    {
        if (inbox.Closed)
        {
            return;
        }

        if (pixels is null)
        {
            inbox.Event(CaptureErrorEvent, error, 0, 0, 0);
            return;
        }

        if (width is < 1 or > MaximumViewportDimension || height is < 1 or > MaximumViewportDimension)
        {
            inbox.Event(CaptureErrorEvent, EngineFailure, 0, 0, 0);
            return;
        }

        var frame = new ReadOnlySpan<byte>(pixels, checked((int)(width * height * BytesPerPixel))).ToArray();
        _ = inbox.Events.RemoveAll(static e => e.Kind == FrameEvent);
        if (inbox.Events.Count >= MaxEvents)
        {
            inbox.Overflow = true;
            inbox.SetPixels(null);
            return;
        }

        inbox.SetPixels(frame);
        inbox.Event(FrameEvent, 0, width, height, (nuint)frame.Length);
    });

    /// <summary>Creates the upstream callback delegate using an opaque session token.</summary>
    /// <param name = "id">The process-unique session token.</param>
    /// <returns>The callback delegate containing the opaque session token.</returns>
    private static Delegate MakeDelegate(ulong id) => new(id);

    /// <summary>Requests repaint after checking deferred callback errors.</summary>
    /// <param name = "s">The owner-thread session.</param>
    private static void InvalidateFrame(Session s)
    {
        s.Inbox.Check();
        s.Inbox.Dirty = true;
    }

    /// <summary>Builds a software WebView while preserving ownership of every fallible native setup object.</summary>
    /// <param name = "s">The owner-thread session.</param>
    /// <param name = "width">The viewport width in pixels.</param>
    /// <param name = "height">The viewport height in pixels.</param>
    /// <returns>The newly created native WebView pointer.</returns>
    private static nint CreateView(Session s, uint width, uint height)
    {
        var api = s.Api;
        if (api.NavigationCreate != 0)
        {
            return ((delegate* unmanaged[Cdecl]<nint, uint, uint, ulong, Delegate, nint>)api.NavigationCreate)(s.Runtime.Servo, width, height, s.Id, MakeDelegate(s.Id));
        }

        using var context = new NativeOwnedResource(((delegate* unmanaged[Cdecl]<uint, uint, nint>)api.ContextCreate)(width, height), api.ContextFree);
        if (context.Pointer == 0)
        {
            throw Fail(Unavailable, "Software rendering context creation failed");
        }

        using var builder = new NativeOwnedResource(((delegate* unmanaged[Cdecl]<nint, nint, nint>)api.ViewBuilderCreate)(s.Runtime.Servo, context.Take()), api.ViewBuilderFree);
        if (builder.Pointer == 0)
        {
            throw Fail(EngineFailure, "WebView builder creation failed");
        }

        ((delegate* unmanaged[Cdecl]<nint, Delegate, void>)api.ViewBuilderDelegate)(builder.Pointer, MakeDelegate(s.Id));
        return ((delegate* unmanaged[Cdecl]<nint, nint>)api.ViewBuilderBuild)(builder.Take());
    }

    /// <summary>Checks optional popup availability before allocating an auxiliary session token.</summary>
    /// <param name = "handle">The opaque session handle.</param>
    /// <returns>The adoption function and available parent, or a null parent when no popup is pending.</returns>
    private static (Session? Parent, nint Take) PopupAdoption(ulong handle)
    {
        Session? parent = null;
        nint take = 0;
        _ = WithSessionAny(handle, s =>
        {
            take = Extension(s.Api.PopupTake, "rpf_servo_engine_popup_take");
            _ = Extension(s.Api.IsClosed, "rpf_servo_engine_is_closed");
            if (s.Api.PopupPending != 0)
            {
                var pending = ((delegate* unmanaged[Cdecl]<ulong, int>)s.Api.PopupPending)(handle);
                EngineStatus(pending, "popup availability");
                if (pending == 0)
                {
                    return 0;
                }

                if (pending != 1)
                {
                    throw Fail(EngineFailure, "Invalid Servo popup availability result");
                }
            }

            parent = s;
            return 1;
        });
        return (parent, take);
    }

    /// <summary>Consumes and submits the latest queued URL, preserving optional request headers.</summary>
    /// <param name = "s">The owner-thread session.</param>
    private static void SubmitPendingUrl(Session s)
    {
        if (s.PendingUrl is not { } url)
        {
            return;
        }

        s.SetPendingUrl(null);
        int status;
        if (s.PendingHeaders is { } headers)
        {
            s.SetPendingHeaders(null);
            var call = (delegate* unmanaged[Cdecl]<nint, byte*, nuint, byte*, nuint, int>)Extension(s.Api.LoadHeaders, "rpf_servo_engine_load_headers");
            fixed (byte* u = url)
            {
                fixed (byte* h = headers)
                {
                    EngineStatus(call(s.View, u, (nuint)(url.Length - 1), h, (nuint)headers.Length), "header navigation");
                }
            }

            status = 0;
        }
        else
        {
            fixed (byte* u = url)
            {
                status = ((delegate* unmanaged[Cdecl]<nint, byte*, int>)s.Api.Load)(s.View, u);
            }
        }

        if (status == 0)
        {
            return;
        }

        throw Fail(InvalidArgument, "Servo rejected URL syntax");
    }
}

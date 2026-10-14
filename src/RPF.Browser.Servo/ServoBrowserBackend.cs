// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo;

/// <summary>Adapts an independently owned Servo view to the presentation browser contract.</summary>
public sealed partial class ServoBrowserBackend : RPF.Presentation.IBrowserBackend
{
    /// <summary>The completed native load status.</summary>
    private const int CompletedLoadStatus = 2;

    /// <summary>The stream reader buffer size.</summary>
    private const int StreamBufferSize = 1024;

    /// <summary>The script evaluation timeout in seconds.</summary>
    private const int ScriptTimeoutSeconds = 5;

    /// <summary>The maximum supported viewport dimension.</summary>
    private const int MaximumViewportDimension = 4096;

    /// <summary>The independently owned native session.</summary>
    private readonly ServoBrowserSession _session;

    /// <summary>The load notification subscription.</summary>
    private readonly IDisposable _loadSubscription;

    /// <summary>The frame notification subscription.</summary>
    private readonly IDisposable _frameSubscription;

    /// <summary>The load transitions buffered during native pumping.</summary>
    private readonly Queue<int> _loadStatuses = new();

    /// <summary>The creating thread.</summary>
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;

    /// <summary>The latest unpublished owned frame.</summary>
    private ServoFrame? _pendingFrame;

    /// <summary>The cached immutable presentation image.</summary>
    private System.Windows.Media.ImageSource? _frame;

    /// <summary>The last observed engine URI.</summary>
    private Uri? _source;

    /// <summary>Whether the session has closed.</summary>
    private bool _disposed;

    /// <summary>Whether frontend callbacks are being published.</summary>
    private bool _dispatching;

    /// <summary>The history flags read after native pumping.</summary>
    private bool _canGoBack;

    /// <summary>Whether a forward history entry is available.</summary>
    private bool _canGoForward;

    /// <summary>The frontend navigation generation.</summary>
    private long _navigationGeneration;

    /// <summary>The navigation policy subscribers reserved for a native policy callback.</summary>
    private EventHandler<RPF.Presentation.BrowserNavigatingEventArgs>? _navigating;

    /// <summary>Initializes a new instance of the <see cref="ServoBrowserBackend"/> class.</summary>
    /// <param name="session">The session created on this thread.</param>
    internal ServoBrowserBackend(ServoBrowserSession session)
    {
        _session = session;
        session.EnableNavigationPolicy();
        _loadSubscription = session.NativeLoadStatuses.Subscribe(new Observer<int>(status =>
        {
            if (status < 0)
            {
                return;
            }

            _loadStatuses.Enqueue(status);
        }));
        _frameSubscription = session.Frames.Subscribe(new Observer<ServoFrame?>(frame => _pendingFrame = frame));
    }

    /// <inheritdoc/>
    public event EventHandler<RPF.Presentation.BrowserNavigatingEventArgs>? Navigating
    {
        add => _navigating += value;
        remove => _navigating -= value;
    }

    /// <inheritdoc/>
    public event EventHandler<RPF.Presentation.BrowserNavigationEventArgs>? Navigated;

    /// <inheritdoc/>
    public event EventHandler<RPF.Presentation.BrowserNavigationEventArgs>? LoadCompleted;

    /// <inheritdoc/>
    public event EventHandler? FrameChanged;

    /// <inheritdoc/>
    public Uri? Source
    {
        get
        {
            VerifyAccess();
            return _source;
        }
    }

    /// <inheritdoc/>
    public bool CanGoBack
    {
        get
        {
            VerifyAccess();
            return _canGoBack;
        }
    }

    /// <inheritdoc/>
    public bool CanGoForward
    {
        get
        {
            VerifyAccess();
            return _canGoForward;
        }
    }

    /// <inheritdoc/>
    public object? Document => throw new NotSupportedException("Servo exposes JavaScript primitive evaluation; a portable DOM object bridge is required for Document.");

    /// <inheritdoc/>
    public object? ObjectForScripting
    {
        get => null;
        set
        {
            VerifyAccess();
            if (value is null)
            {
                return;
            }

            throw new NotSupportedException("Servo requires a native host-object binding bridge for ObjectForScripting.");
        }
    }

    /// <inheritdoc/>
    public System.Windows.Media.ImageSource? Frame
    {
        get
        {
            VerifyAccess();
            return _frame;
        }
    }

    /// <inheritdoc/>
    public void Pump()
    {
        VerifyAccess();
        if (_dispatching)
        {
            return;
        }

        _session.Pump();
        if (_session.IsClosed)
        {
            _canGoBack = false;
            _canGoForward = false;
            return;
        }

        _canGoBack = _session.CanGoBack;
        _canGoForward = _session.CanGoForward;
        var notices = _session.ReadNavigationNotices();
        if (notices is not null)
        {
            _ = DrainLoadStatuses();
            var nativeFrameChanged = PublishPendingFrame();
            DispatchNativeNavigation(notices, nativeFrameChanged);
            return;
        }

        var current = _session.CurrentUri;
        var sourceChanged = !Equals(_source, current);
        _source = current;
        var completed = DrainLoadStatuses();
        var frameChanged = PublishPendingFrame();
        DispatchNotifications(current, sourceChanged, completed, frameChanged);
    }

    /// <inheritdoc/>
    public void Navigate(RPF.Presentation.BrowserNavigationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        VerifyAccess();
        if (!string.IsNullOrEmpty(request.TargetFrameName) && !string.Equals(request.TargetFrameName, "_self", StringComparison.OrdinalIgnoreCase))
        {
            NavigateTarget(request);
            return;
        }

        if (request.PostData is { } postData)
        {
            _session.Load(request.Uri, postData, request.AdditionalHeaders);
        }
        else if (string.IsNullOrEmpty(request.AdditionalHeaders))
        {
            _session.Load(request.Uri);
        }
        else
        {
            _session.Load(request.Uri, request.AdditionalHeaders);
        }

        BeginNavigationGeneration();
    }

    /// <inheritdoc/>
    public void NavigateToStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        VerifyAccess();
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true), true, StreamBufferSize, true);
        NavigateToString(reader.ReadToEnd());
    }

    /// <inheritdoc/>
    public void NavigateToString(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Navigate(new(new Uri($"data:text/html;charset=utf-8;base64,{Convert.ToBase64String(new UTF8Encoding(false, true).GetBytes(text))}"), null, null, null));
    }

    /// <inheritdoc/>
    public void GoBack()
    {
        VerifyAccess();
        _session.GoBack();
        BeginNavigationGeneration();
    }

    /// <inheritdoc/>
    public void GoForward()
    {
        VerifyAccess();
        _session.GoForward();
        BeginNavigationGeneration();
    }

    /// <inheritdoc/>
    public void Refresh(bool noCache)
    {
        VerifyAccess();
        _session.Reload(noCache);
        BeginNavigationGeneration();
    }

    /// <inheritdoc/>
    public object? InvokeScript(string scriptName, object[] arguments)
    {
        VerifyAccess();
        var result = _session.EvaluateJavaScript(CreateInvocation(scriptName, arguments), TimeSpan.FromSeconds(ScriptTimeoutSeconds));
        return result.Kind switch
        {
            ServoScriptValueKind.Boolean => result.Boolean,
            ServoScriptValueKind.Number => result.Number,
            ServoScriptValueKind.Text => result.Text,
            _ => null,
        };
    }

    /// <inheritdoc/>
    public void Resize(System.Windows.Size size, double scale)
    {
        VerifyAccess();
        if (!double.IsFinite(size.Width) || !double.IsFinite(size.Height) || size.Width < 0 || size.Height < 0 || !double.IsFinite(scale) || scale <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "Viewport dimensions must be finite and nonnegative and scale must be finite and positive.");
        }

        var width = Math.Max(Math.Ceiling(size.Width * scale), 1);
        var height = Math.Max(Math.Ceiling(size.Height * scale), 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(width, MaximumViewportDimension);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, MaximumViewportDimension);
        _session.Resize(checked((int)width), checked((int)height), scale);
        _inputScale = scale;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        VerifyOwnerThread();
        if (_disposed)
        {
            return;
        }

        _session.Dispose();
        _disposed = true;
        _loadSubscription.Dispose();
        _frameSubscription.Dispose();
        _loadStatuses.Clear();
        _navigationNotices.Clear();
        _targetRequests.Clear();
        _pendingFrame = null;
        _frame = null;
        _navigating = null;
    }

    /// <summary>Checks ownership and lifetime before accessing the session.</summary>
    private void VerifyAccess()
    {
        VerifyOwnerThread();
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    /// <summary>Checks thread ownership before touching native resources.</summary>
    private void VerifyOwnerThread()
    {
        if (Environment.CurrentManagedThreadId == _ownerThread)
        {
            return;
        }

        throw new InvalidOperationException("The browser backend belongs to another thread.");
    }

    /// <summary>Drains buffered load transitions.</summary>
    /// <returns>Whether a completed transition was observed.</returns>
    private bool DrainLoadStatuses()
    {
        var completed = false;
        while (_loadStatuses.TryDequeue(out var status))
        {
            completed |= status == CompletedLoadStatus;
        }

        return completed;
    }

    /// <summary>Publishes the latest buffered image to the frame cache.</summary>
    /// <returns>Whether an image was buffered.</returns>
    private bool PublishPendingFrame()
    {
        if (_pendingFrame is not { } frame)
        {
            return false;
        }

        _frame = frame.CreateBitmapSource();
        _pendingFrame = null;
        return true;
    }

    /// <summary>Publishes frontend notifications after native pumping completes.</summary>
    /// <param name="current">The observed engine URI.</param>
    /// <param name="sourceChanged">Whether the URI changed.</param>
    /// <param name="completed">Whether a load completed.</param>
    /// <param name="frameChanged">Whether a frame changed.</param>
    private void DispatchNotifications(Uri? current, bool sourceChanged, bool completed, bool frameChanged)
    {
        var generation = _navigationGeneration;
        _dispatching = true;
        try
        {
            if (sourceChanged)
            {
                Navigated?.Invoke(this, new(current));
            }

            if (!_disposed && generation == _navigationGeneration && completed)
            {
                LoadCompleted?.Invoke(this, new(current));
            }

            if (!_disposed && frameChanged)
            {
                FrameChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            _dispatching = false;
        }
    }

    /// <summary>Buffers owner-thread stream values without invoking frontend handlers.</summary>
    /// <typeparam name="T">The notification value.</typeparam>
    /// <param name="next">The buffering callback.</param>
    private sealed class Observer<T>(Action<T> next) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnNext(T value) => next(value);

        /// <inheritdoc/>
        public void OnCompleted() { }

        /// <inheritdoc/>
        public void OnError(Exception error) => System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }
}

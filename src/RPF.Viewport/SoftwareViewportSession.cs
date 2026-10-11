// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if NET9_0_OR_GREATER
using ThreadLock = System.Threading.Lock;
#endif

namespace RPF.Viewport;

/// <summary>Coalesces UI requests and retains no strong source/visual-tree reference.</summary>
internal sealed partial class SoftwareViewportSession
{
#if NET9_0_OR_GREATER
    /// <summary>Stores gate for the retained viewport.</summary>
    private readonly ThreadLock _gate = new();
#else
    /// <summary>Stores gate for the retained viewport.</summary>
    private readonly object _gate = new();
#endif

    /// <summary>Stores actor for the retained viewport.</summary>
    private readonly SoftwareViewportActor _actor;

    /// <summary>Stores source for the retained viewport.</summary>
    private readonly WeakReference<ViewportSceneSource> _source;

    /// <summary>Stores dispatcher for the retained viewport.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>Stores last requested for the retained viewport.</summary>
    private ViewportSceneSnapshot? _lastRequested;

    /// <summary>Stores desired for the retained viewport.</summary>
    private ViewportSceneSnapshot? _desired;

    /// <summary>Stores current for the retained viewport.</summary>
    private NativeViewportFrameLease? _current;

    /// <summary>Stores failure for the retained viewport.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Identifies a failed native request that a newer compatible completion may recover.</summary>
    private long? _recoverableFailureEpoch;

    /// <summary>Stores epoch for the retained viewport.</summary>
    private long _epoch;

    /// <summary>Fences completion across target retirement and source reattachment.</summary>
    private long _generation;

    /// <summary>Stores the newest request sequence published in the current lifetime.</summary>
    private long _publishedEpoch;

    /// <summary>Stores retire for the retained viewport.</summary>
    private bool _retire;

    /// <summary>Stores notification queued for the retained viewport.</summary>
    private bool _notificationQueued;

    /// <summary>Stores detached for the retained viewport.</summary>
    private bool _detached;

    /// <summary>Initializes a new instance of the <see cref="SoftwareViewportSession"/> class.</summary>
    /// <param name="actor">The actor.</param>
    /// <param name="source">The source.</param>
    /// <param name="dispatcher">The dispatcher.</param>
    internal SoftwareViewportSession(SoftwareViewportActor actor, ViewportSceneSource source, Dispatcher dispatcher)
    {
        _actor = actor;
        _source = new(source);
        _dispatcher = dispatcher;
        source.TargetRetired += OnRetired;
    }

    /// <summary>Gets or sets the actor-owned native viewport scene.</summary>
    internal NativeViewportScene? Scene { get; set; }

    /// <summary>Gets whether the actor may remove an inactive native session.</summary>
    internal bool CanRemove
    {
        get
        {
            lock (_gate)
            {
                return _lastRequested is null && _desired is null && !_retire;
            }
        }
    }

    /// <summary>Distinguishes target replacement from compatible scene or camera updates.</summary>
    /// <param name="left">One immutable target request.</param>
    /// <param name="right">The other immutable target request.</param>
    /// <returns>Whether both snapshots address the same live source target and dimensions.</returns>
    internal static bool IsSameTarget(ViewportSceneSnapshot left, ViewportSceneSnapshot right) =>
        left.SourceId == right.SourceId && left.TargetRevision == right.TargetRevision
        && left.PixelWidth == right.PixelWidth && left.PixelHeight == right.PixelHeight;

    /// <summary>Submits one coalesced immutable snapshot and returns the previous independent image.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The previous completed image or no image while the first render is pending.</returns>
    internal IViewportFrameLease? Request(ViewportSceneSnapshot snapshot)
    {
        _dispatcher.VerifyAccess();
        var changed = false;
        NativeViewportFrameLease? retired = null;
        IViewportFrameLease? result;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_detached, this);
            if (!ReferenceEquals(_lastRequested, snapshot))
            {
                if (_lastRequested is { } previous && !IsSameTarget(previous, snapshot))
                {
                    retired = _current;
                    _current = null;
                }

                _lastRequested = snapshot;
                _desired = snapshot;
                _epoch = checked(_epoch + 1);
                _failure = null;
                _recoverableFailureEpoch = null;
                changed = true;
            }

            _failure?.Throw();
            result = _current?.Retain();
        }

        retired?.Dispose();
        if (changed)
        {
            try
            {
                _actor.Register(this);
            }
            catch (Exception)
            {
                result?.Dispose();
                throw;
            }
        }

        return result;
    }

    /// <summary>Consumes the latest request without reading the source or dependency properties.</summary>
    /// <param name="pending">The immutable native submission, if one is still in flight.</param>
    /// <returns>The retirement flag, latest eligible snapshot and request fences.</returns>
    internal Work TakeWork(ViewportSceneSnapshot? pending)
    {
        if (!_source.TryGetTarget(out _) || _dispatcher.HasShutdownStarted)
        {
            Retire();
        }

        lock (_gate)
        {
            var defer = !_retire && _desired is { } desired && pending is not null && IsSameTarget(desired, pending);
            var work = new Work(_retire, defer ? null : _desired, _epoch, _generation);
            _retire = false;
            if (!defer)
            {
                _desired = null;
            }

            return work;
        }
    }

    /// <summary>Fences old completion and releases the current owner without waiting for native release.</summary>
    internal void Retire()
    {
        NativeViewportFrameLease? old;
        lock (_gate)
        {
            _epoch = checked(_epoch + 1);
            _generation = checked(_generation + 1);
            _publishedEpoch = 0;
            _retire = true;
            _lastRequested = null;
            _desired = null;
            _failure = null;
            _recoverableFailureEpoch = null;
            old = _current;
            _current = null;
        }

        old?.Dispose();
        _actor.Wake();
    }

    /// <summary>Fences completion and retires the current image when the source target retires.</summary>
    /// <param name="sender">The retiring source.</param>
    /// <param name="args">The retired target identity.</param>
    private void OnRetired(object? sender, ViewportSceneSource.TargetRetiredEventArgs args)
    {
        lock (_gate)
        {
            if (_lastRequested is { } snapshot && snapshot.TargetRevision > args.TargetRevision)
            {
                return;
            }
        }

        Retire();
    }

    /// <summary>Identifies the actual failed submission without retaining scene resource arrays.</summary>
    /// <param name="SourceId">The submitted source identity.</param>
    /// <param name="TargetRevision">The submitted target revision.</param>
    /// <param name="Epoch">The actual submitted request sequence.</param>
    /// <param name="Generation">The submitted source lifetime generation.</param>
    /// <param name="Frame">The native frame identity, or zero before submission succeeds.</param>
    internal readonly record struct FailureIdentity(ulong SourceId, ulong TargetRevision, long Epoch, long Generation, ulong Frame);

    /// <summary>Stores immutable coalesced source work for the native actor.</summary>
    /// <param name="Retire">Whether the previous scene must retire before processing the snapshot.</param>
    /// <param name="Snapshot">The latest immutable snapshot, or null when there is no request.</param>
    /// <param name="Epoch">The monotonic request sequence.</param>
    /// <param name="Generation">The lifetime fence across retirement and reattachment.</param>
    internal readonly record struct Work(bool Retire, ViewportSceneSnapshot? Snapshot, long Epoch, long Generation);
}

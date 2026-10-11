// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Runs detached startup filesystem work and delivers its result on the owner thread.</summary>
internal sealed class FolderDialogPreflight : IDisposable
{
    /// <summary>The detached worker state.</summary>
    private readonly Operation _operation;

    /// <summary>The owner closure subscription, unregistered without waiting for work.</summary>
    private readonly CancellationTokenRegistration _registration;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogPreflight"/> class.</summary>
    /// <param name="snapshot">The immutable startup values.</param>
    /// <param name="history">The folder history service.</param>
    /// <param name="resolveDirectory">An optional directory resolver for testing.</param>
    /// <param name="resolvePlace">An optional shortcut resolver for testing.</param>
    /// <param name="ownerClosed">The committed owner closure token.</param>
    internal FolderDialogPreflight(
        FolderDialogPreflightSnapshot snapshot,
        FolderDialogHistory history,
        Func<string?, string, string?>? resolveDirectory = null,
        Func<FolderDialogPlaceSnapshot, string, string?>? resolvePlace = null,
        CancellationToken ownerClosed = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(history);
        _operation = new(
            snapshot,
            history,
            resolveDirectory,
            resolvePlace);
        _registration = ownerClosed.UnsafeRegister(static state => ((Operation)state!).Cancel(), _operation);
        if (_operation.IsCancelled)
        {
            return;
        }

        if (resolveDirectory is null && resolvePlace is null && snapshot.Client is null &&
            string.IsNullOrEmpty(snapshot.Initial) && string.IsNullOrEmpty(snapshot.Fallback) && snapshot.Places.Count == 0)
        {
            _operation.CompleteEmpty();
            return;
        }

        _operation.SetTicket(FolderDialogPreflightExecutor.Enqueue(_operation.Run));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _operation.Cancel();
        _ = _registration.Unregister();
    }

    /// <summary>Consumes a completed request and rethrows worker failures on the calling thread.</summary>
    /// <param name="result">The completed startup values, when available.</param>
    /// <returns>Whether a result was consumed.</returns>
    internal bool TryTake(out FolderDialogPreflightResult? result) => _operation.TryTake(out result);

    /// <summary>Contains only detached managed values and worker delegates.</summary>
    /// <param name="snapshot">The detached startup values.</param>
    /// <param name="history">The folder history service.</param>
    /// <param name="resolveDirectory">The directory resolver.</param>
    /// <param name="resolvePlace">The shortcut resolver.</param>
    private sealed class Operation(
        FolderDialogPreflightSnapshot snapshot,
        FolderDialogHistory history,
        Func<string?, string, string?>? resolveDirectory,
        Func<FolderDialogPlaceSnapshot, string, string?>? resolvePlace)
    {
        /// <summary>Protects result delivery and queue-ticket publication.</summary>
        private readonly Lock _gate = new();

        /// <summary>The pending removable queue entry.</summary>
        private FolderDialogPreflightExecutor.Ticket? _ticket;

        /// <summary>The completed startup values.</summary>
        private FolderDialogPreflightResult? _result;

        /// <summary>The original worker failure.</summary>
        private ExceptionDispatchInfo? _error;

        /// <summary>Whether the worker completed.</summary>
        private bool _completed;

        /// <summary>Whether the owner discarded this operation.</summary>
        private int _cancelled;

        /// <summary>Gets whether further filesystem operations must stop.</summary>
        internal bool IsCancelled => Volatile.Read(ref _cancelled) != 0;

        /// <summary>Completes a request that has no filesystem or history work.</summary>
        internal void CompleteEmpty()
        {
            lock (_gate)
            {
                if (!IsCancelled)
                {
                    _result = new(null, []);
                    _completed = true;
                }
            }
        }

        /// <summary>Publishes the removable entry without losing concurrent cancellation.</summary>
        /// <param name="ticket">The queued operation.</param>
        internal void SetTicket(FolderDialogPreflightExecutor.Ticket ticket)
        {
            lock (_gate)
            {
                if (IsCancelled)
                {
                    _ = ticket.Cancel();
                }
                else
                {
                    _ticket = ticket;
                }
            }
        }

        /// <summary>Discards results and removes pending work without waiting for filesystem calls.</summary>
        internal void Cancel()
        {
            lock (_gate)
            {
                Volatile.Write(ref _cancelled, 1);
                _ = _ticket?.Cancel();
                _ticket = null;
                _result = null;
                _error = null;
            }
        }

        /// <summary>Resolves hints first and shortcuts second in their original order.</summary>
        internal void Run()
        {
            FolderDialogPreflightResult? result = null;
            ExceptionDispatchInfo? error = null;
            try
            {
                var initial = history.ChooseInitial(snapshot.Client, snapshot.Initial, snapshot.Fallback, ResolveDirectory, () => IsCancelled);
                var places = new List<string>();
                foreach (var place in snapshot.Places)
                {
                    if (IsCancelled)
                    {
                        return;
                    }

                    place.Error?.Throw();
                    var path = resolvePlace is null
                        ? FolderDialogPlaces.ResolveCancellable(place, snapshot.CurrentDirectory, snapshot.CurrentDirectoryError, () => IsCancelled)
                        : resolvePlace(place, snapshot.CurrentDirectory);
                    if (path is not null)
                    {
                        places.Add(path);
                    }
                }

                result = new(initial, [.. places]);
            }
            catch (Exception exception)
            {
                error = ExceptionDispatchInfo.Capture(exception);
            }

            lock (_gate)
            {
                _ticket = null;
                if (!IsCancelled)
                {
                    _result = result;
                    _error = error;
                    _completed = true;
                }
            }
        }

        /// <summary>Transfers one completed result to its owner.</summary>
        /// <param name="result">The startup values.</param>
        /// <returns>Whether delivery was available.</returns>
        internal bool TryTake(out FolderDialogPreflightResult? result)
        {
            ExceptionDispatchInfo? error;
            lock (_gate)
            {
                result = null;
                if (IsCancelled || !_completed)
                {
                    return false;
                }

                result = _result;
                error = _error;
                _result = null;
                _error = null;
                _completed = false;
            }

            error?.Throw();
            return true;
        }

        /// <summary>Defers a process-directory failure until a relative hint actually needs it.</summary>
        /// <param name="path">The initial, remembered or fallback hint.</param>
        /// <returns>The resolved directory, or null.</returns>
        private string? ResolveDirectory(string? path)
        {
            UnixFileSystemPath.Validate(path);
            if (!string.IsNullOrEmpty(path) && !Path.IsPathFullyQualified(path))
            {
                snapshot.CurrentDirectoryError?.Throw();
            }

            return resolveDirectory is null
                ? FolderDialogPlaces.ResolveHintCancellable(path, snapshot.CurrentDirectory, () => IsCancelled)
                : resolveDirectory(path, snapshot.CurrentDirectory);
        }
    }
}

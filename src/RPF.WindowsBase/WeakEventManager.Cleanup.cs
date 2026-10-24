// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace System.Windows;

#nullable disable annotations

/// <summary>Contains owner-dispatcher cleanup and weak shutdown subscriptions.</summary>
public abstract partial class WeakEventManager
{
    /// <summary>Contains cleanup operations for the captured registry.</summary>
    private sealed partial class EventTable
    {
        /// <summary>The canonical maximum wait for owner-dispatcher shutdown cleanup, in milliseconds.</summary>
        private const int ShutdownTimeoutMilliseconds = 300;

        /// <summary>The number of cleanup requests since the preceding scheduled pass.</summary>
        private int _cleanupRequests;

        /// <summary>The GC-aware scheduler constructed even when its compatibility switch is disabled.</summary>
        private CleanupHelper _cleanupHelper;

        /// <summary>Runs an immediate cleanup pass using the selected scheduling policy.</summary>
        /// <returns>Whether a manager reported stale entries.</returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Design",
            "SST2324",
            Justification = "Pinned WPF exposes this internal static cleanup entry point; RPF nests its event table privately without adding public API.")]
        internal static bool Cleanup() => CompatibilitySwitches.EnableCleanupSchedulingImprovements
            ? Current._cleanupHelper.DoCleanup(true)
            : Current.Purge(false);

        /// <summary>Schedules the first request in a batch at the owner's context-idle priority.</summary>
        internal void ScheduleCleanup()
        {
            if (CompatibilitySwitches.EnableCleanupSchedulingImprovements)
            {
                _cleanupHelper.ScheduleCleanup();
                return;
            }

            if (Interlocked.Increment(ref _cleanupRequests) != 1)
            {
                return;
            }

            _ = _dispatcher.BeginInvoke(CleanupOperation, DispatcherPriority.ContextIdle);
        }

        /// <summary>Detaches remaining sources on the owner thread, falling back when that thread cannot run.</summary>
        internal void OnShutdown()
        {
            if (_dispatcher.CheckAccess())
            {
                _ = Purge(true);
                _current = null;
                return;
            }

            if (!CompatibilitySwitches.DoNotInvokeInWeakEventTableShutdownListener && !_dispatcher.HasShutdownFinished && TryInvokeShutdown())
            {
                return;
            }

            _ = Purge(true);
        }

        /// <summary>Recognizes failures that must escape shutdown's dispatcher fallback.</summary>
        /// <param name="exception">The dispatcher invocation failure.</param>
        /// <returns>Whether the unwrapped exception is critical.</returns>
        private static bool IsCriticalException(Exception exception)
        {
            while (exception is System.Reflection.TargetInvocationException && exception.InnerException is not null)
            {
                exception = exception.InnerException;
            }

            return exception is NullReferenceException or StackOverflowException or OutOfMemoryException or
                ThreadAbortException or System.Runtime.InteropServices.SEHException or System.Security.SecurityException;
        }

        /// <summary>Allows another request batch before purging dead registrations.</summary>
        private void CleanupOperation()
        {
            _ = Interlocked.Exchange(ref _cleanupRequests, 0);
            if (!IsCleanupEnabled)
            {
                return;
            }

            _ = Purge(false);
        }

        /// <summary>Runs the helper's cleanup callback unless automatic cleanup was disabled.</summary>
        /// <param name="forceCleanup">Whether to bypass the automatic cleanup setting.</param>
        /// <returns>Whether a manager reported stale entries.</returns>
        private bool DoCleanup(bool forceCleanup) => (IsCleanupEnabled || forceCleanup) && Purge(false);

        /// <summary>Purges source data using the selected snapshot or direct enumeration policy.</summary>
        /// <param name="purgeAll">Whether every registration is being detached.</param>
        /// <returns>Whether a manager reported stale entries.</returns>
        private bool Purge(bool purgeAll)
        {
            using (AcquireLock(true))
            {
                var foundDirt = CompatibilitySwitches.EnableWeakEventMemoryImprovements
                    ? PurgeDirect(purgeAll)
                    : PurgeSnapshot(purgeAll);

                if (purgeAll)
                {
                    _managers.Clear();
                    if (_data.Count > 0)
                    {
                        _dataVersion = unchecked(_dataVersion + 1);
                    }

                    _data.Clear();
                }
                else
                {
                    RemoveDeferredData();
                }

                return foundDirt;
            }
        }

        /// <summary>Purges a reverse key snapshot while callbacks can immediately edit source entries.</summary>
        /// <param name="purgeAll">Whether every registration is being detached.</param>
        /// <returns>Whether a manager reported stale entries.</returns>
        private bool PurgeSnapshot(bool purgeAll)
        {
            var foundDirt = false;
            var keys = new List<SourceKey>(_data.Keys);
            for (var index = keys.Count - 1; index >= 0; index--)
            {
                var key = keys[index];
                if (!_data.TryGetValue(key, out var data) || data is null)
                {
                    continue;
                }

                var source = key.Source;
                foundDirt |= key.Manager.Purge(source, data, purgeAll);
                if (!purgeAll && source is null)
                {
                    RemoveDataEntry(key);
                }
            }

            return foundDirt;
        }

        /// <summary>Purges directly, retaining the canonical deferred-removal and callback-failure behavior.</summary>
        /// <param name="purgeAll">Whether every registration is being detached.</param>
        /// <returns>Whether a manager reported stale entries.</returns>
        private bool PurgeDirect(bool purgeAll)
        {
            System.Diagnostics.Debug.Assert(_toRemove.Count == 0, "The deferred removal list should be empty.");
            _inPurge = true;
            var foundDirt = false;
            var version = _dataVersion;
            var enumerator = _data.GetEnumerator();
            while (MoveNextData(ref enumerator, version))
            {
                var entry = enumerator.Current;
                var key = entry.Key;
                var source = key.Source;
                foundDirt |= key.Manager.Purge(source, entry.Value, purgeAll);
                if (!purgeAll && source is null)
                {
                    _toRemove.Add(key);
                }
            }

            _inPurge = false;
            return foundDirt;
        }

        /// <summary>Checks the Hashtable-compatible mutation version before advancing the direct enumerator.</summary>
        /// <param name="enumerator">The dictionary enumerator to advance.</param>
        /// <param name="version">The mutation version captured when enumeration began.</param>
        /// <returns>Whether another entry is available.</returns>
        private bool MoveNextData(ref Dictionary<SourceKey, object>.Enumerator enumerator, int version)
        {
            if (version != _dataVersion)
            {
                throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
            }

            return enumerator.MoveNext();
        }

        /// <summary>Drains deferred keys and releases their list's retained storage after a partial purge.</summary>
        private void RemoveDeferredData()
        {
            if (_toRemove.Count == 0)
            {
                return;
            }

            foreach (var key in _toRemove)
            {
                RemoveDataEntry(key);
            }

            _toRemove.Clear();
            _toRemove.TrimExcess();
        }

        /// <summary>Attempts shutdown on the owning dispatcher with the canonical bounded wait.</summary>
        /// <returns>Whether the owner dispatcher completed shutdown cleanup.</returns>
        private bool TryInvokeShutdown()
        {
            try
            {
                _dispatcher.Invoke(OnShutdown, DispatcherPriority.Send, CancellationToken.None, TimeSpan.FromMilliseconds(ShutdownTimeoutMilliseconds));
                return true;
            }
            catch (Exception exception) when (!IsCriticalException(exception))
            {
                return false;
            }
        }
    }

    /// <summary>Observes shutdown without rooting the table or its dispatcher through process-wide events.</summary>
    private sealed class ShutdownRegistration
    {
        /// <summary>The weak table notified by the first shutdown event.</summary>
        private readonly WeakReference<EventTable> _table;

        /// <summary>The weak dispatcher whose shutdown event is observed.</summary>
        private readonly WeakReference<Dispatcher> _dispatcher;

        /// <summary>Ensures shutdown cleanup is only requested once.</summary>
        private int _handled;

        /// <summary>Initializes a new instance of the <see cref="ShutdownRegistration"/> class.</summary>
        /// <param name="table">The table to notify weakly.</param>
        /// <param name="dispatcher">The owning dispatcher.</param>
        internal ShutdownRegistration(EventTable table, Dispatcher dispatcher)
        {
            _table = new(table);
            _dispatcher = new(dispatcher);
            dispatcher.ShutdownFinished += OnShutdown;
            AppDomain.CurrentDomain.DomainUnload += OnShutdown;
            AppDomain.CurrentDomain.ProcessExit += OnShutdown;
        }

        /// <summary>Detaches subscriptions and forwards the first shutdown notification.</summary>
        /// <param name="sender">The shutdown notification source.</param>
        /// <param name="e">The shutdown event arguments.</param>
        private void OnShutdown(object sender, EventArgs e)
        {
            if (Interlocked.Exchange(ref _handled, 1) != 0)
            {
                return;
            }

            if (_dispatcher.TryGetTarget(out var dispatcher))
            {
                dispatcher.ShutdownFinished -= OnShutdown;
            }

            AppDomain.CurrentDomain.DomainUnload -= OnShutdown;
            AppDomain.CurrentDomain.ProcessExit -= OnShutdown;
            if (!_table.TryGetTarget(out var table))
            {
                return;
            }

            table.OnShutdown();
        }
    }
}

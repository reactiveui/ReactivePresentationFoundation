// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Threading;

namespace System.Windows;

#nullable disable annotations

/// <summary>Contains the thread-owned registry and identity-based weak source keys.</summary>
public abstract partial class WeakEventManager
{
    /// <summary>Stores managers and weak source entries for a single owning thread.</summary>
    private sealed partial class EventTable : IDisposable
    {
        /// <summary>The registry belonging to the current thread.</summary>
        [ThreadStatic]
        private static EventTable _current;

        /// <summary>The recursive lock shared by all managers registered on this thread.</summary>
        private readonly ReaderWriterLockSlim _lock = new(LockRecursionPolicy.SupportsRecursion);

        /// <summary>The registered event managers, indexed by manager type or named source event.</summary>
        private readonly Dictionary<object, WeakEventManager> _managers = [];

        /// <summary>The manager-specific data indexed by weak source identity.</summary>
        private readonly Dictionary<SourceKey, object> _data = [];

        /// <summary>The source keys whose removal must wait until direct enumeration has ended.</summary>
        private readonly List<SourceKey> _toRemove = [];

        /// <summary>The dispatcher captured at table creation.</summary>
        private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

        /// <summary>The mutation version, including value replacements that invalidate WPF's table enumerator.</summary>
        private int _dataVersion;

        /// <summary>Whether removals are deferred while the table is being enumerated directly.</summary>
        private bool _inPurge;

        /// <summary>Initializes a new instance of the <see cref="EventTable"/> class.</summary>
        private EventTable()
        {
        }

        /// <summary>Gets the table belonging to this thread, creating it when necessary.</summary>
        internal static EventTable Current => _current ??= Create();

        /// <summary>Gets or sets a value indicating whether automatic cleanup is enabled.</summary>
        internal bool IsCleanupEnabled { get; set; } = true;

        /// <summary>Releases the table's synchronization resources after its lifetime has ended.</summary>
        public void Dispose() => _lock.Dispose();

        /// <summary>Acquires a recursive read or write lock.</summary>
        /// <param name="write">Whether to acquire the write lock.</param>
        /// <returns>A scope that releases one matching lock acquisition.</returns>
        internal TableLock AcquireLock(bool write) => new(_lock, write);

        /// <summary>Finds the manager registered for a type.</summary>
        /// <param name="managerType">The manager type.</param>
        /// <returns>The manager, or null.</returns>
        internal WeakEventManager GetManager(Type managerType)
        {
            _ = _managers.TryGetValue(managerType, out var manager);
            return manager;
        }

        /// <summary>Finds the manager registered for a named source event.</summary>
        /// <param name="eventSourceType">The declared event source type.</param>
        /// <param name="eventName">The public event name.</param>
        /// <returns>The manager, or null.</returns>
        internal WeakEventManager GetManager(Type eventSourceType, string eventName)
        {
            _ = _managers.TryGetValue(new EventNameKey(eventSourceType, eventName), out var manager);
            return manager;
        }

        /// <summary>Stores the manager registered for a type.</summary>
        /// <param name="managerType">The manager type.</param>
        /// <param name="manager">The manager instance.</param>
        internal void SetManager(Type managerType, WeakEventManager manager) => _managers[managerType] = manager;

        /// <summary>Stores the manager registered for a named source event.</summary>
        /// <param name="eventSourceType">The declared event source type.</param>
        /// <param name="eventName">The public event name.</param>
        /// <param name="manager">The manager instance.</param>
        internal void SetManager(Type eventSourceType, string eventName, WeakEventManager manager) => _managers[new EventNameKey(eventSourceType, eventName)] = manager;

        /// <summary>Finds data without retaining the lookup source after the call.</summary>
        /// <param name="manager">The manager owning the entry.</param>
        /// <param name="source">The raw source key.</param>
        /// <returns>The entry's data, or null.</returns>
        internal object GetData(WeakEventManager manager, object source)
        {
            _ = _data.TryGetValue(new(manager, source), out var data);
            GC.KeepAlive(source);
            return data;
        }

        /// <summary>Stores data under a weak source identity key.</summary>
        /// <param name="manager">The manager owning the entry.</param>
        /// <param name="source">The raw source key.</param>
        /// <param name="data">The manager-specific data.</param>
        internal void SetData(WeakEventManager manager, object source, object data)
        {
            _data[new(manager, source)] = data;
            _dataVersion = unchecked(_dataVersion + 1);
            GC.KeepAlive(source);
        }

        /// <summary>Removes data using the raw source identity.</summary>
        /// <param name="manager">The manager owning the entry.</param>
        /// <param name="source">The raw source key.</param>
        internal void RemoveData(WeakEventManager manager, object source)
        {
            var key = new SourceKey(manager, source, _inPurge);
            if (_inPurge)
            {
                _toRemove.Add(key);
            }
            else
            {
                RemoveDataEntry(key);
            }

            GC.KeepAlive(source);
        }

        /// <summary>Creates the complete table before attaching its shutdown observer.</summary>
        /// <returns>The initialized table with shutdown registration attached.</returns>
        private static EventTable Create()
        {
            var table = new EventTable();
            table._cleanupHelper = CleanupHelper.Create(table._dispatcher, table.DoCleanup);
            _ = new ShutdownRegistration(table, table._dispatcher);
            return table;
        }

        /// <summary>Removes an existing entry and invalidates any direct table enumerator.</summary>
        /// <param name="key">The weak source key to remove.</param>
        private void RemoveDataEntry(SourceKey key)
        {
            if (!_data.Remove(key))
            {
                return;
            }

            _dataVersion = unchecked(_dataVersion + 1);
        }
    }

    /// <summary>Identifies an event by its declared source type and case-sensitive name.</summary>
    private sealed class EventNameKey : IEquatable<EventNameKey>
    {
        /// <summary>The source type supplied to the generic manager.</summary>
        private readonly Type _eventSourceType;

        /// <summary>The name supplied to the generic manager.</summary>
        private readonly string _eventName;

        /// <summary>The eagerly computed hash, preserving null-name failure before event reflection.</summary>
        private readonly int _hashCode;

        /// <summary>Initializes a new instance of the <see cref="EventNameKey"/> class.</summary>
        /// <param name="eventSourceType">The declared source type.</param>
        /// <param name="eventName">The public event name.</param>
        internal EventNameKey(Type eventSourceType, string eventName)
        {
            _eventSourceType = eventSourceType;
            _eventName = eventName;
            _hashCode = unchecked(eventSourceType.GetHashCode() + eventName.GetHashCode());
        }

        /// <summary>Compares the declared source type and ordinal event name.</summary>
        /// <param name="other">The key to compare.</param>
        /// <returns>Whether both keys identify the same named source event.</returns>
        public bool Equals(EventNameKey other) => other is not null && _eventSourceType == other._eventSourceType && string.Equals(_eventName, other._eventName, StringComparison.Ordinal);

        /// <summary>Compares an object with this named source event key.</summary>
        /// <param name="obj">The object to compare.</param>
        /// <returns>Whether the object identifies the same named source event.</returns>
        public override bool Equals(object obj) => obj is EventNameKey key && Equals(key);

        /// <summary>Returns the eagerly computed source-type and event-name hash.</summary>
        /// <returns>The cached hash code.</returns>
        public override int GetHashCode() => _hashCode;
    }

    /// <summary>Keys source data by manager and weak reference identity, even after a source dies.</summary>
    private sealed class SourceKey : IEquatable<SourceKey>
    {
        /// <summary>The source reference, which never extends the source's lifetime.</summary>
        private readonly WeakReference _source;

        /// <summary>The source retained only by a deferred removal lookup until its queue is drained.</summary>
        private readonly object _retainedSource;

        /// <summary>The identity hash captured while the source was alive.</summary>
        private readonly int _hashCode;

        /// <summary>Initializes a new instance of the <see cref="SourceKey"/> class.</summary>
        /// <param name="manager">The manager owning the data.</param>
        /// <param name="source">The raw source identity.</param>
        /// <param name="retainSource">Whether a deferred removal lookup must retain its source.</param>
        internal SourceKey(WeakEventManager manager, object source, bool retainSource = false)
        {
            Manager = manager;
            _source = new(source);
            _retainedSource = retainSource ? source : null;
            _hashCode = unchecked(manager.GetHashCode() + RuntimeHelpers.GetHashCode(source));
        }

        /// <summary>Gets the owner manager.</summary>
        internal WeakEventManager Manager { get; }

        /// <summary>Gets the live source, or null after collection.</summary>
        internal object Source => _retainedSource ?? _source.Target;

        /// <summary>Compares the manager and live source identity.</summary>
        /// <param name="other">The key to compare.</param>
        /// <returns>Whether the keys identify the same entry.</returns>
        public bool Equals(SourceKey other)
        {
            if (ReferenceEquals(this, other))
            {
                return true;
            }

            if (other is null || !ReferenceEquals(Manager, other.Manager) || _hashCode != other._hashCode)
            {
                return false;
            }

            var source = Source;
            return source is not null && ReferenceEquals(source, other.Source);
        }

        /// <summary>Compares an object with this identity key.</summary>
        /// <param name="obj">The object to compare.</param>
        /// <returns>Whether the object identifies the same entry.</returns>
        public override bool Equals(object obj) => obj is SourceKey key && Equals(key);

        /// <summary>Returns the cached manager and source identity hash.</summary>
        /// <returns>The cached hash code.</returns>
        public override int GetHashCode() => _hashCode;
    }

    /// <summary>Balances one recursive table-lock acquisition.</summary>
    private sealed class TableLock : IDisposable
    {
        /// <summary>A context whose waits cannot pump a caller's dispatcher.</summary>
        private static readonly SynchronizationContext NonPumpingContext = new();

        /// <summary>The acquired lock.</summary>
        private readonly ReaderWriterLockSlim _lock;

        /// <summary>Whether this scope acquired the writer lock.</summary>
        private readonly bool _write;

        /// <summary>Initializes a new instance of the <see cref="TableLock"/> class and enters the lock.</summary>
        /// <param name="tableLock">The table's lock.</param>
        /// <param name="write">Whether to enter the writer lock.</param>
        internal TableLock(ReaderWriterLockSlim tableLock, bool write)
        {
            _lock = tableLock;
            _write = write;
            ChangeLock(true);
        }

        /// <summary>Releases one recursive acquisition of the selected lock.</summary>
        public void Dispose() => ChangeLock(false);

        /// <summary>Acquires or releases the lock while temporarily disabling a caller's pumping context.</summary>
        /// <param name="acquire">Whether to enter rather than exit the selected lock.</param>
        private void ChangeLock(bool acquire)
        {
            var context = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(NonPumpingContext);
            try
            {
                if (_write)
                {
                    if (acquire)
                    {
                        _lock.EnterWriteLock();
                    }
                    else
                    {
                        _lock.ExitWriteLock();
                    }
                }
                else if (acquire)
                {
                    _lock.EnterReadLock();
                }
                else
                {
                    _lock.ExitReadLock();
                }
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(context);
            }
        }
    }
}

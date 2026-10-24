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

        /// <summary>The registered event managers, indexed by manager type.</summary>
        private readonly Dictionary<Type, WeakEventManager> _managers = [];

        /// <summary>The manager-specific data indexed by weak source identity.</summary>
        private readonly Dictionary<SourceKey, object> _data = [];

        /// <summary>The dispatcher captured at table creation.</summary>
        private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

        /// <summary>Initializes a new instance of the <see cref="EventTable"/> class.</summary>
        private EventTable()
        {
        }

        /// <summary>Gets the table belonging to this thread, creating it when necessary.</summary>
        internal static EventTable Current => _current ??= Create();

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

        /// <summary>Stores the manager registered for a type.</summary>
        /// <param name="managerType">The manager type.</param>
        /// <param name="manager">The manager instance.</param>
        internal void SetManager(Type managerType, WeakEventManager manager) => _managers[managerType] = manager;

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
            GC.KeepAlive(source);
        }

        /// <summary>Removes data using the raw source identity.</summary>
        /// <param name="manager">The manager owning the entry.</param>
        /// <param name="source">The raw source key.</param>
        internal void RemoveData(WeakEventManager manager, object source)
        {
            _ = _data.Remove(new(manager, source));
            GC.KeepAlive(source);
        }

        /// <summary>Creates the complete table before attaching its shutdown observer.</summary>
        /// <returns>The initialized table with shutdown registration attached.</returns>
        private static EventTable Create()
        {
            var table = new EventTable();
            _ = new ShutdownRegistration(table, table._dispatcher);
            return table;
        }
    }

    /// <summary>Keys source data by manager and weak reference identity, even after a source dies.</summary>
    private sealed class SourceKey : IEquatable<SourceKey>
    {
        /// <summary>The source reference, which never extends the source's lifetime.</summary>
        private readonly WeakReference _source;

        /// <summary>The identity hash captured while the source was alive.</summary>
        private readonly int _hashCode;

        /// <summary>Initializes a new instance of the <see cref="SourceKey"/> class.</summary>
        /// <param name="manager">The manager owning the data.</param>
        /// <param name="source">The raw source identity.</param>
        internal SourceKey(WeakEventManager manager, object source)
        {
            Manager = manager;
            _source = new(source);
            _hashCode = unchecked(manager.GetHashCode() + RuntimeHelpers.GetHashCode(source));
        }

        /// <summary>Gets the owner manager.</summary>
        internal WeakEventManager Manager { get; }

        /// <summary>Gets the live source, or null after collection.</summary>
        internal object Source => _source.Target;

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

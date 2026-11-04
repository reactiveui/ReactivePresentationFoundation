// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Separates shared entry synchronization from each dictionary's initialization and owner state.</summary>
public partial class ResourceDictionary
{
    /// <summary>Locks a captured backing before verifying its identity under instance state.</summary>
    /// <returns>The captured storage lease.</returns>
    private StorageLease LockStorage() => new(this);

    /// <summary>Gets the current backing synchronization identity without forcing a source load.</summary>
    /// <returns>The shared entry synchronization object.</returns>
    private Dictionary<object, object> GetStorageSyncRoot()
    {
        lock (_gate)
        {
            return _storage.Values;
        }
    }

    /// <summary>Locks one captured backing before the receiver's distinct state gate.</summary>
    private readonly ref struct StorageLease
    {
        /// <summary>The receiver state gate acquired after its captured shared storage.</summary>
        private readonly ResourceDictionaryState _state;

        /// <summary>The captured shared entries, unchanged by reentrant source adoption.</summary>
        private readonly Dictionary<object, object> _values;

        /// <summary>Initializes a new instance of the <see cref="StorageLease"/> struct.</summary>
        /// <param name="owner">The dictionary whose current entries are captured.</param>
        internal StorageLease(ResourceDictionary owner)
        {
            _state = owner._gate;
            while (true)
            {
                SharedStorage storage = Volatile.Read(ref owner._storage);
                Monitor.Enter(storage.Values);
                try
                {
                    Monitor.Enter(_state);
                }
                catch
                {
                    Monitor.Exit(storage.Values);
                    throw;
                }

                if (ReferenceEquals(storage, owner._storage))
                {
                    _values = storage.Values;
                    return;
                }

                Monitor.Exit(_state);
                Monitor.Exit(storage.Values);
            }
        }

        /// <summary>Gets the captured backing entries while their lock is held.</summary>
        internal Dictionary<object, object> Values => _values;

        /// <summary>Releases receiver state before releasing the captured backing.</summary>
        public void Dispose()
        {
            Monitor.Exit(_state);
            Monitor.Exit(_values);
        }
    }

    /// <summary>Retains one backing table whose identity can be shared by source-loaded dictionaries.</summary>
    private sealed class SharedStorage
    {
        /// <summary>Gets the local entries and their stable synchronization identity.</summary>
        internal Dictionary<object, object> Values { get; } = [];
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

#nullable disable annotations
namespace System.Xaml;

/// <summary>Stores and retrieves attached property values for object instances.</summary>
public static class AttachablePropertyServices
{
    /// <summary>Associates storage with instance identity without rooting instances.</summary>
    private static readonly ConditionalWeakTable<object, PropertyStorage> Properties = new();

    /// <summary>Copies an instance's attached properties to an array.</summary>
    /// <param name="instance">The instance that owns the properties.</param>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The first destination index.</param>
    public static void CopyPropertiesTo(object instance, KeyValuePair<AttachableMemberIdentifier, object>[] array, int index)
    {
        if (instance is null)
        {
            return;
        }

        if (instance is IAttachedPropertyStore store)
        {
            store.CopyPropertiesTo(array, index);
        }
        else if (Properties.TryGetValue(instance, out var storage))
        {
            ((ICollection<KeyValuePair<AttachableMemberIdentifier, object>>)storage.Snapshot).CopyTo(array, index);
        }
    }

    /// <summary>Gets the number of attached properties on an instance.</summary>
    /// <param name="instance">The instance that owns the properties.</param>
    /// <returns>The number of stored properties.</returns>
    public static int GetAttachedPropertyCount(object instance)
    {
        if (instance is null)
        {
            return 0;
        }

        if (instance is IAttachedPropertyStore store)
        {
            return store.PropertyCount;
        }

        return Properties.TryGetValue(instance, out var storage) ? storage.Snapshot.Count : 0;
    }

    /// <summary>Removes an instance's attached property.</summary>
    /// <param name="instance">The instance that owns the property.</param>
    /// <param name="name">The property identifier.</param>
    /// <returns>Whether the property was removed.</returns>
    public static bool RemoveProperty(object instance, AttachableMemberIdentifier name)
    {
        if (instance is null)
        {
            return false;
        }

        return instance is IAttachedPropertyStore store
            ? store.RemoveProperty(name)
            : Properties.TryGetValue(instance, out var storage) && storage.Remove(name);
    }

    /// <summary>Stores an attached property value on an instance.</summary>
    /// <param name="instance">The instance that owns the property.</param>
    /// <param name="name">The property identifier.</param>
    /// <param name="value">The property value.</param>
    public static void SetProperty(object instance, AttachableMemberIdentifier name, object value)
    {
        if (instance is null)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(name);
        if (instance is IAttachedPropertyStore store)
        {
            store.SetProperty(name, value);
        }
        else
        {
            Properties.GetValue(instance, static _ => new PropertyStorage()).Set(name, value);
        }
    }

    /// <summary>Attempts to retrieve an instance's attached property.</summary>
    /// <param name="instance">The instance that owns the property.</param>
    /// <param name="name">The property identifier.</param>
    /// <param name="value">Receives the property value.</param>
    /// <returns>Whether a non-null property value was found.</returns>
    public static bool TryGetProperty(object instance, AttachableMemberIdentifier name, out object value) =>
        TryGetProperty<object>(instance, name, out value);

    /// <summary>Attempts to retrieve an instance's attached property as the specified type.</summary>
    /// <typeparam name="T">The requested value type.</typeparam>
    /// <param name="instance">The instance that owns the property.</param>
    /// <param name="name">The property identifier.</param>
    /// <param name="value">Receives the typed value, or the type's default value.</param>
    /// <returns>Whether a non-null property value of the requested type was found.</returns>
    public static bool TryGetProperty<T>(object instance, AttachableMemberIdentifier name, out T value)
    {
        object stored = null;
        var found = false;
        if (instance is IAttachedPropertyStore store)
        {
            found = store.TryGetProperty(name, out stored);
        }
        else if (instance is not null && Properties.TryGetValue(instance, out var storage))
        {
            found = storage.Snapshot.TryGetValue(name, out stored);
        }

        if (found && stored is T typed)
        {
            value = typed;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    /// Publishes immutable snapshots atomically. Identifier hashing and equality may execute
    /// user code, so mutations use compare-and-swap instead of holding a lock.
    /// </summary>
    private sealed class PropertyStorage
    {
        /// <summary>The most recently published property snapshot.</summary>
        private Dictionary<AttachableMemberIdentifier, object> _snapshot = new();

        /// <summary>Gets the current read-only snapshot.</summary>
        public Dictionary<AttachableMemberIdentifier, object> Snapshot => Volatile.Read(ref _snapshot);

        /// <summary>Publishes a snapshot containing the supplied property value.</summary>
        /// <param name="name">The property identifier.</param>
        /// <param name="value">The property value.</param>
        public void Set(AttachableMemberIdentifier name, object value)
        {
            Dictionary<AttachableMemberIdentifier, object> before;
            Dictionary<AttachableMemberIdentifier, object> after;
            do
            {
                before = Snapshot;
                after = new(before) { [name] = value };
            }
            while (!ReferenceEquals(Interlocked.CompareExchange(ref _snapshot, after, before), before));
        }

        /// <summary>Publishes a snapshot without the specified property.</summary>
        /// <param name="name">The property identifier.</param>
        /// <returns>Whether the property was removed.</returns>
        public bool Remove(AttachableMemberIdentifier name)
        {
            Dictionary<AttachableMemberIdentifier, object> before;
            Dictionary<AttachableMemberIdentifier, object> after;
            do
            {
                before = Snapshot;
                after = new(before);
                if (!after.Remove(name))
                {
                    return false;
                }
            }
            while (!ReferenceEquals(Interlocked.CompareExchange(ref _snapshot, after, before), before));

            return true;
        }
    }
}

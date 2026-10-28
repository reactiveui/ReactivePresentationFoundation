// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core;

/// <summary>Composes accepted storage operations into one typed observer transition.</summary>
public sealed partial class ReactivePropertyStore
{
    /// <summary>Stores transactions by exact property identity without evaluating their values.</summary>
    private Dictionary<object, object>? _notificationTransactions;

    /// <summary>Coalesces notifications while leaving validation, storage acceptance and equality synchronous.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="property">The exact property identity.</param>
    /// <returns>A balanced notification lifetime; disposal publishes the first previous and last accepted value.</returns>
    /// <remarks>Acquisition performs no value reads or comparisons. Delivery compares the final pair once more, unless a physical publication explicitly included equal values.</remarks>
    internal IDisposable BeginNotificationTransaction<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        var transactions = _notificationTransactions ??= [];
        ref var pending = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(transactions, property, out _);
        pending ??= new NotificationTransaction<T>(this, property);
        var transaction = (NotificationTransaction<T>)pending;
        transaction.Depth++;
        return new NotificationLease<T>(this, transaction);
    }

    /// <summary>Validates the owning thread before consuming a balanced lifetime.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="owner">The owning store.</param>
    /// <param name="transaction">The composed transaction.</param>
    private sealed class NotificationLease<T>(ReactivePropertyStore owner, NotificationTransaction<T> transaction) : IDisposable
    {
        /// <summary>Retains a pending release until it is accepted on the owning thread.</summary>
        private NotificationTransaction<T>? _transaction = transaction;

        /// <summary>Releases exactly once, including after a failed off-thread disposal attempt.</summary>
        public void Dispose()
        {
            owner.VerifyAccess();
            var pending = _transaction;
            _transaction = null;
            pending?.Release();
        }
    }

    /// <summary>Retains typed accepted transitions without retaining observer snapshots.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="owner">The owning store.</param>
    /// <param name="property">The exact property identity.</param>
    private sealed class NotificationTransaction<T>(ReactivePropertyStore owner, ReactiveProperty<T> property)
    {
        /// <summary>Stores the first delivered previous value.</summary>
        private T _previous = default!;

        /// <summary>Stores the latest accepted current value.</summary>
        private T _current = default!;

        /// <summary>Reports whether an actual transition entered this transaction.</summary>
        private bool _hasChange;

        /// <summary>Retains an explicit physical publication even when the composed typed values are equal.</summary>
        private bool _publishEqualValues;

        /// <summary>Gets or sets the number of composed lifetimes.</summary>
        internal int Depth { get; set; }

        /// <summary>Records actual typed publication inputs without reading storage.</summary>
        /// <param name="previous">The prior published value.</param>
        /// <param name="current">The accepted current value.</param>
        /// <param name="publishEqualValues">Whether the actual publication includes equal typed values.</param>
        internal void Record(T previous, T current, bool publishEqualValues)
        {
            if (!_hasChange)
            {
                _previous = previous;
                _hasChange = true;
            }

            _current = current;
            _publishEqualValues |= publishEqualValues;
        }

        /// <summary>Removes the completed lifetime before observers may reenter or throw.</summary>
        internal void Release()
        {
            owner.VerifyAccess();
            Depth--;
            if (Depth != 0)
            {
                return;
            }

            _ = owner._notificationTransactions!.Remove(property);
            if (!_hasChange)
            {
                return;
            }

            owner.Notify(property, _previous, _current, publishEqualValues: _publishEqualValues);
        }
    }
}

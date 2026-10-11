// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core;

/// <summary>Composes accepted storage operations into one typed observer transition.</summary>
public sealed partial class ReactivePropertyStore
{
    /// <summary>Stores transactions by exact property identity without evaluating their values.</summary>
    private Dictionary<object, object>? _notificationTransactions;

    /// <summary>Retains lexical suspension stacks independently for each property.</summary>
    private Dictionary<object, object>? _notificationSuspensions;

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
        return transaction.Acquire();
    }

    /// <summary>Lets a physical operation publish independently of its surrounding typed transaction.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="property">The exact property identity.</param>
    /// <returns>A lexical scope that restores the surrounding transaction after nested operations complete.</returns>
    internal IDisposable SuspendNotificationTransaction<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        var suspensions = _notificationSuspensions ??= [];
        var previous = suspensions.GetValueOrDefault(property) as NotificationSuspension<T>;
        var transaction = _notificationTransactions?.GetValueOrDefault(property) as NotificationTransaction<T>;
        var suspension = new NotificationSuspension<T>(this, property, previous, transaction);
        _ = _notificationTransactions?.Remove(property);
        suspensions[property] = suspension;
        return suspension;
    }

    /// <summary>Restores the current lease's pending transition checkpoint without reverting accepted storage.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="property">The exact property identity.</param>
    internal void DiscardPendingNotificationTransaction<T>(ReactiveProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        var transaction = _notificationTransactions?.GetValueOrDefault(property) as NotificationTransaction<T>;
        transaction?.DiscardPending();
    }

    /// <summary>Captures pending typed publication history at a lexical operation boundary.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="Lease">The operation owning this checkpoint.</param>
    /// <param name="Previous">The enclosing transition's original previous value.</param>
    /// <param name="Current">The enclosing transition's latest accepted value.</param>
    /// <param name="HasChange">Whether the enclosing operation has pending history.</param>
    /// <param name="PublishEqualValues">Whether the enclosing history explicitly publishes equal values.</param>
    private readonly record struct NotificationCheckpoint<T>(NotificationLease<T> Lease, T Previous, T Current, bool HasChange, bool PublishEqualValues);

    /// <summary>Restores transaction authority in reverse acquisition order without resolving property values.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="owner">The owning property store.</param>
    /// <param name="property">The suspended property.</param>
    /// <param name="previous">The surrounding suspension.</param>
    /// <param name="transaction">The temporarily hidden transaction.</param>
    private sealed class NotificationSuspension<T>(
        ReactivePropertyStore owner,
        ReactiveProperty<T> property,
        NotificationSuspension<T>? previous,
        NotificationTransaction<T>? transaction) : IDisposable
    {
        /// <summary>Tracks successful restoration so disposal remains idempotent.</summary>
        private bool _disposed;

        /// <summary>Restores the exact surrounding transaction after all nested lifetimes complete.</summary>
        public void Dispose()
        {
            owner.VerifyAccess();
            if (_disposed)
            {
                return;
            }

            var suspensions = VerifyRestoration();
            _disposed = true;
            if (previous is null)
            {
                _ = suspensions.Remove(property);
            }
            else
            {
                suspensions[property] = previous;
            }

            if (transaction is null)
            {
                return;
            }

            (owner._notificationTransactions ??= [])[property] = transaction;
        }

        /// <summary>Validates lexical restoration before consuming this suspension.</summary>
        /// <returns>The suspension stack whose current frame belongs to this scope.</returns>
        private Dictionary<object, object> VerifyRestoration()
        {
            var suspensions = owner._notificationSuspensions!;
            if (ReferenceEquals(suspensions.GetValueOrDefault(property), this) &&
                owner._notificationTransactions?.ContainsKey(property) != true)
            {
                return suspensions;
            }

            throw new InvalidOperationException("Notification suspensions must be disposed after nested transactions and in reverse acquisition order.");
        }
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
            pending?.VerifyRelease(this);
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
        /// <summary>Retains operation checkpoints and lexical lease authority.</summary>
        private readonly Stack<NotificationCheckpoint<T>> _checkpoints = [];

        /// <summary>Stores the first delivered previous value.</summary>
        private T _previous = default!;

        /// <summary>Stores the latest accepted current value.</summary>
        private T _current = default!;

        /// <summary>Reports whether an actual transition entered this transaction.</summary>
        private bool _hasChange;

        /// <summary>Retains an explicit physical publication even when the composed typed values are equal.</summary>
        private bool _publishEqualValues;

        /// <summary>Captures the enclosing pending transition before composing a new operation.</summary>
        /// <returns>The balanced lease owning the new checkpoint.</returns>
        internal NotificationLease<T> Acquire()
        {
            var lease = new NotificationLease<T>(owner, this);
            _checkpoints.Push(new(lease, _previous, _current, _hasChange, _publishEqualValues));
            return lease;
        }

        /// <summary>Restores the enclosing pending transition while retaining the current balanced lifetime.</summary>
        internal void DiscardPending()
        {
            var checkpoint = _checkpoints.Peek();
            _previous = checkpoint.Previous;
            _current = checkpoint.Current;
            _hasChange = checkpoint.HasChange;
            _publishEqualValues = checkpoint.PublishEqualValues;
        }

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

        /// <summary>Rejects release while another lexical scope owns this property's notifications.</summary>
        /// <param name="lease">The lexical lease requesting release.</param>
        internal void VerifyRelease(NotificationLease<T> lease)
        {
            owner.VerifyAccess();
            if (ReferenceEquals(owner._notificationTransactions?.GetValueOrDefault(property), this) &&
                ReferenceEquals(_checkpoints.Peek().Lease, lease))
            {
                return;
            }

            throw new InvalidOperationException("Notification leases must be restored and released in reverse acquisition order.");
        }

        /// <summary>Removes the completed lifetime before observers may reenter or throw.</summary>
        internal void Release()
        {
            owner.VerifyAccess();
            _ = _checkpoints.Pop();
            if (_checkpoints.Count != 0)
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

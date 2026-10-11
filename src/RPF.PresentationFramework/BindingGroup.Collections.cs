// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls;

namespace System.Windows.Data;

/// <content>Provides proposal and guarded collection storage.</content>
public partial class BindingGroup
{
    /// <summary>Stores one weak subscription and the errors currently published for its source.</summary>
    /// <param name="subscription">The source subscription.</param>
    private sealed class NotifyDataErrorState(NotifyDataErrorSubscription subscription)
    {
        /// <summary>Gets the weak source subscription.</summary>
        internal NotifyDataErrorSubscription Subscription { get; } = subscription;

        /// <summary>Gets the currently published entity-level errors.</summary>
        internal List<ValidationError> Errors { get; } = [];
    }

    /// <summary>Weakly forwards one entity-error source without retaining the binding group.</summary>
    private sealed class NotifyDataErrorSubscription : IDisposable
    {
        /// <summary>Stores the weak group receiving changes while alive.</summary>
        private readonly WeakReference<BindingGroup> _owner;

        /// <summary>Stores the subscribed provider until disposal.</summary>
        private INotifyDataErrorInfo? _source;

        /// <summary>Stores whether the handler registration succeeded.</summary>
        private bool _registered;

        /// <summary>Initializes a new instance of the <see cref="NotifyDataErrorSubscription"/> class.</summary>
        /// <param name="owner">The group receiving changes while alive.</param>
        /// <param name="source">The entity-error source.</param>
        private NotifyDataErrorSubscription(BindingGroup owner, INotifyDataErrorInfo source)
        {
            _owner = new(owner);
            _source = source;
        }

        /// <summary>Gets whether the subscription has released its source.</summary>
        internal bool IsDisposed => _source is null;

        /// <inheritdoc/>
        public void Dispose()
        {
            var source = _source;
            if (source is null)
            {
                return;
            }

            if (_registered)
            {
                source.ErrorsChanged -= ErrorsChanged;
            }

            _source = null;
            _registered = false;
        }

        /// <summary>Creates and tracks an unregistered weak subscription.</summary>
        /// <param name="owner">The group receiving changes while alive.</param>
        /// <param name="source">The entity-error source.</param>
        /// <returns>The tracked subscription.</returns>
        internal static NotifyDataErrorSubscription Create(BindingGroup owner, INotifyDataErrorInfo source)
        {
            var subscription = new NotifyDataErrorSubscription(owner, source);
            owner._notifyDataErrorCleanup.Add(subscription);
            return subscription;
        }

        /// <summary>Registers the event handler after the owning dictionary contains this subscription.</summary>
        internal void Register()
        {
            if (_registered || _source is not { } source)
            {
                return;
            }

            source.ErrorsChanged += ErrorsChanged;
            _registered = true;
        }

        /// <summary>Forwards a change while the group remains alive, otherwise retires the handler.</summary>
        /// <param name="sender">The notification source.</param>
        /// <param name="args">The changed-error metadata.</param>
        private void ErrorsChanged(object? sender, DataErrorsChangedEventArgs args)
        {
            if (_source is { } source && _owner.TryGetTarget(out var owner))
            {
                owner.OnNotifyDataErrorsChanged(source);
                return;
            }

            Dispose();
        }
    }

    /// <summary>Retires source handlers when the binding group becomes unreachable.</summary>
    private sealed class NotifyDataErrorCleanup
    {
        /// <summary>Counts finalizer-time event-accessor failures that cannot escape.</summary>
        private static int _cleanupFailureCount;

        /// <summary>Stores subscriptions created over the lifetime of the group.</summary>
        private readonly List<NotifyDataErrorSubscription> _subscriptions = [];

        /// <summary>Finalizes an instance of the <see cref="NotifyDataErrorCleanup"/> class.</summary>
        ~NotifyDataErrorCleanup()
        {
            foreach (var subscription in _subscriptions)
            {
                try
                {
                    subscription.Dispose();
                }
                catch (Exception)
                {
                    _ = System.Threading.Interlocked.Increment(ref _cleanupFailureCount);
                }
            }
        }

        /// <summary>Tracks one subscription without retaining the group.</summary>
        /// <param name="subscription">The handler to retire with the group lifetime.</param>
        internal void Add(NotifyDataErrorSubscription subscription)
        {
            for (var index = _subscriptions.Count - 1; index >= 0; index--)
            {
                if (_subscriptions[index].IsDisposed)
                {
                    _subscriptions.RemoveAt(index);
                }
            }

            _subscriptions.Add(subscription);
        }
    }

    /// <summary>Stores one proposal and its live expression.</summary>
    private sealed class ProposedValue
    {
        /// <summary>Initializes a new instance of the <see cref="ProposedValue"/> class for a single-source binding.</summary>
        /// <param name="expression">The live expression that produced the proposal.</param>
        /// <param name="rawValue">The raw target value.</param>
        /// <param name="convertedValue">The converted source value.</param>
        internal ProposedValue(BindingExpression expression, object? rawValue, object? convertedValue)
        {
            Expression = expression;
            Item = expression.SourceItem!;
            PropertyName = expression.SourcePropertyName!;
            RawValue = rawValue;
            ConvertedValue = convertedValue;
        }

        /// <summary>Initializes a new instance of the <see cref="ProposedValue"/> class for one child of a multi-binding.</summary>
        /// <param name="multi">The aggregate expression whose child source the proposal belongs to.</param>
        /// <param name="proposal">The child's source item, property and raw value.</param>
        /// <param name="convertedValue">The converted source value.</param>
        internal ProposedValue(MultiBindingExpression multi, in MultiBindingExpression.ChildProposal proposal, object? convertedValue)
        {
            Multi = multi;
            ChildIndex = proposal.ChildIndex;
            Item = proposal.Item;
            PropertyName = proposal.PropertyName;
            RawValue = proposal.RawValue;
            ConvertedValue = convertedValue;
        }

        /// <summary>Gets the single-source expression that produced the proposal, or null for a multi-binding child.</summary>
        internal BindingExpression? Expression { get; }

        /// <summary>Gets the multi-binding that produced the proposal, or null for a single-source binding.</summary>
        internal MultiBindingExpression? Multi { get; }

        /// <summary>Gets the index of the multi-binding child that produced the proposal.</summary>
        internal int ChildIndex { get; }

        /// <summary>Gets the resolved source item.</summary>
        internal object Item { get; }

        /// <summary>Gets the resolved source property name.</summary>
        internal string PropertyName { get; }

        /// <summary>Gets the raw target value.</summary>
        internal object? RawValue { get; }

        /// <summary>Gets or sets the converted source value.</summary>
        internal object? ConvertedValue { get; set; }

        /// <summary>Gets or sets the one-way bindings that were initialized from this proposal and are refreshed when it is released.</summary>
        internal List<BindingExpression> Dependents { get; } = [];

        /// <summary>Gets whether conversion has supplied a non-sentinel value.</summary>
        internal bool HasConvertedValue => !ReferenceEquals(ConvertedValue, DependencyProperty.UnsetValue);
    }

    /// <summary>Synchronizes public collection edits with expression membership.</summary>
    /// <param name="owner">The group that owns the collection.</param>
    private sealed class BindingExpressionCollection(BindingGroup owner) : Collection<BindingExpressionBase>
    {
        /// <summary>Prevents owned collection mutations from reentering expression membership.</summary>
        private bool _ownedMutation;

        /// <summary>Inserts a member already linked from its expression.</summary>
        /// <param name="index">The insertion index.</param>
        /// <param name="expression">The expression to insert.</param>
        internal void InsertOwned(int index, BindingExpressionBase expression)
        {
            _ownedMutation = true;
            try
            {
                base.InsertItem(index, expression);
            }
            finally
            {
                _ownedMutation = false;
            }
        }

        /// <summary>Removes a member already unlinked from its expression.</summary>
        /// <param name="expression">The expression to remove.</param>
        internal void RemoveOwned(BindingExpressionBase expression)
        {
            var index = IndexOf(expression);
            if (index < 0)
            {
                return;
            }

            _ownedMutation = true;
            try
            {
                base.RemoveItem(index);
            }
            finally
            {
                _ownedMutation = false;
            }
        }

        /// <summary>Moves an already linked member.</summary>
        /// <param name="expression">The expression to move.</param>
        /// <param name="index">The destination index.</param>
        internal void MoveOwned(BindingExpressionBase expression, int index)
        {
            var current = IndexOf(expression);
            if (current < 0 || current == index)
            {
                return;
            }

            if ((uint)index >= (uint)Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            _ownedMutation = true;
            try
            {
                base.RemoveItem(current);
                base.InsertItem(index, expression);
            }
            finally
            {
                _ownedMutation = false;
            }
        }

        /// <inheritdoc/>
        protected override void InsertItem(int index, BindingExpressionBase item)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (_ownedMutation)
            {
                base.InsertItem(index, item);
                return;
            }

            if (Contains(item))
            {
                throw new ArgumentException("The binding expression already belongs to this group.", nameof(item));
            }

            item.SetBindingGroup(owner, true, index);
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            if (_ownedMutation)
            {
                base.RemoveItem(index);
                return;
            }

            this[index].SetBindingGroup(null, false);
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, BindingExpressionBase item)
        {
            ArgumentNullException.ThrowIfNull(item);
            var previous = this[index];
            if (ReferenceEquals(previous, item))
            {
                return;
            }

            previous.SetBindingGroup(null, false);
            item.SetBindingGroup(owner, true, index);
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            if (_ownedMutation)
            {
                base.ClearItems();
                return;
            }

            while (Count != 0)
            {
                this[^1].SetBindingGroup(null, false);
            }
        }
    }

    /// <summary>Rejects null rules while preserving WPF's mutable collection surface.</summary>
    private sealed class NonNullValidationRuleCollection : Collection<ValidationRule>
    {
        /// <inheritdoc/>
        protected override void InsertItem(int index, ValidationRule item)
        {
            ArgumentNullException.ThrowIfNull(item);
            base.InsertItem(index, item);
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, ValidationRule item)
        {
            ArgumentNullException.ThrowIfNull(item);
            base.SetItem(index, item);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Data;

/// <content>Owns weak notification-validation subscriptions.</content>
public sealed partial class BindingExpression
{
    /// <summary>Weakly forwards one notification source without retaining the binding target.</summary>
    private sealed class NotifyDataErrorSubscription : IDisposable
    {
        /// <summary>The subscription is active.</summary>
        private const int ActiveState = 0;

        /// <summary>The subscription is removing its event handler.</summary>
        private const int RetiringState = 1;

        /// <summary>The subscription has released its provider.</summary>
        private const int RetiredState = 2;

        /// <summary>Stores the weakly referenced binding expression.</summary>
        private readonly WeakReference<BindingExpression> _owner;

        /// <summary>Stores the subscribed provider until event retirement succeeds.</summary>
        private INotifyDataErrorInfo? _source;

        /// <summary>Stores the event-retirement state: zero is active, one is retiring, and two is retired.</summary>
        private int _disposeState;

        /// <summary>Stores whether registration started and therefore requires a matching removal attempt.</summary>
        private bool _registrationStarted;

        /// <summary>Tracks an application-owned event add accessor that has not yet returned.</summary>
        private bool _registering;

        /// <summary>Initializes a new instance of the <see cref="NotifyDataErrorSubscription"/> class.</summary>
        /// <param name="owner">The binding expression receiving changes while alive.</param>
        /// <param name="source">The long-lived application error source.</param>
        /// <param name="propertyName">The property queried when errors change.</param>
        internal NotifyDataErrorSubscription(BindingExpression owner, INotifyDataErrorInfo source, string propertyName)
        {
            _owner = new(owner);
            _source = source;
            PropertyName = propertyName;
        }

        /// <summary>Gets the application error source.</summary>
        public INotifyDataErrorInfo Source => _source ?? throw new ObjectDisposedException(nameof(NotifyDataErrorSubscription));

        /// <summary>Gets the property queried for current errors.</summary>
        public string PropertyName { get; }

        /// <summary>Gets whether the handler has already been removed.</summary>
        internal bool IsDisposed => System.Threading.Volatile.Read(ref _disposeState) == RetiredState;

        /// <inheritdoc/>
        public void Dispose()
        {
            if (System.Threading.Interlocked.CompareExchange(ref _disposeState, RetiringState, ActiveState) != ActiveState)
            {
                return;
            }

            if (_registering)
            {
                return;
            }

            RetireHandler();
        }

        /// <summary>Creates and tracks one fully initialized weak subscription before registration.</summary>
        /// <param name="owner">The binding expression receiving changes while alive.</param>
        /// <param name="source">The long-lived application error source.</param>
        /// <param name="propertyName">The property queried when errors change.</param>
        /// <returns>The unregistered subscription ready to publish into its owning slot.</returns>
        internal static NotifyDataErrorSubscription Create(BindingExpression owner, INotifyDataErrorInfo source, string propertyName)
        {
            var subscription = new NotifyDataErrorSubscription(owner, source, propertyName);
            owner.TrackNotifyDataErrorSubscription(subscription);
            return subscription;
        }

        /// <summary>Registers the handler after the owning slot can observe this subscription.</summary>
        internal void Register()
        {
            if (_registrationStarted)
            {
                return;
            }

            _registrationStarted = true;
            _registering = true;
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            try
            {
                Source.ErrorsChanged += ErrorsChanged;
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            _registering = false;
            if (System.Threading.Volatile.Read(ref _disposeState) == RetiringState)
            {
                try
                {
                    RetireHandler();
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }

            failure?.Throw();
        }

        /// <summary>Checks whether this subscription already represents the requested source.</summary>
        /// <param name="source">The requested source.</param>
        /// <param name="propertyName">The requested property name.</param>
        /// <returns>Whether the identity and query match.</returns>
        internal bool Matches(INotifyDataErrorInfo? source, string propertyName) =>
            ReferenceEquals(_source, source) && PropertyName == propertyName;

        /// <summary>Removes the registered handler and releases the provider, allowing a failed removal to be retried.</summary>
        private void RetireHandler()
        {
            try
            {
                var source = _source!;
                if (_registrationStarted)
                {
                    source.ErrorsChanged -= ErrorsChanged;
                }

                _source = null;
                System.Threading.Volatile.Write(ref _disposeState, RetiredState);
            }
            catch
            {
                System.Threading.Volatile.Write(ref _disposeState, ActiveState);
                throw;
            }
        }

        /// <summary>Forwards the event only while the weak binding owner remains alive.</summary>
        /// <param name="sender">The notification source.</param>
        /// <param name="args">The changed-error metadata.</param>
        private void ErrorsChanged(object? sender, DataErrorsChangedEventArgs args)
        {
            if (_owner.TryGetTarget(out var owner) && !owner.IsDetached)
            {
                owner.NotifyDataErrorsChanged();
                return;
            }

            Dispose();
        }
    }

    /// <summary>Owns source handlers through the binding's weak lifetime rather than the source's lifetime.</summary>
    private sealed class NotifyDataErrorCleanup
    {
        /// <summary>Counts event-accessor failures that could not safely escape the finalizer.</summary>
        private static int _cleanupFailureCount;

        /// <summary>Stores subscriptions created while the binding resolves changing owners and values.</summary>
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

        /// <summary>Tracks one subscription without retaining the binding key.</summary>
        /// <param name="subscription">The source handler to retire with the binding lifetime.</param>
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
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Observes admitted nonvisual source paths without rooting their receiving owners.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Finds the dependency property behind a CLR accessor: the one of the public field by convention, else the one registered by name.</summary>
    /// <param name="source">The actual path owner.</param>
    /// <param name="accessor">The exact observed property accessor.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The dependency property, or null for an ordinary CLR property.</returns>
    private DependencyProperty? FindObservedProperty(object source, object accessor, int index, string name)
    {
        var ordinary = accessor is Reflection.PropertyInfo && !TryGetParameterIndex(_segments[index].Name, out _);
        return ordinary ? FindDependencyProperty(source.GetType(), name) ?? DependencyProperty.FromName(name, source.GetType()) : null;
    }

    /// <summary>Attaches real source tokens only while this path observation remains current.</summary>
    /// <param name="source">The actual path owner.</param>
    /// <param name="accessor">The exact observed property accessor.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    private void ObserveNonvisualSource(object source, object accessor, int index, SourceRevision? revision)
    {
        var name = GetAccessorName(accessor)!;
        if (!IsCurrentRelativeSource(revision))
        {
            return;
        }

        var property = accessor as DependencyProperty;
        if (property is null)
        {
            ObserveNotification(source, accessor, name, index);
        }

        if (!IsCurrentRelativeSource(revision) || source is not DependencyObject dependencyObject ||
            dependencyObject is Freezable { IsFrozen: true })
        {
            return;
        }

        property ??= FindObservedProperty(source, accessor, index, name);
        if (property is null)
        {
            return;
        }

        var dependency = new NonvisualSourceSubscription(this, source, name, index, true);
        _dependencySubscriptions[index] = dependency;
        dependency.RegisterDependency(dependencyObject, property);
    }

    /// <summary>Chooses the CLR notification protocol without changing the supplied accessor identity.</summary>
    /// <param name="source">The property owner.</param>
    /// <param name="accessor">The exact property accessor.</param>
    /// <param name="name">The property notification name.</param>
    /// <param name="index">The path step index.</param>
    private void ObserveNotification(object source, object accessor, string name, int index)
    {
        if (source is INotifyPropertyChanged notifications)
        {
            var listener = new NonvisualSourceSubscription(this, source, name, index, false, accessor is BindingIndexerAccessor);
            _notificationSubscriptions[index] = listener;
            listener.RegisterNotification(notifications);
        }
        else if (accessor is PropertyDescriptor descriptor)
        {
            var listener = new NonvisualSourceSubscription(this, source, name, index, false);
            _notificationSubscriptions[index] = listener;
            listener.RegisterDescriptor(descriptor);
        }
    }

    /// <summary>Owns one producer token with weak observer and dispatcher edges.</summary>
    private sealed class NonvisualSourceSubscription : IDisposable, IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <summary>The weak receiving graph.</summary>
        private readonly WeakReference<BindingValueObserver> _observer;

        /// <summary>The weak owner-thread cleanup destination.</summary>
        private readonly WeakReference<Threading.Dispatcher> _dispatcher;

        /// <summary>The producer identity retained only by an active source token graph.</summary>
        private readonly object _producer;

        /// <summary>The observed name.</summary>
        private readonly string _name;

        /// <summary>The exact path slot.</summary>
        private readonly int _index;

        /// <summary>Identifies the dependency-source token array.</summary>
        private readonly bool _dependency;

        /// <summary>Whether this subscription observes WPF indexer notifications.</summary>
        private readonly bool _indexer;

        /// <summary>A cached callback whose target contains only a weak relay reference.</summary>
        private readonly Action _queued;

        /// <summary>The claimed producer token, including an in-progress INPC registration.</summary>
        private IDisposable? _subscription;

        /// <summary>Claims one owner-thread retirement.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="NonvisualSourceSubscription"/> class.</summary>
        /// <param name="observer">The weak receiver.</param>
        /// <param name="producer">The path owner.</param>
        /// <param name="name">The observed member.</param>
        /// <param name="index">The slot identity.</param>
        /// <param name="dependency">Whether the token observes a dependency property.</param>
        /// <param name="indexer">Whether the token observes an indexer.</param>
        [SuppressMessage("StyleSharp", "SST2403", Justification = "The final assignment stores only a private weak-reference thunk; no callout or publication occurs before return.")]
        internal NonvisualSourceSubscription(BindingValueObserver observer, object producer, string name, int index, bool dependency, bool indexer = false)
        {
            _observer = new(observer);
            _dispatcher = new(observer._target.Dispatcher);
            _producer = producer;
            _name = name;
            _index = index;
            _dependency = dependency;
            _indexer = indexer;
            _queued = new QueuedSourceChange(this).Invoke;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            var subscription = _subscription;
            _subscription = null;
            subscription?.Dispose();
        }

        /// <inheritdoc/>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => RequestChange();

        /// <inheritdoc/>
        public void OnError(Exception error) { }

        /// <inheritdoc/>
        public void OnCompleted() { }

        /// <summary>Uses the existing registration protocol, including retirement during an add accessor.</summary>
        /// <param name="source">The real INPC producer.</param>
        internal void RegisterNotification(INotifyPropertyChanged source)
        {
            var subscription = new NotificationSubscription(source, PropertyChanged);
            _subscription = subscription;
            subscription.Register();
        }

        /// <summary>Registers the exact descriptor's value-change protocol.</summary>
        /// <param name="descriptor">The supplied descriptor identity.</param>
        internal void RegisterDescriptor(PropertyDescriptor descriptor)
        {
            var subscription = new DescriptorSubscription(_producer, descriptor, DescriptorChanged);
            _subscription = subscription;
            subscription.Register();
        }

        /// <summary>Retires a token returned after a synchronous source callback already detached this relay.</summary>
        /// <param name="source">The dependency owner.</param>
        /// <param name="property">The observed dependency property.</param>
        internal void RegisterDependency(DependencyObject source, DependencyProperty property)
        {
            var subscription = source.ObserveChanges(property).Subscribe(this);
            if (_disposed)
            {
                subscription.Dispose();
                return;
            }

            _subscription = subscription;
        }

        /// <summary>Delivers a descriptor change through the guarded weak relay.</summary>
        /// <param name="sender">The descriptor's source.</param>
        /// <param name="args">The change arguments.</param>
        private void DescriptorChanged(object? sender, EventArgs args) => RequestChange();

        /// <summary>Filters immutable name data without inspecting owner-thread path arrays.</summary>
        /// <param name="sender">The application event sender.</param>
        /// <param name="args">The property notification.</param>
        private void PropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            if (!string.IsNullOrEmpty(args.PropertyName) && !string.Equals(args.PropertyName, _name, _indexer ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            {
                return;
            }

            RequestChange();
        }

        /// <summary>Queues only the weak thunk when a physical producer thread differs from the owner.</summary>
        private void RequestChange()
        {
            if (!_dispatcher.TryGetTarget(out var dispatcher))
            {
                return;
            }

            if (dispatcher.CheckAccess())
            {
                Deliver();
            }
            else if (!dispatcher.HasShutdownStarted && !dispatcher.HasShutdownFinished)
            {
                try
                {
                    _ = dispatcher.BeginInvoke(_queued);
                }
                catch (InvalidOperationException) when (dispatcher.HasShutdownStarted)
                {
                    // Shutdown won the scheduling race; leave the weak producer edge inert.
                }
            }
        }

        /// <summary>Checks owner-thread lifetime, producer and token identity before any refresh or pruning callout.</summary>
        private void Deliver()
        {
            if (!_dispatcher.TryGetTarget(out var dispatcher) || !dispatcher.CheckAccess() || _disposed)
            {
                return;
            }

            if (!_observer.TryGetTarget(out var observer))
            {
                Dispose();
                return;
            }

            var slot = _dependency ? observer._dependencySubscriptions[_index] : observer._notificationSubscriptions[_index];
            if (observer._disposed || !ReferenceEquals(observer._owners[_index], _producer) || !ReferenceEquals(slot, this))
            {
                Dispose();
                return;
            }

            observer.PublishChange();
        }

        /// <summary>Contains no dispatcher, source, token, target or strong relay reference.</summary>
        private sealed class QueuedSourceChange
        {
            /// <summary>The only state reachable through an unprocessed dispatcher callback.</summary>
            private readonly WeakReference<NonvisualSourceSubscription> _receiver;

            /// <summary>Initializes a new instance of the <see cref="QueuedSourceChange"/> class.</summary>
            /// <param name="receiver">The weak relay.</param>
            internal QueuedSourceChange(NonvisualSourceSubscription receiver) => _receiver = new(receiver);

            /// <summary>Delivers only while the token graph still has a real client.</summary>
            internal void Invoke()
            {
                if (!_receiver.TryGetTarget(out var receiver))
                {
                    return;
                }

                receiver.Deliver();
            }
        }
    }
}

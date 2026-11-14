// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Composes collection-view currency with ordinary property ownership.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Owns one current-item subscription for each parsed step.</summary>
    private readonly CurrencySubscription?[] _currencySubscriptions;

    /// <summary>Retains the CollectionViewSource whose view supplies the source object.</summary>
    private CollectionViewSource? _viewSource;

    /// <summary>Observes replacement of the normalized source view.</summary>
    private IDisposable? _viewSourceSubscription;

    /// <summary>Returns either an ordinary source or the view exposed by its collection-view source.</summary>
    /// <param name="source">The original source.</param>
    /// <param name="viewSource">The collection-view source selected for normalization.</param>
    /// <returns>The normalized binding source.</returns>
    private static object? GetNormalizedSource(object? source, CollectionViewSource? viewSource) => viewSource is null ? source : viewSource.View;

    /// <summary>Finds the collection view selected by one drill-in step.</summary>
    /// <param name="source">The preceding path value.</param>
    /// <param name="step">The current path step.</param>
    /// <param name="index">The path step index.</param>
    /// <returns>The selected view, if the step drills into currency.</returns>
    private ICollectionView? GetCurrentItemView(object? source, BindingPathStep step, int index)
    {
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled && source is not ICollectionView && (source is not IEnumerable || source is string))
        {
            return null;
        }

        if (!ShouldDrillIntoCurrentItem(source, step, index))
        {
            return null;
        }

        if (source is ICollectionView view)
        {
            return view;
        }

        return source is IEnumerable and not string ? CollectionViewSource.GetDefaultView(source) : null;
    }

    /// <summary>Determines whether a path step selects collection-view currency.</summary>
    /// <param name="source">The preceding path value.</param>
    /// <param name="step">The current path step.</param>
    /// <param name="index">The path step index.</param>
    /// <returns>Whether current-item traversal is required.</returns>
    private bool ShouldDrillIntoCurrentItem(object? source, BindingPathStep step, int index)
    {
        if (source is null || step.DrillIn == PathDrillIn.Never)
        {
            return false;
        }

        var accessor = _pathOwnerTypes[index] == source.GetType() && _pathProperties[index] is not PropertyDescriptor
            ? _pathProperties[index]
            : ResolveParameterAccessor(index);
        return step.DrillIn == PathDrillIn.Always || (accessor is null && PropertyPathIndexedAccessor.Resolve(source.GetType(), step.Name) is null);
    }

    /// <summary>Unwraps a CollectionViewSource unless the binding requests its object directly.</summary>
    /// <param name="source">The resolved source object.</param>
    /// <param name="revision">The current relative-source authority.</param>
    /// <returns>The source object or its configured view.</returns>
    private object? NormalizeSource(object? source, SourceRevision? revision)
    {
        source = NormalizeDataProvider(source, revision);
        if (!IsCurrentRelativeSource(revision))
        {
            return null;
        }

        var viewSource = _binding.BindsDirectlyToSource ? null : source as CollectionViewSource;
        if (ReferenceEquals(_viewSource, viewSource))
        {
            return GetNormalizedSource(source, viewSource);
        }

        return ReplaceViewSource(viewSource, revision) ? GetNormalizedSource(source, viewSource) : null;
    }

    /// <summary>Retires the previous source-view observation and installs the requested identity.</summary>
    /// <param name="viewSource">The new collection-view source.</param>
    /// <param name="revision">The current relative-source authority.</param>
    /// <returns>Whether the replacement remains current.</returns>
    private bool ReplaceViewSource(CollectionViewSource? viewSource, SourceRevision? revision)
    {
        var previous = _viewSourceSubscription;
        _viewSourceSubscription = null;
        _viewSource = viewSource;
        previous?.Dispose();
        if (!IsCurrentRelativeSource(revision))
        {
            return false;
        }

        return SubscribeToViewSource(viewSource, revision);
    }

    /// <summary>Observes changes to the normalized view when live observation is admitted.</summary>
    /// <param name="viewSource">The collection-view source to observe.</param>
    /// <param name="revision">The current relative-source authority.</param>
    /// <returns>Whether the subscription remains current.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "RCS1208",
        Justification = "Canonical WPF contract: staged weak-subscription retirement preserves registration ordering and stale-source cleanup.")]
    private bool SubscribeToViewSource(CollectionViewSource? viewSource, SourceRevision? revision)
    {
        if (viewSource is null || !(_target is FrameworkElement || _observeNonvisualSource))
        {
            return true;
        }

        var subscription = new SourceViewSubscription(this, viewSource);
        _viewSourceSubscription = subscription;
        try
        {
            subscription.Register();
        }
        catch
        {
            if (ReferenceEquals(_viewSourceSubscription, subscription))
            {
                _viewSourceSubscription = null;
            }

            subscription.Dispose();
            throw;
        }

        var isCurrent = IsCurrentRelativeSource(revision) && ReferenceEquals(_viewSource, viewSource);
        if (!isCurrent && ReferenceEquals(_viewSourceSubscription, subscription))
        {
            _viewSourceSubscription = null;
        }

        if (!isCurrent)
        {
            subscription.Dispose();
            return false;
        }

        return true;
    }

    /// <summary>Resolves a step's currency layer independently of its property layer.</summary>
    /// <param name="source">The preceding step's value.</param>
    /// <param name="step">The parsed member and drill policy.</param>
    /// <param name="index">The step index.</param>
    /// <param name="revision">The current relative-source authority.</param>
    /// <param name="emptyCurrency">Whether a selected view has no current item.</param>
    /// <returns>The member owner or directly selected current item.</returns>
    private object? ResolveCurrentItem(object? source, BindingPathStep step, int index, SourceRevision? revision, out bool emptyCurrency)
    {
        emptyCurrency = false;
        var view = GetCurrentItemView(source, step, index);

        var previous = _currencySubscriptions[index];
        if (!ReferenceEquals(previous?.View, view) && !ReplaceCurrencySubscription(view, index, revision))
        {
            return null;
        }

        if (view is null)
        {
            return step.DrillIn == PathDrillIn.Always ? null : source;
        }

        var current = view.CurrentItem;
        emptyCurrency = current is null;
        return current;
    }

    /// <summary>Replaces one step's currency listener while preserving the current refresh authority.</summary>
    /// <param name="view">The view selected by the path step.</param>
    /// <param name="index">The path step index.</param>
    /// <param name="revision">The current relative-source authority.</param>
    /// <returns>Whether replacement completed while the request remained current.</returns>
    private bool ReplaceCurrencySubscription(ICollectionView? view, int index, SourceRevision? revision)
    {
        ClearSubscriptions(index, revision, preserveMetadata: true);
        if (!IsCurrentRelativeSource(revision))
        {
            return false;
        }

        if (view is null || !(_target is FrameworkElement || _observeNonvisualSource || _sourceOnly))
        {
            return true;
        }

        var subscription = new CurrencySubscription(this, view, index);
        _currencySubscriptions[index] = subscription;
        subscription.Register();
        return true;
    }

    /// <summary>Relays queued currency callbacks without capturing their subscriptions strongly.</summary>
    private static class CurrencySubscriptionDelivery
    {
        /// <summary>Delivers a queued callback only while the weak subscription still exists.</summary>
        /// <param name="weak">The weak subscription identity.</param>
        internal static void Deliver(WeakReference<CurrencySubscription> weak)
        {
            if (!weak.TryGetTarget(out var subscription))
            {
                return;
            }

            subscription.Deliver();
        }
    }

    /// <summary>Refreshes normalization without allowing a long-lived source to retain its target.</summary>
    /// <param name="observer">The receiving observer.</param>
    /// <param name="source">The observed collection-view source.</param>
    private sealed class SourceViewSubscription(BindingValueObserver observer, CollectionViewSource source) : IDisposable, IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <summary>Stores the weak receiver.</summary>
        private readonly WeakReference<BindingValueObserver> _observer = new(observer);

        /// <summary>Stores the producer identity used to reject replaced registrations.</summary>
        private readonly CollectionViewSource _source = source;

        /// <summary>Stores the producer token after registration completes.</summary>
        private IDisposable? _subscription;

        /// <summary>Tracks retirement requested during or after registration.</summary>
        private bool _disposed;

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
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value)
        {
            if (_disposed)
            {
                return;
            }

            if (!_observer.TryGetTarget(out var target) || target._disposed ||
                !ReferenceEquals(target._viewSource, _source) || !ReferenceEquals(target._viewSourceSubscription, this))
            {
                Dispose();
                return;
            }

            target.RequestChange();
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => Dispose();

        /// <inheritdoc/>
        public void OnCompleted() => Dispose();

        /// <summary>Attaches the producer token and honors synchronous retirement during registration.</summary>
        internal void Register()
        {
            var subscription = _source.ObserveChanges(CollectionViewSource.ViewProperty).Subscribe(this);
            if (_disposed)
            {
                subscription.Dispose();
                return;
            }

            _subscription = subscription;
        }
    }

    /// <summary>Owns a currency event registration with weak receiver and queued-delivery edges.</summary>
    private sealed class CurrencySubscription : IDisposable
    {
        /// <summary>Stores the weak receiving observer.</summary>
        private readonly WeakReference<BindingValueObserver> _observer;

        /// <summary>Stores the dispatcher without retaining the binding target.</summary>
        private readonly WeakReference<Threading.Dispatcher> _dispatcher;

        /// <summary>Identifies the step slot owned by this registration.</summary>
        private readonly int _index;

        /// <summary>Tracks event registration callbacks.</summary>
        private bool _registering;

        /// <summary>Retires the registration before producer callbacks run.</summary>
        private bool _disposed;

        /// <summary>Whether current-changing registration was attempted.</summary>
        private bool _changingRegistered;

        /// <summary>Initializes a new instance of the <see cref="CurrencySubscription"/> class.</summary>
        /// <param name="observer">The weak receiving graph.</param>
        /// <param name="view">The current-item producer.</param>
        /// <param name="index">The owning path slot.</param>
        internal CurrencySubscription(BindingValueObserver observer, ICollectionView view, int index)
        {
            _observer = new(observer);
            _dispatcher = new(observer._target.Dispatcher);
            View = view;
            _index = index;
        }

        /// <summary>Gets the current-item producer.</summary>
        internal ICollectionView View { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            UnregisterUnlessRegistering();
        }

        /// <summary>Completes registration before honoring retirement from an event add callback.</summary>
        internal void Register()
        {
            _registering = true;
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            try
            {
                View.CurrentChanged += CurrentChanged;
                if (!_disposed && _observer.TryGetTarget(out var observer) && observer._sourceOnly)
                {
                    _changingRegistered = true;
                    View.CurrentChanging += CurrentChanging;
                }
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            _registering = false;
            if (_disposed)
            {
                failure = UnregisterAfterRegistration(failure);
            }

            failure?.Throw();
        }

        /// <summary>Rejects retired currency callbacks before refreshing the current path.</summary>
        internal void Deliver()
        {
            if (_disposed)
            {
                return;
            }

            if (!_observer.TryGetTarget(out var observer))
            {
                Dispose();
                return;
            }

            if (observer._disposed || !ReferenceEquals(observer._currencySubscriptions[_index], this))
            {
                Dispose();
                return;
            }

            observer.PublishCurrencyChange();
        }

        /// <summary>Removes the listener unless an event-add callback still owns registration.</summary>
        private void UnregisterUnlessRegistering()
        {
            if (_registering)
            {
                return;
            }

            UnregisterAfterRegistration(null)?.Throw();
        }

        /// <summary>Removes a listener retired during registration while retaining the first failure.</summary>
        /// <param name="failure">The registration failure, if one occurred.</param>
        /// <returns>The registration failure or subsequent cleanup failure.</returns>
        private Runtime.ExceptionServices.ExceptionDispatchInfo? UnregisterAfterRegistration(Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
        {
            if (_changingRegistered)
            {
                _changingRegistered = false;
                try
                {
                    View.CurrentChanging -= CurrentChanging;
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }

            try
            {
                View.CurrentChanged -= CurrentChanged;
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            return failure;
        }

        /// <summary>Commits a pending target edit before the view changes its current item.</summary>
        /// <param name="sender">The producing view.</param>
        /// <param name="args">The current-item change.</param>
        private void CurrentChanging(object? sender, CurrentChangingEventArgs args)
        {
            if (_disposed || !_observer.TryGetTarget(out var observer) || observer._disposed ||
                !ReferenceEquals(observer._currencySubscriptions[_index], this))
            {
                return;
            }

            observer.CurrencyChanging?.Invoke();
        }

        /// <summary>Queues currency changes on the target's dispatcher.</summary>
        /// <param name="sender">The producing view.</param>
        /// <param name="args">The current-item change.</param>
        private void CurrentChanged(object? sender, EventArgs args)
        {
            if (!_dispatcher.TryGetTarget(out var dispatcher))
            {
                return;
            }

            if (dispatcher.CheckAccess())
            {
                Deliver();
                return;
            }

            if (dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
            {
                return;
            }

            QueueDelivery(dispatcher);
        }

        /// <summary>Queues one weak delivery on the target dispatcher.</summary>
        /// <param name="dispatcher">The target dispatcher.</param>
        private void QueueDelivery(Threading.Dispatcher dispatcher)
        {
            var weak = new WeakReference<CurrencySubscription>(this);
            _ = dispatcher.BeginInvoke(() => CurrencySubscriptionDelivery.Deliver(weak));
        }
    }
}

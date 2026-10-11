// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Composes provider loading and weak result observation with source resolution.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Identifies the provider supplying the current source root.</summary>
    private DataSourceProvider? _dataProvider;

    /// <summary>Owns the current provider's weak notification registration.</summary>
    private DataProviderSubscription? _dataProviderSubscription;

    /// <summary>Starts a provider and exposes its result unless the provider itself was requested.</summary>
    /// <param name="source">The resolved source.</param>
    /// <param name="revision">The current source authority.</param>
    /// <returns>The provider result or ordinary source.</returns>
    private object? NormalizeDataProvider(object? source, SourceRevision? revision)
    {
        var provider = _binding.BindsDirectlyToSource ? null : source as DataSourceProvider;
        if (ReferenceEquals(_dataProvider, provider))
        {
            return provider is null ? source : provider.Data;
        }

        var previous = _dataProviderSubscription;
        _dataProviderSubscription = null;
        _dataProvider = provider;
        previous?.Dispose();
        if (!IsCurrentRelativeSource(revision) || provider is null)
        {
            return source;
        }

        if (ShouldObserveDataProvider())
        {
            var subscription = new DataProviderSubscription(this, provider);
            _dataProviderSubscription = subscription;
            subscription.Register();
        }

        provider.InitialLoad();
        return IsCurrentRelativeSource(revision) && ReferenceEquals(_dataProvider, provider) ? provider.Data : null;
    }

    /// <summary>Reports whether this binding listens for source replacement notifications.</summary>
    /// <returns>Whether to observe provider results.</returns>
    private bool ShouldObserveDataProvider() => _target is FrameworkElement || _observeNonvisualSource || _sourceOnly;

    /// <summary>Observes provider results without retaining the binding target.</summary>
    /// <param name="observer">The receiving observer.</param>
    /// <param name="provider">The result producer.</param>
    private sealed class DataProviderSubscription(BindingValueObserver observer, DataSourceProvider provider) : IDisposable, IWeakEventListener
    {
        /// <summary>Stores the weak receiver.</summary>
        private readonly WeakReference<BindingValueObserver> _observer = new(observer);

        /// <summary>Tracks retirement of the event registration.</summary>
        private bool _disposed;

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            DataChangedEventManager.RemoveListener(provider, this);
        }

        /// <inheritdoc/>
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            if (managerType != typeof(DataChangedEventManager))
            {
                return false;
            }

            if (_disposed || !_observer.TryGetTarget(out var target) || target._disposed ||
                !ReferenceEquals(target._dataProvider, provider) || !ReferenceEquals(target._dataProviderSubscription, this))
            {
                return true;
            }

            target.RequestChange();
            return true;
        }

        /// <summary>Installs the weak producer listener before initial loading can publish.</summary>
        internal void Register() => DataChangedEventManager.AddListener(provider, this);
    }
}

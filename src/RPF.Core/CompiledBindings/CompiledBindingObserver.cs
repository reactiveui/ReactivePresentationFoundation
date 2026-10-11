// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;

namespace RPF.Core.CompiledBindings;

/// <summary>Owns the explicitly generated notification subscriptions for one source route.</summary>
public sealed class CompiledBindingObserver : IDisposable
{
    /// <summary>The route invalidation callback.</summary>
    private readonly Action _changed;

    /// <summary>The owned subscription release callbacks.</summary>
    private readonly List<Action> _detach = [];

    /// <summary>Whether this owned lifetime has ended.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="CompiledBindingObserver"/> class.</summary>
    /// <param name="changed">The route invalidation callback.</param>
    public CompiledBindingObserver(Action changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        _changed = changed;
    }

    /// <summary>Observes a statically selected property or collection indexer.</summary>
    /// <param name="source">The object owning the property.</param>
    /// <param name="propertyName">The property name, or Item[] for a collection indexer.</param>
    public void Observe(object? source, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(propertyName);
        if (_disposed)
        {
            return;
        }

        if (source is INotifyPropertyChanged properties)
        {
            void Handler(object? _, PropertyChangedEventArgs args)
            {
                if (_disposed || (!string.IsNullOrEmpty(args.PropertyName) && args.PropertyName != propertyName))
                {
                    return;
                }

                _changed();
            }

            properties.PropertyChanged += Handler;
            RetainDetach(() => properties.PropertyChanged -= Handler);
        }

        if (source is INotifyCollectionChanged collection && (propertyName.Length == 0 || propertyName is "Item[]" or "Item"))
        {
            NotifyCollectionChangedEventHandler handler = (_, _) =>
            {
                if (_disposed)
                {
                    return;
                }

                _changed();
            };

            collection.CollectionChanged += handler;
            RetainDetach(() => collection.CollectionChanged -= handler);
        }
    }

    /// <summary>Observes a statically resolved dependency-property stream.</summary>
    /// <typeparam name="T">The stream notification type.</typeparam>
    /// <param name="changes">The source property's change stream.</param>
    public void Observe<T>(IObservable<T> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (_disposed)
        {
            return;
        }

        var subscription = changes.Subscribe(new StreamObserver<T>(this));
        if (_disposed)
        {
            subscription.Dispose();
            return;
        }

        RetainDetach(subscription.Dispose);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var detach in _detach)
        {
            detach();
        }

        _detach.Clear();
    }

    /// <summary>Retires subscriptions acquired during a reentrant source replacement.</summary>
    /// <param name="detach">The newly acquired subscription's release callback.</param>
    private void RetainDetach(Action detach)
    {
        if (_disposed)
        {
            detach();
            return;
        }

        _detach.Add(detach);
    }

    /// <summary>Forwards typed property stream invalidations.</summary>
    /// <typeparam name="T">The source notification type.</typeparam>
    /// <param name="owner">The route subscription owner.</param>
    private sealed class StreamObserver<T>(CompiledBindingObserver owner) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnNext(T value)
        {
            if (owner._disposed)
            {
                return;
            }

            owner._changed();
        }

        /// <inheritdoc/>
        public void OnError(Exception error) { }

        /// <inheritdoc/>
        public void OnCompleted() { }
    }
}

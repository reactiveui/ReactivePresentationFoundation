// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Updates a writable CLR property from one source property and follows source notifications.</summary>
public sealed class BindingExpression : IDisposable
{
    /// <summary>Stores the target.</summary>
    private readonly FrameworkElement _target;

    /// <summary>Stores the property.</summary>
    private readonly string _property;

    /// <summary>Stores the binding.</summary>
    private readonly Binding _binding;

    /// <summary>Stores the source.</summary>
    private INotifyPropertyChanged? _source;

    /// <summary>Stores the observed source.</summary>
    private object? _observedSource;

    /// <summary>Stores the property subscription.</summary>
    private IDisposable? _propertySubscription;

    /// <summary>Stores the disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name = "target">The target value.</param>
    /// <param name = "property">The property value.</param>
    /// <param name = "binding">The binding value.</param>
    internal BindingExpression(FrameworkElement target, string property, Binding binding)
    {
        _target = target;
        _property = property;
        _binding = binding;
        target.DataContextChanged += ContextChanged;
    }

    /// <summary>Performs the refresh operation.</summary>
    public void Refresh()
    {
        _target.VerifyAccess();
        if (_disposed)
        {
            return;
        }

        var source = _binding.Source ?? (_binding.RelativeSource is null ? _target.DataContext : _target.TemplatedParent);
        if (!ReferenceEquals(_observedSource, source))
        {
            ObserveSource(source);
        }

        if (source is null)
        {
            return;
        }

        var sourceProperty = source.GetType().GetProperty(_binding.Path) ?? throw new InvalidOperationException($"Binding path '{_binding.Path}' is not present on {source.GetType().Name}.");
        var targetProperty = _target.GetType().GetProperty(_property) ?? throw new InvalidOperationException($"Binding target '{_property}' does not exist.");
        targetProperty.SetValue(_target, sourceProperty.GetValue(source));
        _target.InvalidateVisual();
    }

    /// <summary>Performs the dispose operation.</summary>
    public void Dispose()
    {
        _target.VerifyAccess();
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _target.DataContextChanged -= ContextChanged;
        if (_source is not null)
        {
            _source.PropertyChanged -= SourceChanged;
        }

        _source = null;
        _observedSource = null;
        _propertySubscription?.Dispose();
        _propertySubscription = null;
    }

    /// <summary>Replaces the subscriptions for the current binding source.</summary>
    /// <param name="source">The source to observe.</param>
    private void ObserveSource(object? source)
    {
        if (_source is not null)
        {
            _source.PropertyChanged -= SourceChanged;
        }

        _propertySubscription?.Dispose();
        _propertySubscription = null;
        _observedSource = source;
        _source = source as INotifyPropertyChanged;
        if (_source is not null)
        {
            _source.PropertyChanged += SourceChanged;
        }

        if (source is not DependencyObject dependencyObject)
        {
            return;
        }

        var field = source.GetType().GetField(
            $"{_binding.Path}Property",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.FlattenHierarchy);
        if (field?.GetValue(null) is not DependencyProperty property)
        {
            return;
        }

        _propertySubscription = dependencyObject.ObserveChanges(property).Subscribe(new PropertyObserver(this));
    }

    /// <summary>Performs the context changed operation.</summary>
    /// <param name = "sender">The sender value.</param>
    /// <param name = "e">The e value.</param>
    private void ContextChanged(object? sender, EventArgs e) => Refresh();

    /// <summary>Performs the source changed operation.</summary>
    /// <param name = "sender">The sender value.</param>
    /// <param name = "e">The e value.</param>
    private void SourceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != _binding.Path)
        {
            return;
        }

        RequestRefresh();
    }

    /// <summary>Performs the request refresh operation.</summary>
    private void RequestRefresh()
    {
        if (_target.CheckAccess())
        {
            Refresh();
        }
        else
        {
            _ = _target.Dispatcher.BeginInvoke(Refresh);
        }
    }

    /// <summary>Provides property observer behavior.</summary>
    /// <param name = "binding">The binding value.</param>
    private sealed class PropertyObserver(BindingExpression binding) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <summary>Performs the on next operation.</summary>
        /// <param name = "value">The value.</param>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => binding.RequestRefresh();

        /// <summary>Performs the on error operation.</summary>
        /// <param name = "error">The error value.</param>
        public void OnError(Exception error)
        {
        }

        /// <summary>Performs the on completed operation.</summary>
        public void OnCompleted()
        {
        }
    }
}

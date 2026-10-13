// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Synchronizes a source property path with a target property.</summary>
public sealed class BindingExpression : IDisposable
{
    /// <summary>Stores the target value.</summary>
    private readonly FrameworkElement _target;

    /// <summary>Stores the property value.</summary>
    private readonly Reflection.PropertyInfo? _property;

    /// <summary>Stores the dependencyProperty value.</summary>
    private readonly DependencyProperty? _dependencyProperty;

    /// <summary>Stores the binding value.</summary>
    private readonly Binding _binding;

    /// <summary>Stores the source value.</summary>
    private readonly BindingValueObserver _source;

    /// <summary>Stores the mode value.</summary>
    private readonly BindingMode _mode;

    /// <summary>Stores the trigger value.</summary>
    private readonly UpdateSourceTrigger _trigger;

    /// <summary>Stores whether the target belongs to a template.</summary>
    private readonly bool _template;

    /// <summary>Stores the targetSubscription value.</summary>
    private IDisposable? _targetSubscription;

    /// <summary>Stores the updating value.</summary>
    private bool _updating;

    /// <summary>Stores the disposed value.</summary>
    private bool _disposed;

    /// <summary>Stores the source identity used by one-time bindings.</summary>
    private object? _oneTimeSource;

    /// <summary>Stores whether an initial transfer has completed.</summary>
    private bool _initialized;

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target dependency property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the target is a template value.</param>
    internal BindingExpression(FrameworkElement target, DependencyProperty property, Binding binding, bool template)
        : this(target, null, property, binding, template)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target CLR property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the target is a template value.</param>
    internal BindingExpression(FrameworkElement target, Reflection.PropertyInfo property, Binding binding, bool template)
        : this(target, property, null, binding, template)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target CLR property, when required.</param>
    /// <param name="dependencyProperty">The target dependency property, when present.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the target is a template value.</param>
    private BindingExpression(FrameworkElement target, Reflection.PropertyInfo? property, DependencyProperty? dependencyProperty, Binding binding, bool template)
    {
        _target = target;
        _binding = binding;
        _template = template;
        _property = property;
        _dependencyProperty = dependencyProperty;
        var metadata = dependencyProperty?.GetMetadata(target.GetType()) as FrameworkPropertyMetadata;
        var defaultMode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        _mode = binding.Mode == BindingMode.Default ? defaultMode : binding.Mode;
        _trigger = binding.UpdateSourceTrigger == UpdateSourceTrigger.Default ? metadata?.DefaultUpdateSourceTrigger ?? UpdateSourceTrigger.PropertyChanged : binding.UpdateSourceTrigger;
        _source = new(target, binding, SourceChanged);
    }

    /// <summary>Gets whether the expression supplies a template value.</summary>
    internal bool IsTemplate => _template;

    /// <summary>Gets whether a target assignment keeps this source-writing expression.</summary>
    internal bool PreservesTargetAssignment => WritesSource;

    /// <summary>Gets processes binding property synchronization.</summary>
    private bool WritesSource => _mode is BindingMode.TwoWay or BindingMode.OneWayToSource;

    /// <summary>Refreshes the binding after a context change.</summary>
    public void Refresh()
    {
        _target.VerifyAccess();
        if (_disposed)
        {
            return;
        }

        if (!_initialized)
        {
            if (WritesSource && _dependencyProperty is not null)
            {
                _targetSubscription = _target.ObserveChanges(_dependencyProperty).Subscribe(new TargetObserver(this));
            }

            _target.LostFocus += TargetLostFocus;
        }

        _source.Refresh();
        if (_mode == BindingMode.OneTime && _initialized && ReferenceEquals(_oneTimeSource, _source.Root))
        {
            return;
        }

        _oneTimeSource = _source.Root;
        _initialized = true;
        if (_mode == BindingMode.OneWayToSource)
        {
            UpdateSource();
        }
        else
        {
            TransferTargetValue();
        }
    }

    /// <summary>Copies the current source value to the target.</summary>
    public void UpdateTarget() => TransferTargetValue(true);

    /// <summary>Copies the current target value to the source.</summary>
    public void UpdateSource()
    {
        _target.VerifyAccess();
        if (_disposed || _updating || !WritesSource)
        {
            return;
        }

        _updating = true;
        try
        {
            var value = _dependencyProperty is { } dependencyProperty ? _target.GetValue(dependencyProperty) : GetClrProperty().GetValue(_target);
            if (_binding.Converter is { } converter)
            {
                value = converter.ConvertBack(value, _source.ValueType, _binding.ConverterParameter, _binding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture);
            }

            if (!ReferenceEquals(value, Binding.DoNothing) && !ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                _source.SetValue(value);
            }
        }
        finally
        {
            _updating = false;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _target.VerifyAccess();
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _source.Dispose();
        _targetSubscription?.Dispose();
        _target.LostFocus -= TargetLostFocus;
    }

    /// <summary>Copies the already resolved source value to the target.</summary>
    /// <param name="refreshSource">Whether to resolve the source before transfer.</param>
    private void TransferTargetValue(bool refreshSource = false)
    {
        _target.VerifyAccess();
        if (_disposed || _updating || _mode == BindingMode.OneWayToSource)
        {
            return;
        }

        _updating = true;
        try
        {
            var value = GetSourceValue(refreshSource);
            if (_binding.Converter is { } converter)
            {
                value = converter.Convert(
                    value,
                    _dependencyProperty?.PropertyType ?? GetClrProperty().PropertyType,
                    _binding.ConverterParameter,
                    _binding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture);
            }

            if (ReferenceEquals(value, Binding.DoNothing) || ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                return;
            }

            PublishTargetValue(value);
        }
        finally
        {
            _updating = false;
        }
    }

    /// <summary>Publishes the value through the target's property layer.</summary>
    /// <param name="value">The resolved source value.</param>
    private void PublishTargetValue(object? value)
    {
        if (_dependencyProperty is not { } property)
        {
            GetClrProperty().SetValue(_target, value);
            _target.InvalidateVisual();
            return;
        }

        if (_template)
        {
            _target.SetTemplateValue(property, value);
        }
        else
        {
            _target.SetCurrentValue(property, value);
        }
    }

    /// <summary>Gets the CLR metadata for a target without a dependency property.</summary>
    /// <returns>The target CLR property.</returns>
    private Reflection.PropertyInfo GetClrProperty() => _property ?? throw new InvalidOperationException("The binding target has no CLR property.");

    /// <summary>Gets the source value, resolving the path when requested.</summary>
    /// <param name="refreshSource">Whether to resolve the source.</param>
    /// <returns>The current source value.</returns>
    private object? GetSourceValue(bool refreshSource)
    {
        if (refreshSource)
        {
            _source.Refresh();
        }

        return _source.Value;
    }

    /// <summary>Processes binding property synchronization.</summary>
    private void SourceChanged()
    {
        if (_mode == BindingMode.OneTime && !ReferenceEquals(_oneTimeSource, _source.Root))
        {
            Refresh();
            return;
        }

        if (_mode is not (BindingMode.OneWay or BindingMode.TwoWay))
        {
            return;
        }

        TransferTargetValue();
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="sender">The sender value.</param>
    /// <param name="args">The args value.</param>
    private void TargetLostFocus(object? sender, RoutedEventArgs args)
    {
        if (_trigger != UpdateSourceTrigger.LostFocus)
        {
            return;
        }

        UpdateSource();
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="expression">The expression value.</param>
    private sealed class TargetObserver(BindingExpression expression) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <summary>Processes binding property synchronization.</summary>
        /// <param name="value">The value.</param>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value)
        {
            if (expression._trigger != UpdateSourceTrigger.PropertyChanged)
            {
                return;
            }

            expression.UpdateSource();
        }

        /// <summary>Processes binding property synchronization.</summary>
        /// <param name="error">The error value.</param>
        public void OnError(Exception error) { }

        /// <summary>Processes binding property synchronization.</summary>
        public void OnCompleted() { }
    }
}

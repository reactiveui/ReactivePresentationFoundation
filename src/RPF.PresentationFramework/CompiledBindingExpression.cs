// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using RPF.Core.CompiledBindings;

namespace RPF.CompiledBindings;

/// <summary>Owns one compiled source and its ordinary framework expression lifetime.</summary>
/// <typeparam name="TValue">The source leaf type.</typeparam>
public sealed class CompiledBindingExpression<TValue> : BindingExpressionBase
{
    /// <summary>The retained compiled binding definition.</summary>
    private readonly CompiledBinding<TValue> _binding;

    /// <summary>The portable transfer and update coordinator.</summary>
    private readonly CompiledBindingController<TValue> _controller;

    /// <summary>Whether this expression supplies the template layer.</summary>
    private readonly bool _template;

    /// <summary>Whether the target only supplies source values.</summary>
    private readonly bool _oneWayToSource;

    /// <summary>The target edit subscription.</summary>
    private IDisposable? _targetSubscription;

    /// <summary>Whether target observers have been acquired.</summary>
    private bool _initialized;

    /// <summary>Initializes a new instance of the <see cref="CompiledBindingExpression{TValue}"/> class.</summary>
    /// <param name="target">The receiving element.</param>
    /// <param name="property">The receiving property.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="template">Whether this is a template-layer expression.</param>
    /// <param name="source">The independently owned typed source.</param>
    internal CompiledBindingExpression(FrameworkElement target, DependencyProperty property, CompiledBinding<TValue> binding, bool template, ICompiledBindingSource<TValue> source)
        : base(target, property, binding)
    {
        _binding = binding;
        _template = template;
        var mode = binding.ResolveMode(target, property);
        _oneWayToSource = mode == BindingMode.OneWayToSource;
        var direction = mode switch
        {
            BindingMode.TwoWay => CompiledBindingDirection.TwoWay,
            BindingMode.OneTime => CompiledBindingDirection.OneTime,
            BindingMode.OneWayToSource => CompiledBindingDirection.OneWayToSource,
            _ => CompiledBindingDirection.OneWay,
        };
        var trigger = binding.UpdateSourceTrigger == UpdateSourceTrigger.Default
            ? (property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata)?.DefaultUpdateSourceTrigger ?? UpdateSourceTrigger.PropertyChanged
            : binding.UpdateSourceTrigger;
        var update = trigger switch
        {
            UpdateSourceTrigger.LostFocus => CompiledBindingUpdateTrigger.LostFocus,
            UpdateSourceTrigger.Explicit => CompiledBindingUpdateTrigger.Explicit,
            _ => CompiledBindingUpdateTrigger.PropertyChanged,
        };
        _controller = new(source, direction, update, PublishTarget, ReadTarget, Dispatch);
    }

    /// <inheritdoc/>
    internal override bool IsTemplate => _template;

    /// <inheritdoc/>
    internal override bool IsDirtyCore => _controller.IsDirty;

    /// <inheritdoc/>
    internal override bool PreservesTargetAssignment => !IsDetached && _controller.WritesSource;

    /// <inheritdoc/>
    public override void UpdateTarget()
    {
        base.UpdateTarget();
        _controller.UpdateTarget();
    }

    /// <inheritdoc/>
    public override void UpdateSource()
    {
        base.UpdateSource();
        _controller.UpdateSource();
    }

    /// <inheritdoc/>
    internal override bool ReceiveSourceChange(BindingValueObserver observer) => false;

    /// <inheritdoc/>
    internal override void RefreshExpression()
    {
        Target.VerifyAccess();
        if (IsDetached)
        {
            return;
        }

        InvalidateValueRequest();
        if (!_initialized)
        {
            InitializeObservers();
        }

        if (IsDetached)
        {
            return;
        }

        _controller.SetSource(GetSource());
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing || IsDetached)
        {
            return;
        }

        base.Dispose(true);
        _controller.Dispose();
        _targetSubscription?.Dispose();
        _targetSubscription = null;
        TargetElement.LostFocus -= TargetLostFocus;
        TargetElement.DataContextChanged -= TargetDataContextChanged;
        TargetElement.Loaded -= TargetLoaded;
        TargetElement.Unloaded -= TargetUnloaded;
    }

    /// <summary>Recognizes values that decline a transfer.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value is a binding sentinel.</returns>
    private static bool IsSentinel(object? value) => ReferenceEquals(value, Binding.DoNothing) || ReferenceEquals(value, DependencyProperty.UnsetValue);

    /// <summary>Resolves an explicit source or the inherited data context.</summary>
    /// <returns>The source root.</returns>
    private object? GetSource() => _binding.HasExplicitSource ? _binding.Source : TargetElement.DataContext;

    /// <summary>Acquires target change and lifecycle observations once.</summary>
    private void InitializeObservers()
    {
        _initialized = true;
        var request = BeginValueRequest();
        if (_oneWayToSource)
        {
            var current = Target.GetValue(TargetProperty!);
            Target.SetExpressionValue(TargetProperty!, current, this, request, _template);
        }

        if (IsDetached)
        {
            return;
        }

        if (_controller.WritesSource)
        {
            var changes = Target.ObserveExpressionChanges(TargetProperty!, this, request);
            if (changes is null || IsDetached)
            {
                return;
            }

            var subscription = changes.Subscribe(new TargetObserver(this));
            if (IsDetached)
            {
                subscription.Dispose();
                return;
            }

            _targetSubscription = subscription;
        }

        TargetElement.LostFocus += TargetLostFocus;
        if (!_binding.HasExplicitSource)
        {
            TargetElement.DataContextChanged += TargetDataContextChanged;
        }

        TargetElement.Loaded += TargetLoaded;
        TargetElement.Unloaded += TargetUnloaded;
    }

    /// <summary>Converts and publishes a typed source result through ordinary expression precedence.</summary>
    /// <param name="source">The available or unavailable source result.</param>
    private void PublishTarget(CompiledBindingValue<TValue> source)
    {
        if (IsDetached)
        {
            return;
        }

        var request = BeginValueRequest();
        var property = TargetProperty!;
        var culture = _binding.ConverterCulture ?? CultureInfo.CurrentCulture;
        var value = ConvertSourceValue(source, property, culture);
        if (ReferenceEquals(value, Binding.DoNothing) || !IsValueRequestCurrent(request))
        {
            return;
        }

        if (!property.IsValidValue(value))
        {
            value = ConvertFallback(property, culture);
        }

        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        Target.SetExpressionValue(property, value, this, request, _template);
    }

    /// <summary>Applies converter, null, formatting, fallback, and scalar policies.</summary>
    /// <param name="source">The typed source result.</param>
    /// <param name="property">The receiving property.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The proposed target value.</returns>
    private object? ConvertSourceValue(CompiledBindingValue<TValue> source, DependencyProperty property, CultureInfo culture)
    {
        object? value = source.HasValue ? source.Value : DependencyProperty.UnsetValue;
        if (source.HasValue && _binding.Converter is { } converter)
        {
            value = converter.Convert(value!, property.PropertyType, _binding.ConverterParameter!, culture);
        }

        value = _binding.ResolveTargetValue(value, property.PropertyType, culture, property, Target);
        if (IsSentinel(value))
        {
            return value;
        }

        return CompiledBindingConversion.TryConvert(value, property.PropertyType, culture, out var converted)
            ? converted
            : ConvertFallback(property, culture);
    }

    /// <summary>Converts and validates fallback values before using the metadata default.</summary>
    /// <param name="property">The receiving property.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>A valid fallback or the metadata default.</returns>
    private object? ConvertFallback(DependencyProperty property, CultureInfo culture)
    {
        var fallback = _binding.ResolveTargetValue(DependencyProperty.UnsetValue, property.PropertyType, culture, property, Target);
        return CompiledBindingConversion.TryConvert(fallback, property.PropertyType, culture, out var converted) && property.IsValidValue(converted)
            ? converted
            : property.GetMetadata(Target.GetType()).DefaultValue;
    }

    /// <summary>Converts a target edit to the statically selected source type.</summary>
    /// <returns>The typed proposal, or unavailable when conversion declines the edit.</returns>
    private CompiledBindingValue<TValue> ReadTarget()
    {
        var property = TargetProperty!;
        var request = BeginValueRequest();
        var value = Target.GetValue(property);
        if (_binding.Converter is { } converter)
        {
            value = converter.ConvertBack(value!, typeof(TValue), _binding.ConverterParameter!, _binding.ConverterCulture ?? CultureInfo.CurrentCulture);
        }
        else if (!CompiledBindingConversion.TryConvert(value, typeof(TValue), _binding.ConverterCulture ?? CultureInfo.CurrentCulture, out value))
        {
            return default;
        }

        if (!IsValueRequestCurrent(request) || IsSentinel(value))
        {
            return default;
        }

        if (value is TValue typed)
        {
            return new(typed);
        }

        return value is null && default(TValue) is null ? new(default!) : default;
    }

    /// <summary>Marshals before getters or notification-chain rebuilding can run.</summary>
    /// <param name="action">The owner-thread source work.</param>
    private void Dispatch(Action action)
    {
        if (Target.Dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            _ = Target.Dispatcher.BeginInvoke(action);
        }
    }

    /// <summary>Commits pending edits according to the resolved focus policy.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The focus event.</param>
    private void TargetLostFocus(object? sender, RoutedEventArgs args) => _controller.LostFocus();

    /// <summary>Replaces the source root when the inherited context changes.</summary>
    /// <param name="sender">The context owner.</param>
    /// <param name="args">The committed context change.</param>
    private void TargetDataContextChanged(object? sender, DependencyPropertyChangedEventArgs args) => RefreshExpression();

    /// <summary>Restores source observation when loaded.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The load event.</param>
    private void TargetLoaded(object? sender, RoutedEventArgs args) => _controller.Resume(GetSource());

    /// <summary>Detaches source chains when unloaded.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The unload event.</param>
    private void TargetUnloaded(object? sender, RoutedEventArgs args) => _controller.Suspend();

    /// <summary>Forwards accepted target edits to the portable controller.</summary>
    /// <param name="expression">The owning expression.</param>
    private sealed class TargetObserver(CompiledBindingExpression<TValue> expression) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => expression._controller.TargetChanged();

        /// <inheritdoc/>
        public void OnError(Exception error) { }

        /// <inheritdoc/>
        public void OnCompleted() { }
    }
}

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
public sealed class CompiledBindingExpression<TValue> : BindingExpressionBase, ICompiledBindingWriterRegistration
{
    /// <summary>Registers this closed expression type on first use by the writer.</summary>
    private static readonly Lazy<bool> WriterConverterRegistration = new(RegisterWriterConverter);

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

    /// <inheritdoc/>
    void ICompiledBindingWriterRegistration.EnsureWriterConverter() => _ = WriterConverterRegistration.Value;

    /// <summary>Registers the converter for this closed expression type.</summary>
    /// <returns>True after registration completes.</returns>
    private static bool RegisterWriterConverter()
    {
        RPF.RuntimeTypeRegistration<CompiledBindingExpression<TValue>>.RegisterConverter();
        return true;
    }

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
        var value = CompiledBindingValueAdapter<TValue>.ConvertSourceValue(_binding, Target, source, property, culture);
        if (ReferenceEquals(value, Binding.DoNothing) || !IsValueRequestCurrent(request))
        {
            return;
        }

        if (!property.IsValidValue(value))
        {
            value = CompiledBindingValueAdapter<TValue>.ConvertFallback(_binding, Target, property, culture);
        }

        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        Target.SetExpressionValue(property, value, this, request, _template);
    }

    /// <summary>Converts a target edit under its expression request authority.</summary>
    /// <returns>The typed proposal, or unavailable when conversion declines the edit.</returns>
    private CompiledBindingValue<TValue> ReadTarget()
    {
        var request = BeginValueRequest();
        var value = CompiledBindingValueAdapter<TValue>.ReadTarget(_binding, Target, TargetProperty!);
        return IsValueRequestCurrent(request) ? value : default;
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

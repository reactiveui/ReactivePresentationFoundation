// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Synchronizes a source property path with a target property.</summary>
public sealed class BindingExpression : BindingExpressionBase
{
    /// <summary>Bounds application callbacks that continuously replace their own binding source.</summary>
    private const int SourceTransferPassLimit = 32;

    /// <summary>Stores the property value.</summary>
    private readonly Reflection.PropertyInfo? _property;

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

    /// <summary>Distinguishes target conversion from a source-writing transfer.</summary>
    private bool _transferringTarget;

    /// <summary>Remembers a newer source notification received during target conversion.</summary>
    private bool _sourceTransferPending;

    /// <summary>Stores the source identity used by one-time bindings.</summary>
    private object? _oneTimeSource;

    /// <summary>Stores whether an initial transfer has completed.</summary>
    private bool _initialized;

    /// <summary>Stores the provisional or accepted uncoerced generic local winner.</summary>
    private object? _localBaseValue;

    /// <summary>Distinguishes a real binding transfer from a provisional prior raw winner.</summary>
    private bool _hasAcceptedLocalBase;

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
    /// <param name="target">The nonvisual target.</param>
    /// <param name="property">The writable target identity.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="source">The captured nonnull explicit source.</param>
    /// <param name="path">The captured source path.</param>
    /// <param name="mode">The admitted mode captured before application callbacks.</param>
    internal BindingExpression(DependencyObject target, DependencyProperty property, Binding binding, object source, string path, BindingMode mode)
        : base(target, property, binding)
    {
        _mode = mode;
        _trigger = UpdateSourceTrigger.Explicit;
        _source = new(target, binding, SourceChanged, source, path, mode == BindingMode.OneWay);
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target CLR property, when required.</param>
    /// <param name="dependencyProperty">The target dependency property, when present.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the target is a template value.</param>
    private BindingExpression(FrameworkElement target, Reflection.PropertyInfo? property, DependencyProperty? dependencyProperty, Binding binding, bool template)
        : base(target, dependencyProperty, binding)
    {
        _template = template;
        _property = property;
        var metadata = dependencyProperty?.GetMetadata(target.GetType()) as FrameworkPropertyMetadata;
        var defaultMode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        _mode = binding.Mode == BindingMode.Default ? defaultMode : binding.Mode;
        _trigger = binding.UpdateSourceTrigger == UpdateSourceTrigger.Default ? metadata?.DefaultUpdateSourceTrigger ?? UpdateSourceTrigger.PropertyChanged : binding.UpdateSourceTrigger;
        _source = new(target, binding, SourceChanged);
    }

    /// <summary>Gets the binding definition for this single-source expression.</summary>
    public Binding ParentBinding => (Binding)ParentBindingBase;

    /// <summary>Gets the currently resolved root source object.</summary>
    public object? DataItem => _source.Root;

    /// <inheritdoc/>
    internal override bool UsesRawLocalStorage => Target is not FrameworkElement;

    /// <inheritdoc/>
    internal override object? LocalBaseValue => _localBaseValue;

    /// <inheritdoc/>
    internal override bool HasAcceptedLocalBase => _hasAcceptedLocalBase;

    /// <summary>Gets whether the expression supplies a template value.</summary>
    internal bool IsTemplate => _template;

    /// <summary>Gets or sets whether the compiler lowered a TemplateBinding extension into this expression.</summary>
    internal bool IsTemplateBinding { get; set; }

    /// <summary>Gets whether a target assignment keeps this source-writing expression.</summary>
    internal bool PreservesTargetAssignment => !IsDetached && WritesSource;

    /// <summary>Gets processes binding property synchronization.</summary>
    private bool WritesSource => _mode is BindingMode.TwoWay or BindingMode.OneWayToSource;

    /// <summary>Gets whether raw local ownership uses guarded live-source transfers.</summary>
    private bool ObservesRawSource => UsesRawLocalStorage && _mode == BindingMode.OneWay;

    /// <summary>Refreshes the binding after a context change.</summary>
    public void Refresh()
    {
        Target.VerifyAccess();
        if (IsDetached)
        {
            return;
        }

        if (ObservesRawSource)
        {
            TransferTargetValue(true);
            return;
        }

        var request = BeginValueRequest();
        var initialized = _initialized;
        if (!_initialized && !InitializeTargetObservers(request))
        {
            return;
        }

        _source.Refresh();
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        if (_mode == BindingMode.OneTime && initialized && ReferenceEquals(_oneTimeSource, _source.Root))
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
            TransferTargetValue(false, request);
        }
    }

    /// <summary>Copies the current source value to the target.</summary>
    public override void UpdateTarget()
    {
        base.UpdateTarget();
        TransferTargetValue(true);
    }

    /// <summary>Copies the current target value to the source.</summary>
    public override void UpdateSource()
    {
        base.UpdateSource();
        if (IsDetached || _updating || !WritesSource)
        {
            return;
        }

        _updating = true;
        try
        {
            var value = TargetProperty is { } dependencyProperty ? Target.GetValue(dependencyProperty) : GetClrProperty().GetValue(TargetElement);
            if (ParentBinding.Converter is { } converter)
            {
                value = converter.ConvertBack(value, _source.ValueType, ParentBinding.ConverterParameter, ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture);
            }

            if (!IsDetached && !ReferenceEquals(value, Binding.DoNothing) && !ReferenceEquals(value, DependencyProperty.UnsetValue))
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
    internal override bool OwnsLocalProperty(DependencyProperty property) => ReferenceEquals(TargetProperty, property);

    /// <inheritdoc/>
    internal override void PrepareLocalBase(object? value)
    {
        _localBaseValue = value;
        _hasAcceptedLocalBase = false;
    }

    /// <inheritdoc/>
    internal override void AcceptLocalBase(object? value)
    {
        _localBaseValue = value;
        _hasAcceptedLocalBase = true;
    }

    /// <inheritdoc/>
    internal override void ValidateLocalTarget()
    {
        if (TargetProperty is { } property && !property.ReadOnly && property.GetMetadata(Target.GetType()) is not FrameworkPropertyMetadata { IsDataBindingAllowed: false })
        {
            return;
        }

        throw new ArgumentException("The target dependency property does not permit data binding.", "dp");
    }

    /// <inheritdoc/>
    internal override void InitializeLocalSource() => Refresh();

    /// <inheritdoc/>
    internal override void ReleaseOwnedResources() => ReleaseBindingResources();

    /// <inheritdoc/>
    internal override bool ReceiveSourceChange(BindingValueObserver observer)
    {
        if (!ReferenceEquals(observer, _source))
        {
            return false;
        }

        TransferSourceChange();
        return true;
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing || IsDetached)
        {
            return;
        }

        if (UsesRawLocalStorage && TargetProperty is { } property)
        {
            Target.DisposeLocalExpression(property, this);
            return;
        }

        base.Dispose(disposing);
        ReleaseBindingResources();
    }

    /// <summary>Attempts one owned release while preserving the first cleanup exception.</summary>
    /// <param name="subscription">The captured owned subscription.</param>
    /// <param name="failure">The first captured cleanup failure, if any.</param>
    private static void ReleaseSubscription(IDisposable? subscription, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            subscription?.Dispose();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Releases the already claimed expression resources while preserving the first error.</summary>
    private void ReleaseBindingResources()
    {
        _sourceTransferPending = false;
        _localBaseValue = null;
        var targetSubscription = _targetSubscription;
        _targetSubscription = null;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        ReleaseSubscription(_source, ref failure);
        ReleaseSubscription(targetSubscription, ref failure);
        try
        {
            if (Target is FrameworkElement element)
            {
                element.LostFocus -= TargetLostFocus;
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Acquires each target resource once even when initialization reenters this expression.</summary>
    /// <param name="request">The captured initialization request.</param>
    /// <returns>Whether the expression still owns its target resources.</returns>
    private bool InitializeTargetObservers(ulong request)
    {
        if (UsesRawLocalStorage)
        {
            _initialized = true;
            return IsValueRequestCurrent(request);
        }

        if (WritesSource && TargetProperty is { } property && _targetSubscription is null && !TryAcquireTargetSubscription(property, request))
        {
            return false;
        }

        if (_initialized)
        {
            return !IsDetached;
        }

        _initialized = true;
        TargetElement.LostFocus += TargetLostFocus;
        if (!IsDetached)
        {
            return true;
        }

        TargetElement.LostFocus -= TargetLostFocus;
        return false;
    }

    /// <summary>Retires a temporary target subscription when initialization already replaced its owner.</summary>
    /// <param name="property">The observed property.</param>
    /// <param name="request">The captured initialization request.</param>
    /// <returns>Whether the expression remains attached.</returns>
    private bool TryAcquireTargetSubscription(DependencyProperty property, ulong request)
    {
        var changes = Target.ObserveExpressionChanges(property, this, request);
        if (changes is null || IsDetached)
        {
            return false;
        }

        if (_initialized)
        {
            return true;
        }

        var subscription = changes.Subscribe(new TargetObserver(this));
        if (IsDetached || _initialized)
        {
            subscription.Dispose();
            return !IsDetached;
        }

        _targetSubscription = subscription;
        return true;
    }

    /// <summary>Copies the already resolved source value to the target.</summary>
    /// <param name="refreshSource">Whether to resolve the source before transfer.</param>
    /// <param name="parentRequest">The optional request already captured by context refresh.</param>
    private void TransferTargetValue(bool refreshSource = false, ulong? parentRequest = null)
    {
        Target.VerifyAccess();
        if (IsDetached || _updating || _mode == BindingMode.OneWayToSource)
        {
            return;
        }

        var request = parentRequest ?? BeginValueRequest();
        _updating = true;
        _transferringTarget = true;
        try
        {
            TransferPendingTargetValues(refreshSource, request);
        }
        finally
        {
            _updating = false;
            _transferringTarget = false;
            _sourceTransferPending = false;
        }
    }

    /// <summary>Settles newer source notifications without recursive conversion or stale publication.</summary>
    /// <param name="refreshSource">Whether the initial source must be read again.</param>
    /// <param name="request">The initial target-value authority.</param>
    private void TransferPendingTargetValues(bool refreshSource, ulong request)
    {
        for (var pass = 0; pass < SourceTransferPassLimit; pass++)
        {
            _sourceTransferPending = false;
            TransferCurrentTargetValue(refreshSource, request);
            if (!_sourceTransferPending || IsDetached)
            {
                return;
            }

            _oneTimeSource = _source.Root;
            request = BeginValueRequest();
            refreshSource = true;
        }

        throw new InvalidOperationException("Binding source changes did not settle during target conversion.");
    }

    /// <summary>Resolves and publishes a value only while its captured request owns the transfer.</summary>
    /// <param name="refreshSource">Whether to resolve the source before transfer.</param>
    /// <param name="request">The captured owner request.</param>
    private void TransferCurrentTargetValue(bool refreshSource, ulong request)
    {
        var value = GetSourceValue(refreshSource);
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        value = ConvertSourceValue(value);
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        value = ParentBinding.ResolveTargetValue(
            value,
            TargetProperty?.PropertyType ?? GetClrProperty().PropertyType,
            ParentBinding.ConverterCulture,
            TargetProperty,
            Target);
        if (!IsValueRequestCurrent(request) || ReferenceEquals(value, Binding.DoNothing) || ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return;
        }

        PublishTargetValue(value, request);
    }

    /// <summary>Publishes the value through the target's property layer.</summary>
    /// <param name="value">The resolved source value.</param>
    /// <param name="request">The captured owner request.</param>
    private void PublishTargetValue(object? value, ulong request)
    {
        if (TargetProperty is not { } property)
        {
            GetClrProperty().SetValue(TargetElement, value);
            TargetElement.InvalidateVisual();
            return;
        }

        Target.SetExpressionValue(property, value, this, request, _template);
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
    private void TransferSourceChange()
    {
        if (_updating)
        {
            DeferSourceTransfer();
            return;
        }

        if (_mode == BindingMode.OneTime && !ReferenceEquals(_oneTimeSource, _source.Root))
        {
            Refresh();
            return;
        }

        if (_mode is not (BindingMode.OneWay or BindingMode.TwoWay))
        {
            return;
        }

        TransferTargetValue(UsesRawLocalStorage);
    }

    /// <summary>Retires a captured target value when application conversion selects a newer source.</summary>
    private void DeferSourceTransfer()
    {
        if (!_transferringTarget || (_mode == BindingMode.OneTime && ReferenceEquals(_oneTimeSource, _source.Root)))
        {
            return;
        }

        InvalidateValueRequest();
        _sourceTransferPending = true;
    }

    /// <summary>Routes actual source notifications through the common listener contract.</summary>
    private void SourceChanged() => _ = ((IWeakEventListener)this).ReceiveWeakEvent(typeof(BindingValueObserver), _source, EventArgs.Empty);

    /// <summary>Converts a resolved value while preserving the engine's transfer sentinels.</summary>
    /// <param name="value">The resolved source value.</param>
    /// <returns>The converted value or the unchanged unavailable/do-nothing sentinel.</returns>
    private object? ConvertSourceValue(object? value)
    {
        return !ReferenceEquals(value, DependencyProperty.UnsetValue) && !ReferenceEquals(value, Binding.DoNothing) && ParentBinding.Converter is { } converter
            ? converter.Convert(
                value,
                TargetProperty?.PropertyType ?? GetClrProperty().PropertyType,
                ParentBinding.ConverterParameter,
                ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture)
            : value;
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="sender">The sender value.</param>
    /// <param name="args">The args value.</param>
    private void TargetLostFocus(object? sender, RoutedEventArgs args)
    {
        if (_trigger != UpdateSourceTrigger.LostFocus || IsDetached)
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
            if (expression._trigger != UpdateSourceTrigger.PropertyChanged || expression.IsDetached)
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

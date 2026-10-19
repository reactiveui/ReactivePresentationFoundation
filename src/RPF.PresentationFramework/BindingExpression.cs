// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Controls;

namespace System.Windows.Data;

/// <summary>Synchronizes a source property path with a target property.</summary>
public sealed partial class BindingExpression : BindingExpressionBase
{
    /// <summary>Bounds application callbacks that continuously replace their own binding source.</summary>
    private const int SourceTransferPassLimit = 32;

    /// <summary>Stores the property value.</summary>
    private readonly PropertyInfo? _property;

    /// <summary>Stores the source value.</summary>
    private readonly BindingValueObserver _source;

    /// <summary>Stores the mode value.</summary>
    private readonly BindingMode _mode;

    /// <summary>Stores the trigger value.</summary>
    private readonly UpdateSourceTrigger _trigger;

    /// <summary>Stores whether the target belongs to a template.</summary>
    private readonly bool _template;

    /// <summary>Retains the explicit source captured for a nonvisual expression.</summary>
    private readonly object? _nonvisualSource;

    /// <summary>Retains the source path captured for a nonvisual expression.</summary>
    private readonly string? _nonvisualPath;

    /// <summary>Identifies a nonvisual expression that resolves through inheritance context.</summary>
    private readonly bool _usesNonvisualContext;

    /// <summary>Stores the targetSubscription value.</summary>
    private IDisposable? _targetSubscription;

    /// <summary>Stores the weak subscription to errors on the bound property owner.</summary>
    private NotifyDataErrorSubscription? _notifyDataErrorOwnerSubscription;

    /// <summary>Stores the weak subscription to entity-level errors on the bound value.</summary>
    private NotifyDataErrorSubscription? _notifyDataErrorValueSubscription;

    /// <summary>Retires source handlers when this weakly observed binding becomes unreachable.</summary>
    private NotifyDataErrorCleanup? _notifyDataErrorCleanup;

    /// <summary>Coalesces foreign-thread error notifications into one dispatcher refresh.</summary>
    private int _notifyDataErrorsChangePending;

    /// <summary>Invalidates outer notification-subscription replacements when application accessors reenter.</summary>
    private ulong _notifySubscriptionRevision;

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

    /// <summary>Stores whether the target contains a proposed value not yet accepted by the source.</summary>
    private bool _isDirty;

    /// <summary>Stores the provisional or accepted uncoerced generic local winner.</summary>
    private object? _localBaseValue;

    /// <summary>Distinguishes a real binding transfer from a provisional prior raw winner.</summary>
    private bool _hasAcceptedLocalBase;

    /// <summary>Stores the effective value from the most recent real source-to-target transfer.</summary>
    private object? _lastTransferredTargetValue;

    /// <summary>Stores whether an effective source-to-target value has been cached.</summary>
    private bool _hasTransferredTargetValue;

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
    internal BindingExpression(FrameworkElement target, PropertyInfo property, Binding binding, bool template)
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
        _nonvisualSource = source;
        _nonvisualPath = path;
        _source = new(target, binding, SourceChanged, source, path, mode == BindingMode.OneWay);
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The nonvisual Freezable target.</param>
    /// <param name="property">The writable target identity.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="path">The captured source path.</param>
    /// <param name="mode">The admitted mode captured before application callbacks.</param>
    internal BindingExpression(DependencyObject target, DependencyProperty property, Binding binding, string path, BindingMode mode)
        : base(target, property, binding)
    {
        _mode = mode;
        _trigger = UpdateSourceTrigger.Explicit;
        _nonvisualPath = path;
        _usesNonvisualContext = true;
        _source = new(target, binding, SourceChanged, path, mode == BindingMode.OneWay);
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target CLR property, when required.</param>
    /// <param name="dependencyProperty">The target dependency property, when present.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the target is a template value.</param>
    private BindingExpression(FrameworkElement target, PropertyInfo? property, DependencyProperty? dependencyProperty, Binding binding, bool template)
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

    /// <summary>Gets the object that owns the resolved source property.</summary>
    public object? ResolvedSource => _source.SourceItem;

    /// <summary>Gets the resolved source property name.</summary>
    public string? ResolvedSourcePropertyName => _source.SourcePropertyName;

    /// <summary>Gets the object that owns the resolved source property.</summary>
    internal object? SourceItem => ResolvedSource;

    /// <summary>Gets the resolved source property name.</summary>
    internal string? SourcePropertyName => ResolvedSourcePropertyName;

    /// <inheritdoc/>
    internal override bool UsesRawLocalStorage => Target is not FrameworkElement;

    /// <inheritdoc/>
    internal override bool IsDirtyCore => _isDirty;

    /// <inheritdoc/>
    internal override object? LocalBaseValue => _localBaseValue;

    /// <inheritdoc/>
    internal override bool HasAcceptedLocalBase => _hasAcceptedLocalBase;

    /// <summary>Gets whether the expression supplies a template value.</summary>
    internal override bool IsTemplate => _template;

    /// <summary>Gets or sets whether the compiler lowered a TemplateBinding extension into this expression.</summary>
    internal override bool IsTemplateBinding { get; set; }

    /// <summary>Gets whether a target assignment keeps this source-writing expression.</summary>
    internal override bool PreservesTargetAssignment => !IsDetached && WritesSource;

    /// <summary>Gets whether this expression can participate in a group source update.</summary>
    internal bool CanUpdateSource => !IsDetached && WritesSource;

    /// <summary>Gets processes binding property synchronization.</summary>
    private bool WritesSource => _mode is BindingMode.TwoWay or BindingMode.OneWayToSource;

    /// <summary>Gets whether source-to-target state stays dynamically observed.</summary>
    private bool IsDynamicBinding => _mode is BindingMode.OneWay or BindingMode.TwoWay;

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
        RefreshBindingGroupMembership();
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
            RefreshNotificationErrors();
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
            UpdateSourceCore();
        }
        finally
        {
            _updating = false;
        }
    }

    /// <summary>Identifies application exceptions that must not be converted into validation state.</summary>
    /// <param name="exception">The application exception.</param>
    /// <returns>Whether the exception is process- or security-critical.</returns>
    internal static bool IsCriticalException(Exception exception)
    {
        exception = UnwrapException(exception);
        return exception is StackOverflowException or OutOfMemoryException or ThreadAbortException or System.Security.SecurityException;
    }

    /// <inheritdoc/>
    internal override void RefreshExpression() => Refresh();

    /// <inheritdoc/>
    internal override Expression CopyForFreezable(DependencyObject target, DependencyProperty property)
    {
        var path = _nonvisualPath ?? string.Empty;
        return _usesNonvisualContext
            ? new BindingExpression(target, property, ParentBinding, path, _mode)
            : new BindingExpression(target, property, ParentBinding, _nonvisualSource!, path, _mode);
    }

    /// <inheritdoc/>
    internal override bool ValidateWithoutUpdateCore()
    {
        if (!_isDirty)
        {
            return true;
        }

        var value = TargetProperty is { } dependencyProperty
            ? Target.GetValue(dependencyProperty)
            : GetClrProperty().GetValue(TargetElement);
        if (!ValidateRules(value, ValidationStep.RawProposedValue))
        {
            return false;
        }

        value = ConvertProposedValue(value);
        if (ShouldSkipSourceUpdate(value) || !ValidateRules(value, ValidationStep.ConvertedProposedValue))
        {
            return false;
        }

        return !IsDetached;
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
    internal override void InitializeLocalSource() => RefreshExpression();

    /// <inheritdoc/>
    internal override void ReleaseOwnedResources()
    {
        ClearValidationErrors();
        ReleaseBindingResources();
    }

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

    /// <summary>Checks whether a non-sentinel converter result still needs WPF's default conversion.</summary>
    /// <param name="value">The converter result.</param>
    /// <param name="targetType">The required assignment type.</param>
    /// <returns>Whether a default conversion must be chained.</returns>
    private static bool NeedsDefaultConversion(object? value, Type targetType)
    {
        if (value is null || ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
        {
            return false;
        }

        var conversionType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        return !targetType.IsInstanceOfType(value) && !conversionType.IsInstanceOfType(value);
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

    /// <summary>Reads one notification source with WPF-compatible concurrent-enumeration retries.</summary>
    /// <param name="source">The application error source.</param>
    /// <param name="propertyName">The requested property or empty entity-level name.</param>
    /// <param name="destination">The successful payload destination.</param>
    private static void AddNotifyDataErrors(INotifyDataErrorInfo source, string propertyName, List<object?> destination)
    {
        if (!source.HasErrors)
        {
            return;
        }

        const int retryCount = 3;
        for (var attempt = 0; attempt <= retryCount; attempt++)
        {
            try
            {
                var current = new List<object?>();
                if (source.GetErrors(propertyName) is { } reported)
                {
                    foreach (var error in reported)
                    {
                        current.Add(error);
                    }
                }

                destination.AddRange(current);
                return;
            }
            catch (InvalidOperationException) when (attempt < retryCount)
            {
            }
        }
    }

    /// <summary>Unwraps reflection invocation wrappers before application-exception policy is applied.</summary>
    /// <param name="exception">The captured exception.</param>
    /// <returns>The innermost reflected application exception.</returns>
    private static Exception UnwrapException(Exception exception)
    {
        while (exception is TargetInvocationException { InnerException: { } inner })
        {
            exception = inner;
        }

        return exception;
    }

    /// <summary>Clears one subscription slot only while it still owns the proposed replacement.</summary>
    /// <param name="subscription">The subscription slot.</param>
    /// <param name="replacement">The replacement whose registration failed.</param>
    private static void ClearNotifyDataErrorSubscription(
        ref NotifyDataErrorSubscription? subscription,
        NotifyDataErrorSubscription replacement)
    {
        if (!ReferenceEquals(subscription, replacement))
        {
            return;
        }

        subscription = null;
    }

    /// <summary>Retires a failed registration while retaining both application failures when cleanup also fails.</summary>
    /// <param name="subscription">The failed subscription.</param>
    /// <param name="registrationFailure">The original event-add failure.</param>
    /// <returns>The failure to throw.</returns>
    private static Exception RetireFailedNotifyDataErrorSubscription(
        NotifyDataErrorSubscription subscription,
        Exception registrationFailure)
    {
        try
        {
            subscription.Dispose();
            return registrationFailure;
        }
        catch (Exception cleanupFailure)
        {
            return new AggregateException(registrationFailure, cleanupFailure);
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
        ReleaseNotifyDataErrors(ref failure);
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

    /// <summary>Runs the staged source-update and validation pipeline.</summary>
    private void UpdateSourceCore()
    {
        var initialValidationError = ValidationError;
        var value = TargetProperty is { } dependencyProperty ? Target.GetValue(dependencyProperty) : GetClrProperty().GetValue(TargetElement);
        if (!ValidateRules(value, ValidationStep.RawProposedValue))
        {
            return;
        }

        value = ConvertProposedValue(value);
        if (ShouldSkipSourceUpdate(value) || !ValidateRules(value, ValidationStep.ConvertedProposedValue))
        {
            return;
        }

        if (!AttemptSourceUpdate(value, out _))
        {
            return;
        }

        if (!CompleteSourceValidation(value))
        {
            return;
        }

        if (!ReferenceEquals(ValidationError, initialValidationError))
        {
            return;
        }

        UpdateValidationError(null);
    }

    /// <summary>Attempts the setter call and completes WPF's source-update lifetime.</summary>
    /// <param name="value">The converted proposed value.</param>
    /// <param name="forwardValidationError">A forward error published while retransferring a successful or critical update.</param>
    /// <returns>Whether the source setter succeeded.</returns>
    private bool AttemptSourceUpdate(object? value, out ValidationError? forwardValidationError)
    {
        var sourceWritten = false;
        var criticalFailure = false;
        ValidationError? sourceWriteError = null;
        forwardValidationError = null;
        try
        {
            sourceWritten = TryWriteSource(value);
            sourceWriteError = sourceWritten ? null : ValidationError;
            return sourceWritten;
        }
        catch
        {
            criticalFailure = true;
            throw;
        }
        finally
        {
            _isDirty = false;
            if (sourceWritten || criticalFailure)
            {
                forwardValidationError = RetransferAfterSourceUpdate(sourceWritten);
            }

            if (!sourceWritten && sourceWriteError is not null && !IsDetached)
            {
                UpdateValidationError(sourceWriteError);
            }
        }
    }

    /// <summary>Completes post-write rules and implicit synchronous source validation.</summary>
    /// <param name="value">The converted value already written to the source.</param>
    /// <returns>Whether every post-write validation stage succeeded.</returns>
    private bool CompleteSourceValidation(object? value) =>
        !IsDetached &&
        ValidateRules(value, ValidationStep.UpdatedValue) &&
        ApplyImplicitDataErrorValidation() &&
        ValidateRules(value, ValidationStep.CommittedValue);

    /// <summary>Converts the proposed target value back to the source type.</summary>
    /// <param name="value">The raw target value.</param>
    /// <returns>The converted or unchanged proposed value.</returns>
    private object? ConvertProposedValue(object? value)
    {
        var culture = ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
        var rawValue = value;
        value = ParentBinding.Converter is { } converter
            ? converter.ConvertBack(value, _source.ValueType, ParentBinding.ConverterParameter, culture)
            : DefaultValueConverter.ConvertBack(value, _source.ValueType, culture);
        if (NeedsDefaultConversion(value, _source.ValueType))
        {
            value = DefaultValueConverter.ConvertBack(value, _source.ValueType, culture);
        }

        if (ReferenceEquals(value, DependencyProperty.UnsetValue) && ValidationError is null)
        {
            UpdateValidationError(new(
                ConversionValidationRule.Instance,
                this,
                $"Value '{rawValue}' could not be converted.",
                null));
        }

        return value;
    }

    /// <summary>Checks transfer sentinels and expression lifetime before a source write.</summary>
    /// <param name="value">The converted proposed value.</param>
    /// <returns>Whether no source update should occur.</returns>
    private bool ShouldSkipSourceUpdate(object? value) =>
        IsDetached || ReferenceEquals(value, Binding.DoNothing) || ReferenceEquals(value, DependencyProperty.UnsetValue);

    /// <summary>Checks request ownership and transfer sentinels before target publication.</summary>
    /// <param name="request">The captured target-value authority.</param>
    /// <param name="value">The resolved target value.</param>
    /// <returns>Whether the target value may be published.</returns>
    private bool CanPublishTargetValue(ulong request, object? value) =>
        IsValueRequestCurrent(request) && !ReferenceEquals(value, Binding.DoNothing) && !ReferenceEquals(value, DependencyProperty.UnsetValue);

    /// <summary>Writes the resolved source property or publishes an opted-in exception error.</summary>
    /// <param name="value">The converted proposed value.</param>
    /// <returns>Whether the source write completed.</returns>
    private bool TryWriteSource(object? value)
    {
        try
        {
            _source.SetValue(value);
            return true;
        }
        catch (Exception exception) when (!IsCriticalException(exception))
        {
            PublishExceptionValidationError(exception);
            return false;
        }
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
        try
        {
            TransferTargetValueCore(refreshSource, request, false);
        }
        finally
        {
            _updating = false;
        }
    }

    /// <summary>Runs a target transfer while the caller owns the general update gate.</summary>
    /// <param name="refreshSource">Whether to resolve the source before transfer.</param>
    /// <param name="request">The captured target-value authority.</param>
    /// <param name="skipUnchanged">Whether an unchanged effective target value should skip publication and forward validation.</param>
    private void TransferTargetValueCore(bool refreshSource, ulong request, bool skipUnchanged)
    {
        _transferringTarget = true;
        try
        {
            TransferPendingTargetValues(refreshSource, request, skipUnchanged);
        }
        finally
        {
            _transferringTarget = false;
            _sourceTransferPending = false;
        }
    }

    /// <summary>Retransfers an accepted or coerced source value before post-write validation.</summary>
    /// <returns>A forward-validation error published by the transfer, if any.</returns>
    /// <param name="skipUnchanged">Whether a successful write may retain an unchanged effective transfer.</param>
    private ValidationError? RetransferAfterSourceUpdate(bool skipUnchanged)
    {
        if (IsDetached)
        {
            return null;
        }

        if (_mode == BindingMode.OneWayToSource)
        {
            return null;
        }

        var previousError = ValidationError;
        TransferTargetValueCore(true, BeginValueRequest(), skipUnchanged);
        return ReferenceEquals(previousError, ValidationError) ? null : ValidationError;
    }

    /// <summary>Settles newer source notifications without recursive conversion or stale publication.</summary>
    /// <param name="refreshSource">Whether the initial source must be read again.</param>
    /// <param name="request">The initial target-value authority.</param>
    /// <param name="skipUnchanged">Whether unchanged effective target values should skip publication.</param>
    private void TransferPendingTargetValues(bool refreshSource, ulong request, bool skipUnchanged)
    {
        for (var pass = 0; pass < SourceTransferPassLimit; pass++)
        {
            _sourceTransferPending = false;
            TransferCurrentTargetValue(refreshSource, request, skipUnchanged);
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
    /// <param name="skipUnchanged">Whether an unchanged effective target value should skip publication.</param>
    private void TransferCurrentTargetValue(bool refreshSource, ulong request, bool skipUnchanged)
    {
        var sourceValue = GetSourceValue(refreshSource);
        if (!PrepareNotificationValidation(request))
        {
            return;
        }

        var value = ConvertSourceValue(sourceValue);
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
        if (!CanPublishTargetValue(request, value))
        {
            return;
        }

        if (ShouldSkipUnchangedTargetValue(skipUnchanged, value))
        {
            return;
        }

        if (ShouldPreserveCurrentTargetValue(skipUnchanged, value))
        {
            _lastTransferredTargetValue = value;
            _hasTransferredTargetValue = true;
            _isDirty = false;
            return;
        }

        PublishTargetValue(value, request);
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        _lastTransferredTargetValue = value;
        _hasTransferredTargetValue = true;
        _isDirty = false;
        if (!ValidatePublishedTarget(request, sourceValue))
        {
            return;
        }

        UpdateValidationError(null);
    }

    /// <summary>Checks whether an effective source value already owns the target.</summary>
    /// <param name="skipUnchanged">Whether the caller permits an unchanged transfer to be skipped.</param>
    /// <param name="value">The newly resolved effective target value.</param>
    /// <returns>Whether publication and forward validation can be skipped.</returns>
    private bool ShouldSkipUnchangedTargetValue(bool skipUnchanged, object? value) =>
        skipUnchanged && _hasTransferredTargetValue && Equals(_lastTransferredTargetValue, value);

    /// <summary>Checks whether an accepted source value already matches an in-progress target assignment.</summary>
    /// <param name="skipUnchanged">Whether the caller permits retaining the current effective value.</param>
    /// <param name="value">The accepted effective source value.</param>
    /// <returns>Whether publication can be omitted while forward validation still runs.</returns>
    private bool ShouldPreserveCurrentTargetValue(bool skipUnchanged, object? value)
    {
        if (!skipUnchanged)
        {
            return false;
        }

        var current = TargetProperty is { } dependencyProperty
            ? Target.GetValue(dependencyProperty)
            : GetClrProperty().GetValue(TargetElement);
        return Equals(current, value);
    }

    /// <summary>Refreshes notification subscriptions and errors while a source transfer retains authority.</summary>
    /// <param name="request">The captured owner request.</param>
    /// <returns>Whether the source transfer still owns publication.</returns>
    private bool PrepareNotificationValidation(ulong request)
    {
        RefreshNotifyDataErrorSubscriptions();
        if (!IsValueRequestCurrent(request))
        {
            return false;
        }

        RefreshNotificationErrors();
        return IsValueRequestCurrent(request);
    }

    /// <summary>Validates the value that was just published to the target.</summary>
    /// <param name="request">The target-value authority that performed publication.</param>
    /// <param name="sourceValue">The unconverted source value.</param>
    /// <returns>Whether the publication remains current and valid.</returns>
    private bool ValidatePublishedTarget(ulong request, object? sourceValue)
    {
        var rawTargetValue = GetTargetValue();
        return IsValueRequestCurrent(request) &&
            ValidateTargetUpdatedRules(rawTargetValue, sourceValue, out var ranDataErrorRule) &&
            (ranDataErrorRule || ApplyImplicitDataErrorValidation());
    }

    /// <summary>Runs application rules for one source-update stage.</summary>
    /// <param name="value">The value supplied to each rule.</param>
    /// <param name="step">The current validation step.</param>
    /// <returns>Whether every applicable rule accepted the value.</returns>
    private bool ValidateRules(object? value, ValidationStep step)
        => ValidateRules(value, step, out _);

    /// <summary>Runs application rules for one source-update stage.</summary>
    /// <param name="value">The value supplied to each rule.</param>
    /// <param name="step">The current validation step.</param>
    /// <param name="ranDataErrorRule">Whether an explicit synchronous data-error rule participated.</param>
    /// <returns>Whether every applicable rule accepted the value.</returns>
    private bool ValidateRules(object? value, ValidationStep step, out bool ranDataErrorRule)
    {
        var recoveredError = GetStageError(step);
        ranDataErrorRule = false;
        foreach (var rule in ParentBinding.ValidationRules)
        {
            if (rule.ValidationStep != step)
            {
                continue;
            }

            ranDataErrorRule |= rule is DataErrorValidationRule;

            if (!ValidateRule(rule, value))
            {
                return false;
            }
        }

        if (ReferenceEquals(ValidationError, recoveredError))
        {
            UpdateValidationError(null);
        }

        return !IsDetached;
    }

    /// <summary>Finds the currently published error for one validation stage.</summary>
    /// <param name="step">The stage about to be revalidated.</param>
    /// <returns>The exact error eligible for retirement after successful revalidation.</returns>
    private ValidationError? GetStageError(ValidationStep step)
    {
        var error = ValidationError;
        return error?.RuleInError.ValidationStep == step &&
            !ReferenceEquals(error.RuleInError, DataErrorValidationRule.Instance) &&
            !ReferenceEquals(error.RuleInError, NotifyDataErrorValidationRule.Instance)
            ? error
            : null;
    }

    /// <summary>Runs rules that explicitly opt into source-to-target validation.</summary>
    /// <param name="rawTargetValue">The current unconverted target value.</param>
    /// <param name="sourceValue">The current unconverted source value.</param>
    /// <param name="ranDataErrorRule">Whether an explicit synchronous data-error rule participated.</param>
    /// <returns>Whether every applicable rule accepted the value.</returns>
    private bool ValidateTargetUpdatedRules(object? rawTargetValue, object? sourceValue, out bool ranDataErrorRule)
    {
        ranDataErrorRule = false;
        foreach (var rule in ParentBinding.ValidationRules)
        {
            if (!rule.ValidatesOnTargetUpdated)
            {
                continue;
            }

            ranDataErrorRule |= rule is DataErrorValidationRule;

            var value = rule.ValidationStep switch
            {
                ValidationStep.RawProposedValue => rawTargetValue,
                ValidationStep.ConvertedProposedValue or ValidationStep.UpdatedValue or ValidationStep.CommittedValue => sourceValue,
                _ => throw new InvalidOperationException($"The validation rule '{rule}' has an unknown validation step '{rule.ValidationStep}'."),
            };
            if (!ValidateRule(rule, value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Runs one validation rule and publishes its failure.</summary>
    /// <param name="rule">The applicable rule.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the rule accepted the value.</returns>
    private bool ValidateRule(ValidationRule rule, object? value)
    {
        var result = rule.Validate(value, ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture, this)
            ?? throw new InvalidOperationException("A validation rule returned null.");
        if (IsDetached)
        {
            return false;
        }

        if (result.IsValid)
        {
            return true;
        }

        UpdateValidationError(new(rule, this, result.ErrorContent, null));
        return false;
    }

    /// <summary>Gets whether source-update exceptions participate in validation.</summary>
    /// <returns>Whether an exception rule or convenience property is active.</returns>
    private bool UsesExceptionValidation() => ParentBinding.ValidatesOnExceptions || FindRule<ExceptionValidationRule>() is not null;

    /// <summary>Converts a caught source setter failure into a validation error.</summary>
    /// <param name="exception">The reflection or application exception.</param>
    private void PublishExceptionValidationError(Exception exception)
    {
        var sourceException = UnwrapException(exception);
        var filter = ParentBinding.UpdateSourceExceptionFilter;
        var filtered = filter?.Invoke(this, sourceException);
        if (IsDetached)
        {
            return;
        }

        if (filter is not null && filtered is null)
        {
            return;
        }

        if (filtered is ValidationError validationError)
        {
            UpdateValidationError(validationError);
            return;
        }

        if (!UsesExceptionValidation())
        {
            return;
        }

        UpdateValidationError(new(ExceptionValidationRule.Instance, this, filter is null ? sourceException.Message : filtered, sourceException));
    }

    /// <summary>Applies the implicit synchronous source validation requested by the binding flag.</summary>
    /// <returns>Whether synchronous source validation currently reports no error.</returns>
    private bool ApplyImplicitDataErrorValidation()
    {
        var content = GetDataError();
        if (IsDetached)
        {
            return false;
        }

        if (content is null)
        {
            if (ReferenceEquals(ValidationError?.RuleInError, DataErrorValidationRule.Instance))
            {
                UpdateValidationError(null);
            }

            return true;
        }

        UpdateValidationError(new(DataErrorValidationRule.Instance, this, content, null));
        return false;
    }

    /// <summary>Gets the current synchronous validation message.</summary>
    /// <returns>The nonempty validation message, if any.</returns>
    private string? GetDataError()
    {
        var propertyName = _source.SourcePropertyName;
        if (!ParentBinding.ValidatesOnDataErrors || _source.SourceItem is not IDataErrorInfo dataErrors || string.IsNullOrEmpty(propertyName))
        {
            return null;
        }

        try
        {
            var message = dataErrors[propertyName];
            return string.IsNullOrEmpty(message) ? null : message;
        }
        catch (Exception exception) when (!IsCriticalException(exception))
        {
            return null;
        }
    }

    /// <summary>Finds the first explicitly configured built-in validation rule.</summary>
    /// <typeparam name="TRule">The rule type.</typeparam>
    /// <returns>The configured rule, if present.</returns>
    private TRule? FindRule<TRule>()
        where TRule : ValidationRule
    {
        foreach (var rule in ParentBinding.ValidationRules)
        {
            if (rule is TRule typed)
            {
                return typed;
            }
        }

        return null;
    }

    /// <summary>Refreshes target validation when either weakly observed error source changes.</summary>
    private void NotifyDataErrorsChanged()
    {
        if (IsDetached)
        {
            return;
        }

        if (Target.CheckAccess())
        {
            RefreshNotificationErrors();
        }
        else if (System.Threading.Interlocked.CompareExchange(ref _notifyDataErrorsChangePending, 1, 0) == 0)
        {
            _ = Target.Dispatcher.BeginInvoke(RefreshQueuedNotificationErrors);
        }
    }

    /// <summary>Runs one coalesced cross-thread notification refresh on the target dispatcher.</summary>
    private void RefreshQueuedNotificationErrors()
    {
        System.Threading.Volatile.Write(ref _notifyDataErrorsChangePending, 0);
        RefreshNotificationErrors();
    }

    /// <summary>Re-evaluates asynchronous validation errors on the target thread.</summary>
    private void RefreshNotificationErrors()
    {
        if (IsDetached)
        {
            return;
        }

        RefreshNotifyDataErrorSubscriptions();
        var rule = NotifyDataErrorValidationRule.Instance;
        if (!ParentBinding.ValidatesOnNotifyDataErrors)
        {
            UpdateNotifyValidationErrors(rule, []);
            return;
        }

        if (!TryGetNotifyDataErrors(out var errors))
        {
            return;
        }

        UpdateNotifyValidationErrors(rule, errors);
    }

    /// <summary>Tracks both the bound property owner and its current value through weak subscriptions.</summary>
    private void RefreshNotifyDataErrorSubscriptions()
    {
        var observesChanges = ParentBinding.ValidatesOnNotifyDataErrors && IsDynamicBinding;
        var owner = observesChanges ? _source.SourceItem as INotifyDataErrorInfo : null;
        var value = observesChanges ? _source.Value as INotifyDataErrorInfo : null;
        if (ReferenceEquals(owner, value))
        {
            value = null;
        }

        var revision = ++_notifySubscriptionRevision;
        ReplaceNotifyDataErrorSubscription(ref _notifyDataErrorOwnerSubscription, owner, _source.SourcePropertyName ?? string.Empty, revision);
        ReplaceNotifyDataErrorSubscription(ref _notifyDataErrorValueSubscription, value, string.Empty, revision);
    }

    /// <summary>Replaces one weak error subscription when its source identity changes.</summary>
    /// <param name="subscription">The owned subscription slot.</param>
    /// <param name="source">The desired source.</param>
    /// <param name="propertyName">The property queried for errors.</param>
    /// <param name="revision">The refresh revision that selected the desired source.</param>
    private void ReplaceNotifyDataErrorSubscription(
        ref NotifyDataErrorSubscription? subscription,
        INotifyDataErrorInfo? source,
        string propertyName,
        ulong revision)
    {
        if (!OwnsNotifySubscriptionRevision(revision) || subscription?.Matches(source, propertyName) == true || (subscription is null && source is null))
        {
            return;
        }

        var previous = subscription;
        subscription = null;
        previous?.Dispose();
        if (source is null || !OwnsNotifySubscriptionRevision(revision))
        {
            return;
        }

        var replacement = NotifyDataErrorSubscription.Create(this, source, propertyName);
        subscription = replacement;
        try
        {
            replacement.Register();
        }
        catch (Exception registrationFailure)
        {
            ClearNotifyDataErrorSubscription(ref subscription, replacement);
            throw RetireFailedNotifyDataErrorSubscription(replacement, registrationFailure);
        }

        if (ReferenceEquals(subscription, replacement))
        {
            return;
        }

        replacement.Dispose();
    }

    /// <summary>Associates one source handler with this binding's collectible lifetime.</summary>
    /// <param name="subscription">The source handler to retire.</param>
    private void TrackNotifyDataErrorSubscription(NotifyDataErrorSubscription subscription) =>
        (_notifyDataErrorCleanup ??= new()).Add(subscription);

    /// <summary>Checks whether a subscription replacement still owns the current binding state.</summary>
    /// <param name="revision">The proposed replacement revision.</param>
    /// <returns>Whether no reentrant refresh invalidated the operation.</returns>
    private bool OwnsNotifySubscriptionRevision(ulong revision) => !IsDetached && revision == _notifySubscriptionRevision;

    /// <summary>Collects every property- and value-level notification error.</summary>
    /// <param name="errors">The merged current payload set.</param>
    /// <returns>Whether every application query completed successfully.</returns>
    private bool TryGetNotifyDataErrors(out List<object?> errors)
    {
        errors = [];
        try
        {
            if (!IsDynamicBinding)
            {
                if (ParentBinding.ValidatesOnNotifyDataErrors && _source.SourceItem is INotifyDataErrorInfo source)
                {
                    AddNotifyDataErrors(source, _source.SourcePropertyName ?? string.Empty, errors);
                }

                return true;
            }

            if (_notifyDataErrorOwnerSubscription is { } owner)
            {
                AddNotifyDataErrors(owner.Source, owner.PropertyName, errors);
                if (ReferenceEquals(owner.Source, _source.Value))
                {
                    AddNotifyDataErrors(owner.Source, string.Empty, errors);
                }
            }

            if (_notifyDataErrorValueSubscription is { } value)
            {
                AddNotifyDataErrors(value.Source, value.PropertyName, errors);
            }

            return true;
        }
        catch (Exception exception) when (!IsCriticalException(exception))
        {
            return false;
        }
    }

    /// <summary>Detaches the asynchronous validation source while retaining the first cleanup failure.</summary>
    /// <param name="failure">The first captured cleanup failure, if any.</param>
    private void ReleaseNotifyDataErrors(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        var owner = _notifyDataErrorOwnerSubscription;
        var value = _notifyDataErrorValueSubscription;
        _notifyDataErrorOwnerSubscription = null;
        _notifyDataErrorValueSubscription = null;
        ReleaseSubscription(owner, ref failure);
        ReleaseSubscription(value, ref failure);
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

    /// <summary>Gets the target's current raw property value.</summary>
    /// <returns>The current target value.</returns>
    private object? GetTargetValue() => TargetProperty is { } dependencyProperty
        ? Target.GetValue(dependencyProperty)
        : GetClrProperty().GetValue(TargetElement);

    /// <summary>Gets the CLR metadata for a target without a dependency property.</summary>
    /// <returns>The target CLR property.</returns>
    private PropertyInfo GetClrProperty() => _property ?? throw new InvalidOperationException("The binding target has no CLR property.");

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
        if (ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
        {
            return value;
        }

        var targetType = TargetProperty?.PropertyType ?? GetClrProperty().PropertyType;
        var culture = ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
        value = ParentBinding.Converter is { } converter
            ? converter.Convert(value, targetType, ParentBinding.ConverterParameter, culture)
            : DefaultValueConverter.Convert(value, targetType, culture);
        return NeedsDefaultConversion(value, targetType)
            ? DefaultValueConverter.Convert(value, targetType, culture)
            : value;
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="sender">The sender value.</param>
    /// <param name="args">The args value.</param>
    private void TargetLostFocus(object? sender, RoutedEventArgs args)
    {
        if (_trigger != UpdateSourceTrigger.LostFocus || IsDetached ||
            (BindingGroup is not null && ParentBinding.UpdateSourceTrigger == UpdateSourceTrigger.Default))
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
            if (expression.IsDetached || expression._transferringTarget)
            {
                return;
            }

            expression._lastTransferredTargetValue = value.NewValue;
            expression._hasTransferredTargetValue = true;
            expression._isDirty = true;
            if (expression._trigger != UpdateSourceTrigger.PropertyChanged ||
                (expression.BindingGroup is not null && expression.ParentBinding.UpdateSourceTrigger == UpdateSourceTrigger.Default))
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

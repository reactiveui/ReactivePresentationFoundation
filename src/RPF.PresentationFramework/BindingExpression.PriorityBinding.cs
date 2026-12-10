// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <content>Provides the single-source expression role owned by a priority binding.</content>
public sealed partial class BindingExpression
{
    /// <summary>Stores the priority expression that owns this child's target publication.</summary>
    private readonly PriorityBindingExpression? _priorityOwner;

    /// <summary>Tracks whether this child currently observes its source.</summary>
    private bool _priorityAttentive;

    /// <summary>Tracks whether a dormant source observer must be replaced.</summary>
    private bool _prioritySourceRetired;

    /// <summary>Stores the last usable or unavailable child transfer result.</summary>
    private object? _priorityValue = DependencyProperty.UnsetValue;

    /// <summary>Tracks whether this activation has already received a source result.</summary>
    private bool _priorityHasReceivedValue;

    /// <summary>Retains a candidate until the parent publishes its selected value.</summary>
    private (ulong Request, object? SourceValue, object? Value, bool SkipUnchanged, bool PreserveCurrentTarget)? _priorityPendingTransfer;

    /// <summary>Guards validation callbacks during completion of a parent-owned transfer.</summary>
    private (ulong ChildRequest, ulong ParentRequest)? _priorityValidationRequest;

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The shared target supplying source context.</param>
    /// <param name="property">The shared target property.</param>
    /// <param name="binding">The child definition.</param>
    /// <param name="template">Whether the owner supplies a template value.</param>
    /// <param name="owner">The expression coordinating child selection.</param>
    internal BindingExpression(FrameworkElement target, DependencyProperty property, Binding binding, bool template, PriorityBindingExpression owner)
        : this(target, null, property, binding, template, owner)
    {
    }

    /// <summary>Gets whether this child's sources are currently attentive.</summary>
    internal bool IsPriorityAttentive => _priorityAttentive;

    /// <summary>Gets the last resolved priority-selection value.</summary>
    internal object? PriorityValue => _priorityValue;

    /// <summary>Gets whether this child only writes the source.</summary>
    internal bool IsPrioritySourceOnly => _mode == BindingMode.OneWayToSource;

    /// <inheritdoc/>
    internal override BindingExpressionBase RootBindingExpression => _priorityOwner ?? _multiChild?.Parent ?? (BindingExpressionBase)this;

    /// <inheritdoc/>
    internal override bool PublishesValidationErrors => IsPriorityActive;

    /// <summary>Gets whether target edits and validation belong to this child.</summary>
    private bool IsPriorityActive => _priorityOwner is null || ReferenceEquals(_priorityOwner.ActiveBindingExpression, this);

    /// <summary>Starts source work only after the parent retains every child.</summary>
    internal void ActivatePriorityChild()
    {
        if (IsDetached || _priorityAttentive)
        {
            return;
        }

        _priorityAttentive = true;
        if (_prioritySourceRetired)
        {
            _prioritySourceRetired = false;
            if (Target is FrameworkElement element)
            {
                _source = new(element, ParentBinding, SourceChanged, true, WritesSource, observeVisualSource: ObservesVisualSource);
                _source.ConfigureVisualParentContext(TargetProperty);
            }
            else
            {
                _source = CreateNonvisualPrioritySource();
            }

            ConfigureDefaultConverter();
            ConfigureSourceOnlyCurrency();
        }

        Refresh();
    }

    /// <summary>Stops source observation while retaining this child's public expression identity.</summary>
    internal void DeactivatePriorityChild()
    {
        if (!_priorityAttentive)
        {
            return;
        }

        _priorityAttentive = false;
        _prioritySourceRetired = true;
        _hasSourceOnlyActivationValue = false;
        _initialized = false;
        _oneTimeSource = null;
        _priorityValue = DependencyProperty.UnsetValue;
        _priorityHasReceivedValue = false;
        _priorityPendingTransfer = null;
        InvalidateValueRequest();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        ReleaseSubscription(_source, ref failure);
        ReleaseNotifyDataErrors(ref failure);
        RefreshValidationPublication();
        failure?.Throw();
    }

    /// <summary>Records a transferred result while keeping the prior value for DoNothing.</summary>
    /// <param name="value">The newly resolved child result.</param>
    /// <returns>Whether the result changes the parent's selection state.</returns>
    internal bool AcceptPriorityValue(object? value)
    {
        if (ReferenceEquals(value, Binding.DoNothing) && _priorityHasReceivedValue)
        {
            return false;
        }

        _priorityHasReceivedValue = true;
        _priorityValue = ReferenceEquals(value, Binding.DoNothing)
            ? TargetProperty!.GetMetadata(Target.GetType()).DefaultValue
            : value;
        return true;
    }

    /// <summary>Completes the selected candidate only after its parent publishes the target.</summary>
    /// <param name="parentRequest">The parent request that published the selected value.</param>
    internal void CompletePriorityTargetTransfer(ulong parentRequest)
    {
        var pending = _priorityPendingTransfer;
        _priorityPendingTransfer = null;
        if (pending is not { } transfer || !CanCompletePriorityTransfer(transfer, parentRequest))
        {
            return;
        }

        _lastTransferredTargetValue = transfer.Value;
        _hasTransferredTargetValue = true;
        _hasSourceOnlyActivationValue = false;
        _isDirty = false;
        _needsValidation &= _updatingSource;
        if (transfer.PreserveCurrentTarget)
        {
            return;
        }

        var previousRequest = _priorityValidationRequest;
        _priorityValidationRequest = (transfer.Request, parentRequest);
        try
        {
            if (!ValidatePublishedTarget(transfer.Request, transfer.SourceValue) || !IsPriorityValidationCurrent())
            {
                return;
            }

            UpdateValidationError(null);
        }
        finally
        {
            _priorityValidationRequest = previousRequest;
        }
    }

    /// <summary>Routes an accepted target edit to the currently selected real child.</summary>
    /// <param name="value">The effective target-property change.</param>
    internal void ReceivePriorityTargetChange(RPF.Core.ReactivePropertyChange<object?> value)
    {
        if (!WritesSource)
        {
            return;
        }

        new TargetObserver(this).OnNext(value);
    }

    /// <summary>Routes lost focus through the active child's normal trigger policy.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="args">The routed focus event.</param>
    internal void ReceivePriorityLostFocus(object? sender, RoutedEventArgs args) => TargetLostFocus(sender, args);

    /// <summary>Refreshes validation and group ownership after the selected child changes.</summary>
    internal void RefreshPriorityActivation()
    {
        RefreshValidationPublication();
        RefreshBindingGroupMembership();
    }

    /// <summary>
    /// Writes a value of an untargeted consumer to the source, through validation, conversion and the source setter as a local binding
    /// does. The accepted source value is read again afterwards.
    /// </summary>
    /// <param name="value">The proposed value of the target.</param>
    internal void ProposeSourceValue(object? value)
    {
        if (IsDetached || _transferringTarget || !WritesSource || !IsPriorityActive || _failedGetterAwaitingRead)
        {
            return;
        }

        _needsValidation = true;
        _isDirty = true;
        var wasUpdating = _updating;
        _updating = true;
        try
        {
            UpdateSourceCore(NormalizeRawTargetNull(value), retransfer: true);
        }
        finally
        {
            _updating = wasUpdating;
        }
    }

    /// <summary>Checks a pending candidate against child and parent publication authority.</summary>
    /// <param name="transfer">The consumed candidate transfer.</param>
    /// <param name="parentRequest">The request that published its selected value.</param>
    /// <returns>Whether the selected candidate still requires completion.</returns>
    private bool CanCompletePriorityTransfer((ulong Request, object? SourceValue, object? Value, bool SkipUnchanged, bool PreserveCurrentTarget) transfer, ulong parentRequest) =>
        CanPublishTargetValue(transfer.Request, transfer.Value) &&
        _priorityOwner!.IsValuePublicationCurrent(parentRequest) && IsPriorityActive &&
        !ShouldSkipUnchangedTargetValue(transfer.SkipUnchanged, transfer.Value);

    /// <summary>Checks that callbacks still belong to the selected parent-owned transfer.</summary>
    /// <returns>Whether the parent and child retain the validation request.</returns>
    private bool IsPriorityValidationCurrent() =>
        _priorityValidationRequest is not { } request ||
        (IsValueRequestCurrent(request.ChildRequest) && _priorityOwner!.IsValuePublicationCurrent(request.ParentRequest) && IsPriorityActive);

    /// <summary>Releases every child resource even when validation retirement invokes a failing callback.</summary>
    private void DisposePriorityChild()
    {
        _priorityPendingTransfer = null;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            ClearValidationErrors();
            _ = DetachExpression();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            _ = DetachExpression();
        }

        try
        {
            ReleaseBindingResources();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Checks whether this expression can refresh its source in its current priority role.</summary>
    /// <returns>Whether the ordinary or attentive child expression can proceed.</returns>
    private bool CanRefreshPriorityChild() => _priorityOwner is null || PreparePriorityRefresh();

    /// <summary>Initializes the retained observer before an attentive child reads its source.</summary>
    /// <returns>Whether the child retains source authority.</returns>
    private bool PreparePriorityRefresh()
    {
        if (!_priorityAttentive || IsDetached)
        {
            return false;
        }

        if (Target is FrameworkElement)
        {
            _source.Initialize();
        }

        return !IsDetached && _priorityAttentive;
    }

    /// <summary>Creates the source observer of a child whose target is not an element; it resolves its context through the mentor of the target.</summary>
    /// <returns>The observer, which reports an unavailable value while the target has no mentor.</returns>
    private BindingValueObserver CreateNonvisualPrioritySource()
    {
        var binding = ParentBinding;
        var path = _nonvisualPath ?? string.Empty;
        BindingValueObserver observer = binding.HasExplicitSource
            ? new(Target, binding, SourceChanged, binding.Source, path, ObservesVisualSource, WritesSource)
            : new(Target, binding, SourceChanged, path, ObservesVisualSource, TargetProperty, WritesSource);
        observer.UnsetWhenWaitingForMentor = true;
        return observer;
    }

    /// <summary>Publishes a child's selection result only while both parent and child retain authority.</summary>
    /// <param name="value">The resolved selection candidate.</param>
    /// <param name="sourceValue">The unconverted source snapshot used for forward validation.</param>
    /// <param name="request">The child's transfer request.</param>
    /// <param name="skipUnchanged">Whether an unchanged effective value may skip forward validation.</param>
    /// <param name="parentRequest">The parent revisions captured before application callbacks.</param>
    /// <returns>Whether the ordinary single-source pipeline owns completion.</returns>
    private bool AcceptPriorityTargetValue(object? value, object? sourceValue, ulong request, bool skipUnchanged, (ulong ValueRequest, ulong EffectiveRevision)? parentRequest)
    {
        if (_priorityOwner is null)
        {
            return true;
        }

        if (!IsValueRequestCurrent(request) || !IsPriorityRequestCurrent(parentRequest))
        {
            return false;
        }

        _priorityPendingTransfer = CanPublishTargetValue(request, value)
            ? (request, sourceValue, value, skipUnchanged, ShouldPreserveCurrentTargetValue(skipUnchanged, value))
            : null;
        _priorityOwner.AcceptChildValue(this, value, parentRequest?.EffectiveRevision);
        return false;
    }

    /// <summary>Rejects a child transfer superseded through the parent's property ownership.</summary>
    /// <param name="request">The parent revisions captured before application callbacks.</param>
    /// <returns>Whether the parent still permits this child transfer.</returns>
    private bool IsPriorityRequestCurrent((ulong ValueRequest, ulong EffectiveRevision)? request) =>
        request is not { } captured || _priorityOwner!.IsValueRequestCurrent(captured.ValueRequest);

    /// <summary>Applies child policies with inherited parent formatting and null replacement.</summary>
    /// <param name="value">The converted child value.</param>
    /// <returns>The child selection value without a metadata-default fallback.</returns>
    private object? ResolveExpressionTargetValue(object? value)
    {
        var targetType = TargetProperty?.PropertyType ?? GetClrProperty().PropertyType;
        if (_priorityOwner is null)
        {
            return ReferenceEquals(value, DependencyProperty.UnsetValue) && TargetProperty is not null
                ? ResolveSourceOnlyActivationValue()
                : ParentBinding.ResolveTargetValue(value, targetType, ParentBinding.ConverterCulture, TargetProperty, Target, EffectiveTargetNullValue);
        }

        if (ReferenceEquals(value, Binding.DoNothing))
        {
            return value;
        }

        value = ResolvePrioritySuccessfulValue(value, targetType);
        return !ReferenceEquals(value, DependencyProperty.UnsetValue) && TargetProperty!.IsValidValue(value!)
            ? value
            : ConvertPriorityPolicyValue(ParentBinding.FallbackValue);
    }

    /// <summary>Resolves the target value and does not use one the target property rejects.</summary>
    /// <param name="convertedValue">The converted value; replaced by the unset value when the property rejects the result.</param>
    /// <returns>The value to publish: the converted value, or the fallback or default value.</returns>
    private object? ResolveAcceptedTargetValue(ref object? convertedValue)
    {
        var value = ResolveExpressionTargetValue(convertedValue);
        if (_priorityOwner is not null || TargetProperty is not { } property || ReferenceEquals(value, Binding.DoNothing) ||
            ReferenceEquals(value, DependencyProperty.UnsetValue) || property.IsValidValue(value!))
        {
            return value;
        }

        // WPF (BindingExpression.TransferValue) reports the transfer as failed and uses the fallback or default value.
        convertedValue = DependencyProperty.UnsetValue;
        return ResolveExpressionTargetValue(DependencyProperty.UnsetValue);
    }

    /// <summary>Applies policies only to successfully converted values.</summary>
    /// <param name="value">The converted source value.</param>
    /// <param name="targetType">The shared target type.</param>
    /// <returns>The formatted successful value, or the unchanged unavailable sentinel.</returns>
    private object? ResolvePrioritySuccessfulValue(object? value, Type targetType)
    {
        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return value;
        }

        var parent = _priorityOwner!.ParentPriorityBinding;
        var replacement = EffectiveTargetNullValue;
        if (value is null && !ReferenceEquals(replacement, DependencyProperty.UnsetValue))
        {
            return replacement;
        }

        var format = ParentBinding.StringFormat ?? parent.StringFormat;
        return format is null || targetType != typeof(string) ? value : FormatPriorityValue(value, format);
    }

    /// <summary>Converts and validates a declared fallback or null replacement for the shared target.</summary>
    /// <param name="value">The declared policy value.</param>
    /// <returns>The legal target value or the unavailable sentinel.</returns>
    private object? ConvertPriorityPolicyValue(object? value)
    {
        if (ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
        {
            return DependencyProperty.UnsetValue;
        }

        var converted = DefaultValueConverter.Convert(value, TargetProperty!.PropertyType, ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture);
        return !ReferenceEquals(converted, DependencyProperty.UnsetValue) && TargetProperty.IsValidValue(converted!)
            ? converted
            : DependencyProperty.UnsetValue;
    }

    /// <summary>Formats the source value before implicit string conversion as the canonical engine does.</summary>
    /// <param name="value">The original converted value.</param>
    /// <param name="format">The effective inherited or child format.</param>
    /// <returns>The formatted value, or the unavailable sentinel for an invalid format.</returns>
    private object FormatPriorityValue(object? value, string format)
    {
        try
        {
            var composite = format.Contains('{') ? format : $"{{0:{format}}}";
            return string.Format(ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture, composite, value);
        }
        catch (FormatException)
        {
            return DependencyProperty.UnsetValue;
        }
    }

    /// <summary>Converts a priority source while retaining values that still need string formatting.</summary>
    /// <param name="value">The resolved source value.</param>
    /// <param name="targetType">The shared target type.</param>
    /// <param name="culture">The child's conversion culture.</param>
    /// <returns>The converted value or a transfer sentinel.</returns>
    private object? ConvertPrioritySourceValue(object? value, Type targetType, Globalization.CultureInfo culture)
    {
        if (ParentBinding.Converter is { } converter)
        {
            value = ConvertApplicationTargetValue(converter, value, targetType, culture);
        }

        var replacement = EffectiveTargetNullValue;
        if (!ReferenceEquals(replacement, DependencyProperty.UnsetValue) && BindingNullValue.IsNull(value))
        {
            return null;
        }

        var format = ParentBinding.StringFormat ?? _priorityOwner!.ParentPriorityBinding.StringFormat;
        if (format is not null && targetType == typeof(string))
        {
            return value;
        }

        return NeedsDefaultConversion(value, targetType) ? ConvertWithDefaultPlan(value, targetType, culture, back: false) : value;
    }
}

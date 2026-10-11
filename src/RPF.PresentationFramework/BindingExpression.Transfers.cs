// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Data;

/// <content>Provides source and target transfers for a single-source binding expression.</content>
public sealed partial class BindingExpression
{
    /// <summary>Runs initial notification conversion while deferring physical target publication.</summary>
    private void ConvertInitialSourceNotification()
    {
        var request = CaptureValueRequestState().ValueRequest;
        var wasUpdating = _updating;
        var wasConverting = _convertingInitialNotification;
        var wasTransferringTarget = _transferringTarget;
        _convertingInitialNotification = true;
        _updating = true;
        _transferringTarget = true;
        try
        {
            ConvertCurrentInitialSourceNotification(request);
        }
        finally
        {
            _updating = wasUpdating;
            _convertingInitialNotification = wasConverting;
            _transferringTarget = wasConverting && wasTransferringTarget;
        }
    }

    /// <summary>Converts one initial notification snapshot while its attachment request remains current.</summary>
    /// <param name="request">The initial attachment's value request.</param>
    private void ConvertCurrentInitialSourceNotification(ulong request)
    {
        if (!PrepareNotificationValidation(request))
        {
            return;
        }

        var sourceValue = _source.Value;
        var hasPathError = _source.HasPathError;
        var convertedValue = ConvertSourceValue(sourceValue);
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        var value = ResolveAcceptedTargetValue(ref convertedValue);
        RecordTargetTransferStatus(hasPathError, sourceValue, convertedValue, value, request, null);
    }

    /// <summary>Runs the staged source-update and validation pipeline.</summary>
    private void UpdateSourceCore()
    {
        if (_transferStatus == BindingStatus.UpdateSourceError)
        {
            _transferStatus = BindingStatus.Active;
        }

        UpdateSourceCore(GetSourceWriteProposal(), retransfer: true);
    }

    /// <summary>Runs source validation against an admitted target proposal.</summary>
    /// <param name="value">The target proposal, which may precede physical storage.</param>
    /// <param name="retransfer">Whether to retransfer the accepted source after writing.</param>
    private void UpdateSourceCore(object? value, bool retransfer)
    {
        if (!retransfer)
        {
            value = NormalizeRawTargetNull(value);
        }

        if (_transferStatus == BindingStatus.UpdateSourceError)
        {
            _transferStatus = BindingStatus.Active;
        }

        var initialValidationError = ValidationError;
        if (!ValidateRules(value, ValidationStep.RawProposedValue))
        {
            return;
        }

        value = ConvertProposedValue(value);
        RecordProposedValueStatus(value);
        if (ShouldSkipSourceUpdate(value) || !ValidateRules(value, ValidationStep.ConvertedProposedValue))
        {
            return;
        }

        if (!AttemptSourceUpdate(value, out _, retransfer))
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

    /// <summary>Records a conversion sentinel after conversion validation has been published.</summary>
    /// <param name="value">The converted proposed value.</param>
    private void RecordProposedValueStatus(object? value)
    {
        if (IsDetached)
        {
            return;
        }

        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            _transferStatus = BindingStatus.UpdateSourceError;
        }
        else if (ReferenceEquals(value, Binding.DoNothing))
        {
            _isDirty = false;
            _needsValidation = false;
        }
    }

    /// <summary>Attempts the setter call and completes WPF's source-update lifetime.</summary>
    /// <param name="value">The converted proposed value.</param>
    /// <param name="forwardValidationError">A forward error published while retransferring a successful or critical update.</param>
    /// <param name="retransfer">Whether to retransfer the accepted source after writing.</param>
    /// <returns>Whether the source setter succeeded.</returns>
    private bool AttemptSourceUpdate(object? value, out ValidationError? forwardValidationError, bool retransfer = true)
    {
        if (_source.IsAsyncIntermediatePending)
        {
            forwardValidationError = null;
            return false;
        }

        if (_source.TrySetAsyncValue(value, exception => CompleteAsyncSourceUpdate(value, exception, retransfer)))
        {
            forwardValidationError = null;
            return false;
        }

        var sourceWritten = false;
        var criticalFailure = false;
        ValidationError? sourceWriteError = null;
        forwardValidationError = null;
        var wasUpdatingSource = _updatingSource;
        _updatingSource = true;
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
            try
            {
                if (retransfer && (sourceWritten || criticalFailure))
                {
                    forwardValidationError = RetransferAfterSourceUpdate(sourceWritten);
                }
            }
            finally
            {
                _isDirty = false;
                _updatingSource = wasUpdatingSource;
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
    private bool CompleteSourceValidation(object? value)
    {
        if (IsDetached || !ValidateRules(value, ValidationStep.UpdatedValue) ||
            !ApplyImplicitDataErrorValidation() || !ValidateRules(value, ValidationStep.CommittedValue))
        {
            return false;
        }

        _needsValidation = false;
        return true;
    }

    /// <summary>Converts the proposed target value back to the source type.</summary>
    /// <param name="value">The raw target value.</param>
    /// <returns>The converted or unchanged proposed value.</returns>
    private object? ConvertProposedValue(object? value)
    {
        var culture = ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
        var rawValue = value;
        value = ParentBinding.Converter is { } converter
            ? ConvertApplicationProposedValue(converter, value, culture)
            : ConvertDefaultOrNullProposedValue(value, culture);

        if (RequiresSourceConversion(value))
        {
            value = ParentBinding.Converter is not null
                ? ConvertDynamically(value!, _source.ValueType, culture, back: true)
                : DefaultValueConverter.ConvertBack(value, _source.ValueType, culture);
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

    /// <summary>Runs application conversion and applies the source type's null policy.</summary>
    /// <param name="converter">The application converter.</param>
    /// <param name="value">The target value.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The proposed value or a transfer sentinel.</returns>
    private object? ConvertApplicationProposedValue(IValueConverter converter, object? value, Globalization.CultureInfo culture)
    {
        value = converter.ConvertBack(value, _source.ValueType, ParentBinding.ConverterParameter, culture);
        if (IsDetached)
        {
            return Binding.DoNothing;
        }

        if (RequiresSourceConversion(value))
        {
            _ = EnsureDynamicConverter();
        }

        return NormalizeApplicationSourceNull(value);
    }

    /// <summary>Checks whether a proposed value needs implicit source-type conversion.</summary>
    /// <param name="value">The proposed source value.</param>
    /// <returns>Whether a converter is needed.</returns>
    private bool RequiresSourceConversion(object? value) =>
        NeedsDefaultConversion(value, _source.ValueType) && !(ReferenceEquals(value, DBNull.Value) && _source.AcceptsDatabaseNull);

    /// <summary>Maps null-like application results to the source's supported null representation.</summary>
    /// <param name="value">The application-converter result.</param>
    /// <returns>The source null, original value, or unavailable sentinel.</returns>
    private object? NormalizeApplicationSourceNull(object? value)
    {
        if (!BindingNullValue.IsNull(value) || (value is not null && _source.ValueType.IsInstanceOfType(value)))
        {
            return value;
        }

        return _source.AcceptsDatabaseNull ? DBNull.Value : BindingNullValue.ForType(_source.ValueType);
    }

    /// <summary>Normalizes null-like values before invoking a default reverse converter.</summary>
    /// <param name="value">The proposed target value.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The normalized null or converted value.</returns>
    private object? ConvertDefaultOrNullProposedValue(object? value, Globalization.CultureInfo culture) =>
        BindingNullValue.IsNull(value) ? NormalizeApplicationSourceNull(value) : ConvertDefaultProposedValue(value, culture);

    /// <summary>Applies the default reverse converter and publishes noncritical application exceptions.</summary>
    /// <param name="value">The proposed target value.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The converted value or unavailable sentinel.</returns>
    private object? ConvertDefaultProposedValue(object? value, Globalization.CultureInfo culture)
    {
        try
        {
            return ConvertWithDefaultPlan(value, _source.ValueType, culture, back: true);
        }
        catch (Exception exception) when (exception is not RPF.RuntimeTypeRegistrationException && !IsCriticalException(exception))
        {
            System.Windows.Diagnostics.BindingTrace.BadConverterForUpdate(this, value, exception);
            PublishExceptionValidationError(exception);
            return DependencyProperty.UnsetValue;
        }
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
        if (_source.IsAsyncPending)
        {
            return false;
        }

        try
        {
            _source.SetValue(value);
            _criticalSourceSetterFailure = false;
            Binding.NotifyDataTransfer(ParentBindingBase, Target, TargetProperty, source: true);
            return true;
        }
        catch (Exception exception) when (!IsCriticalException(exception))
        {
            System.Windows.Diagnostics.BindingTrace.WorkerUpdateFailed(this, UnwrapException(exception));
            PublishExceptionValidationError(exception, sourceWrite: true);
            if (!IsDetached)
            {
                _transferStatus = BindingStatus.UpdateSourceError;
            }

            return false;
        }
        catch
        {
            _criticalSourceSetterFailure = true;
            throw;
        }
    }

    /// <summary>Copies the already resolved source value to the target.</summary>
    /// <param name="refreshSource">Whether to resolve the source before transfer.</param>
    /// <param name="parentRequest">The optional request already captured by context refresh.</param>
    /// <param name="sourceRead">The optional authority captured around an earlier source read.</param>
    /// <param name="allowSourceOnly">Whether an explicit target update may read a source-only binding.</param>
    private void TransferTargetValue(bool refreshSource = false, ulong? parentRequest = null, (bool Current, ulong Revision)? sourceRead = null, bool allowSourceOnly = false)
    {
        Target.VerifyAccess();
        if (IsDetached || _updating || (_mode == BindingMode.OneWayToSource && !allowSourceOnly))
        {
            return;
        }

        var request = parentRequest ?? BeginValueRequest();
        _updating = true;
        try
        {
            TransferTargetValueCore(refreshSource, request, false, sourceRead);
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
    /// <param name="sourceRead">The optional authority captured around an earlier source read.</param>
    private void TransferTargetValueCore(bool refreshSource, ulong request, bool skipUnchanged, (bool Current, ulong Revision)? sourceRead = null)
    {
        _transferringTarget = true;
        try
        {
            TransferPendingTargetValues(refreshSource, request, skipUnchanged, sourceRead);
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
    /// <param name="sourceRead">The optional authority captured around an earlier source read.</param>
    private void TransferPendingTargetValues(bool refreshSource, ulong request, bool skipUnchanged, (bool Current, ulong Revision)? sourceRead)
    {
        for (var pass = 0; pass < SourceTransferPassLimit; pass++)
        {
            _sourceTransferPending = false;
            TransferCurrentTargetValue(refreshSource, request, skipUnchanged, sourceRead);
            if (!_sourceTransferPending || IsDetached)
            {
                return;
            }

            _oneTimeSource = _source.Root;
            request = BeginValueRequest();
            refreshSource = true;
            sourceRead = null;
        }

        throw new InvalidOperationException("Binding source changes did not settle during target conversion.");
    }

    /// <summary>Resolves and publishes a value only while its captured request owns the transfer.</summary>
    /// <param name="refreshSource">Whether to resolve the source before transfer.</param>
    /// <param name="request">The captured owner request.</param>
    /// <param name="skipUnchanged">Whether an unchanged effective target value should skip publication.</param>
    /// <param name="sourceRead">The optional authority captured around an earlier source read.</param>
    private void TransferCurrentTargetValue(bool refreshSource, ulong request, bool skipUnchanged, (bool Current, ulong Revision)? sourceRead)
    {
        var priorityRequest = _priorityOwner?.CaptureValueRequestState();
        var (sourceValue, sourceAuthority) = ReadTargetSourceValue(refreshSource, request, sourceRead);
        var hasPathError = _source.HasPathError;
        sourceValue = ResolveInitialSourceValue(sourceValue);
        RecordGetterRecovery(hasPathError, sourceValue);
        RecordSourcePathStatus(hasPathError, request, priorityRequest);
        if (!PrepareTargetTransferValidation(request))
        {
            return;
        }

        var canReplaceSourceEdits = sourceAuthority.Current &&
            sourceAuthority.Revision == CaptureValueRequestState().EffectiveRevision;
        var value = ConvertTargetSourceValue(sourceValue);
        if (!IsValueRequestCurrent(request) || !IsPriorityRequestCurrent(priorityRequest))
        {
            return;
        }

        CaptureInitialOneTimeUnwindValue(value);

        if (ShouldRestartTargetPublication(canReplaceSourceEdits, value))
        {
            // Settled transfers and initial ordinary TwoWay source reads replace their current edits.
            skipUnchanged &= IsValuePublicationCurrent(request);
            RestartEffectiveValueRequest();
        }

        var convertedValue = value;
        value = ResolveAcceptedTargetValue(ref convertedValue);
        RecordTargetTransferStatus(hasPathError, sourceValue, convertedValue, value, request, priorityRequest);

        if (!AcceptPriorityTargetValue(value, sourceValue, request, skipUnchanged, priorityRequest) || !CanPublishTargetValue(request, value))
        {
            return;
        }

        if (CacheFailedVisualTargetValue(value, request))
        {
            return;
        }

        CompleteTargetTransfer(value, sourceValue, request, skipUnchanged);
    }

    /// <summary>Marks a pending initial getter as recovered when a real source value is read.</summary>
    /// <param name="hasPathError">Whether source resolution failed.</param>
    /// <param name="sourceValue">The resolved source value.</param>
    private void RecordGetterRecovery(bool hasPathError, object? sourceValue)
    {
        if (hasPathError || ReferenceEquals(sourceValue, DependencyProperty.UnsetValue))
        {
            return;
        }

        _failedGetterAwaitingRead = false;
    }

    /// <summary>Records whether a nested initial transfer produced a target proposal.</summary>
    /// <param name="value">The converted transfer result.</param>
    private void CaptureInitialOneTimeUnwindValue(object? value)
    {
        if (!_initialOneTimeTransfer || !_publishingInitialOneTime)
        {
            return;
        }

        _initialOneTimeUnwindDoNothing = ReferenceEquals(value, Binding.DoNothing);
    }

    /// <summary>Prepares notification validation for a target transfer.</summary>
    /// <param name="request">The captured value request.</param>
    /// <returns>Whether the transfer retains authority.</returns>
    private bool PrepareTargetTransferValidation(ulong request) =>
        PrepareNotificationValidation(request) && (!_initialOneTimeTransfer || PrepareNotificationValidation(request));

    /// <summary>Scopes converter-time reentry during the first ordinary OneTime transfer.</summary>
    /// <param name="sourceValue">The resolved source value.</param>
    /// <returns>The converted value.</returns>
    private object? ConvertTargetSourceValue(object? sourceValue)
    {
        var previous = _convertingInitialOneTime;
        _convertingInitialOneTime = _initialOneTimeTransfer;
        try
        {
            return ConvertSourceValue(sourceValue);
        }
        finally
        {
            _convertingInitialOneTime = previous;
        }
    }

    /// <summary>Publishes the current source path status before application conversion callbacks.</summary>
    /// <param name="hasPathError">Whether the captured source path was unavailable.</param>
    /// <param name="request">The captured child request.</param>
    /// <param name="priorityRequest">The captured parent request, when present.</param>
    private void RecordSourcePathStatus(bool hasPathError, ulong request, (ulong ValueRequest, ulong EffectiveRevision)? priorityRequest)
    {
        if (!IsValueRequestCurrent(request) || !IsPriorityRequestCurrent(priorityRequest))
        {
            return;
        }

        var reportPath = hasPathError && _transferStatus != BindingStatus.PathError;
        _transferStatus = hasPathError ? BindingStatus.PathError : BindingStatus.Active;
        ReportPathFailure(reportPath);
    }

    /// <summary>Retains the current transfer's outcome independently of later one-time source notifications.</summary>
    /// <param name="hasPathError">Whether the captured source path was unavailable.</param>
    /// <param name="sourceValue">The unconverted source value.</param>
    /// <param name="convertedValue">The converted value before fallback resolution.</param>
    /// <param name="value">The resolved transfer value.</param>
    /// <param name="request">The captured child request.</param>
    /// <param name="priorityRequest">The captured parent request, when present.</param>
    private void RecordTargetTransferStatus(
        bool hasPathError,
        object? sourceValue,
        object? convertedValue,
        object? value,
        ulong request,
        (ulong ValueRequest, ulong EffectiveRevision)? priorityRequest)
    {
        if (!IsValueRequestCurrent(request) || !IsPriorityRequestCurrent(priorityRequest))
        {
            return;
        }

        if (hasPathError)
        {
            var reportPath = _transferStatus != BindingStatus.PathError;
            _transferStatus = BindingStatus.PathError;
            ReportPathFailure(reportPath);
            return;
        }

        if (ReferenceEquals(convertedValue, Binding.DoNothing))
        {
            if (!_hasCompletedTargetTransfer)
            {
                _transferStatus = ReferenceEquals(ParentBinding.FallbackValue, DependencyProperty.UnsetValue)
                    ? BindingStatus.UpdateTargetError
                    : BindingStatus.Active;
            }

            return;
        }

        var resolved = GetResolvedTransferStatus(sourceValue, convertedValue, value);
        ReportTransferFailure(resolved == BindingStatus.UpdateTargetError && _transferStatus != BindingStatus.UpdateTargetError, sourceValue, convertedValue);
        _transferStatus = resolved;
    }

    /// <summary>Determines whether an unavailable result originated in conversion or source resolution.</summary>
    /// <param name="sourceValue">The unconverted source value.</param>
    /// <param name="convertedValue">The converter result before fallback.</param>
    /// <param name="value">The resolved value after fallback.</param>
    /// <returns>The status associated with the resolved transfer.</returns>
    private BindingStatus GetResolvedTransferStatus(object? sourceValue, object? convertedValue, object? value)
    {
        // WPF leaves default DBNull conversion Active until fallback resolution fails.
        var defaultDatabaseNull = ParentBinding.Converter is null && ReferenceEquals(sourceValue, DBNull.Value);
        var converterRejectedValue = ReferenceEquals(convertedValue, DependencyProperty.UnsetValue) &&
            !ReferenceEquals(sourceValue, DependencyProperty.UnsetValue) && !defaultDatabaseNull;
        var unavailableWithoutFallback = ReferenceEquals(convertedValue, DependencyProperty.UnsetValue) &&
            ReferenceEquals(ParentBinding.FallbackValue, DependencyProperty.UnsetValue);
        return converterRejectedValue || unavailableWithoutFallback || ReferenceEquals(value, DependencyProperty.UnsetValue)
            ? BindingStatus.UpdateTargetError
            : BindingStatus.Active;
    }

    /// <summary>Reads the target source while capturing authority around its application callbacks.</summary>
    /// <param name="refreshSource">Whether to resolve the source before reading.</param>
    /// <param name="request">The captured target-value request.</param>
    /// <param name="sourceRead">The optional authority captured around an earlier source read.</param>
    /// <returns>The source value and the authority captured around its read.</returns>
    private (object? Value, (bool Current, ulong Revision) Authority) ReadTargetSourceValue(
        bool refreshSource,
        ulong request,
        (bool Current, ulong Revision)? sourceRead)
    {
        var current = sourceRead?.Current ?? IsValuePublicationCurrent(request);
        var value = GetSourceValue(refreshSource);
        var revision = sourceRead?.Revision ?? CaptureValueRequestState().EffectiveRevision;
        return (value, (current, revision));
    }

    /// <summary>Determines whether this transfer replaces a converter-time current value.</summary>
    /// <param name="canReplaceSourceEdits">Whether source reads retained the request before notification callbacks.</param>
    /// <param name="value">The converted value before fallback resolution.</param>
    /// <returns>Whether the effective request should be restarted.</returns>
    private bool ShouldRestartTargetPublication(bool canReplaceSourceEdits, object? value) =>
        _hasCompletedTargetTransfer ||
        (_priorityOwner is null && _mode == BindingMode.TwoWay && canReplaceSourceEdits &&
         !ReferenceEquals(value, Binding.DoNothing));

    /// <summary>Completes publication and forward validation for an ordinary single-source transfer.</summary>
    /// <param name="value">The resolved target value.</param>
    /// <param name="sourceValue">The unconverted source snapshot.</param>
    /// <param name="request">The captured child request.</param>
    /// <param name="skipUnchanged">Whether unchanged values may skip publication.</param>
    private void CompleteTargetTransfer(object? value, object? sourceValue, ulong request, bool skipUnchanged)
    {
        if (_initialOneTimeTransfer && !_publishingInitialOneTime)
        {
            var staging = _stagingInitialOneTime;
            try
            {
                CompleteInitialOneTimeTargetTransfer(value, sourceValue, request);
            }
            finally
            {
                if (!staging)
                {
                    _initialOneTimeProposal = null;
                }
            }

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
            _needsValidation &= _updatingSource;
            CompleteSharedProposalAdoption();
            return;
        }

        var contextRevision = _initialOneTimeContextRevision;
        PublishInitialAwareTargetValue(value, request);
        if (!IsValueRequestCurrent(request))
        {
            RevalidateSupersededInitialOneTimeTransfer(contextRevision);
            return;
        }

        _lastTransferredTargetValue = value;
        _hasTransferredTargetValue = true;
        _hasCompletedTargetTransfer = true;
        Binding.NotifyDataTransfer(ParentBindingBase, Target, TargetProperty, source: false);
        if (ValidatePublishedTarget(request, sourceValue))
        {
            UpdateValidationError(null);
        }

        // WPF cleans after forward rules and their error callbacks have returned.
        _isDirty = false;
        _needsValidation &= _updatingSource;
        CompleteSharedProposalAdoption();
    }

    /// <summary>Validates the current target while a nested initial OneTime transfer unwinds.</summary>
    /// <param name="contextRevision">The context revision captured before target publication.</param>
    private void RevalidateSupersededInitialOneTimeTransfer(ulong contextRevision)
    {
        if (!_initialOneTimeTransfer || !_publishingInitialOneTime || IsDetached || contextRevision == _initialOneTimeContextRevision)
        {
            return;
        }

        var request = CaptureValueRequestState().ValueRequest;
        if (!ValidatePublishedTarget(request, _source.Value, _initialOneTimeUnwindDoNothing))
        {
            return;
        }

        UpdateValidationError(null);
    }

    /// <summary>Validates and stages an initial OneTime proposal before target publication.</summary>
    /// <param name="value">The converted target proposal.</param>
    /// <param name="sourceValue">The corresponding source snapshot.</param>
    /// <param name="request">The captured value request.</param>
    private void CompleteInitialOneTimeTargetTransfer(object? value, object? sourceValue, ulong request)
    {
        var staging = _stagingInitialOneTime;
        if (!staging)
        {
            _initialOneTimeProposal = null;
        }

        var history = CaptureInitialOneTimeHistory(staging);
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        var valid = ValidateInitialOneTimeTarget(value, sourceValue);

        if (IsDetached)
        {
            return;
        }

        if (valid)
        {
            UpdateValidationError(null);
        }

        if (TryStageInitialOneTimeProposal(staging, value, sourceValue, request))
        {
            return;
        }

        PublishInitialOneTimeProposal(value, sourceValue, request, history);
    }

    /// <summary>Captures the target history before initial application validation.</summary>
    /// <param name="staging">Whether this is a nested proposal.</param>
    /// <returns>The target identity, effective revision and previous value.</returns>
    private (DependencyProperty? Property, ulong Revision, object? Previous) CaptureInitialOneTimeHistory(bool staging)
    {
        var property = !staging && (ParentBinding.ValidationRules.Count > 0 || ParentBinding.ValidatesOnDataErrors) ? TargetProperty : null;
        var revision = CaptureValueRequestState().EffectiveRevision;
        return (property, revision, property is null ? null : Target.CaptureExpressionPublicationPrevious(property));
    }

    /// <summary>Runs the initial target rule with its lexical reentry state.</summary>
    /// <param name="value">The converted proposal.</param>
    /// <param name="sourceValue">The source snapshot.</param>
    /// <returns>Whether all applicable target validation accepted the proposal.</returns>
    private bool ValidateInitialOneTimeTarget(object? value, object? sourceValue)
    {
        var previous = _validatingInitialOneTime;
        _validatingInitialOneTime = true;
        try
        {
            return ValidateTargetUpdatedRules(value, sourceValue, out var ranDataErrorRule) &&
                (ranDataErrorRule || ApplyImplicitDataErrorValidation());
        }
        finally
        {
            _validatingInitialOneTime = previous;
        }
    }

    /// <summary>Publishes the latest staged initial proposal while retaining its validation result.</summary>
    /// <param name="value">The original target proposal.</param>
    /// <param name="sourceValue">The original source snapshot.</param>
    /// <param name="request">The original value request.</param>
    /// <param name="history">The captured target history.</param>
    private void PublishInitialOneTimeProposal(
        object? value,
        object? sourceValue,
        ulong request,
        (DependencyProperty? Property, ulong Revision, object? Previous) history)
    {
        if (_initialOneTimeProposal is { } proposal)
        {
            (value, sourceValue, request) = proposal;
        }

        _initialOneTimeProposal = null;
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        using var publicationHistory = history.Property is not null && history.Revision != CaptureValueRequestState().EffectiveRevision
            ? Target.BeginExpressionPublicationHistory(history.Property, this, request, history.Previous)
            : null;
        PublishInitialAwareTargetValue(value, request);
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        _lastTransferredTargetValue = value;
        _hasTransferredTargetValue = true;
        _hasCompletedTargetTransfer = true;
        _isDirty = false;
        _needsValidation &= _updatingSource;
    }

    /// <summary>Retains a nested proposal without publishing it.</summary>
    /// <param name="staging">Whether this is a nested staged transfer.</param>
    /// <param name="value">The converted proposal.</param>
    /// <param name="sourceValue">The source snapshot.</param>
    /// <param name="request">The captured value request.</param>
    /// <returns>Whether staging handled the transfer.</returns>
    private bool TryStageInitialOneTimeProposal(bool staging, object? value, object? sourceValue, ulong request)
    {
        if (staging && IsValueRequestCurrent(request))
        {
            _initialOneTimeProposal = (value, sourceValue, request);
        }

        return staging;
    }

    /// <summary>Scopes initial OneTime target publication while callbacks can replace its context.</summary>
    /// <param name="value">The value to publish.</param>
    /// <param name="request">The current value request.</param>
    private void PublishInitialAwareTargetValue(object? value, ulong request)
    {
        var previous = _publishingInitialOneTime;
        _publishingInitialOneTime = _initialOneTimeTransfer;
        try
        {
            PublishTargetValue(value, request);
        }
        finally
        {
            _publishingInitialOneTime = previous;
        }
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
    /// <param name="useNullTarget">Whether an absent nested target proposal supplies a null raw value.</param>
    /// <returns>Whether the publication remains current and valid.</returns>
    private bool ValidatePublishedTarget(ulong request, object? sourceValue, bool useNullTarget = false)
    {
        var rawTargetValue = useNullTarget ? null : GetTargetValue();
        return IsValueRequestCurrent(request) && IsPriorityValidationCurrent() &&
            ValidateTargetUpdatedRules(rawTargetValue, sourceValue, out var ranDataErrorRule) &&
            IsPriorityValidationCurrent() &&
            (ranDataErrorRule || ApplyImplicitDataErrorValidation()) &&
            IsPriorityValidationCurrent();
    }
}

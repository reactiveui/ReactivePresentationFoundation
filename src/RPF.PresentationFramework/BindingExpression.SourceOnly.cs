// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
namespace System.Windows.Data;

/// <summary>Retains provisional and pending values during visual binding attachment.</summary>
public sealed partial class BindingExpression
{
    /// <summary>Tracks an initial visual transfer whose visible value is awaiting invalidation.</summary>
    private bool _pendingFailedVisualActivation;

    /// <summary>Tracks an initial getter failure that has not yet produced a successful source read.</summary>
    private bool _failedGetterAwaitingRead;

    /// <summary>Tracks an initial getter fallback that has not yet been evaluated.</summary>
    private bool _pendingGetterFallback;

    /// <summary>Tracks a failed expression whose later target transfers remain deferred.</summary>
    private bool _retainsDeferredTargetPublication;

    /// <summary>Tracks an owned visual attachment whose initial source write failed critically.</summary>
    private bool _retainsFailedVisualAttachment;

    /// <summary>Tracks whether the current source update failed in the source setter.</summary>
    private bool _criticalSourceSetterFailure;

    /// <summary>Gets whether a failed initial transfer retains this visual binding.</summary>
    internal bool RetainsFailedVisualAttachment => _retainsFailedVisualAttachment && !IsDetached;

    /// <inheritdoc/>
    internal override IDisposable? BeginTargetInvalidation(object publicationIdentity, bool prepared)
    {
        if (!_pendingFailedVisualActivation && !prepared)
        {
            return null;
        }

        var scope = new InitialTargetPublicationScope(this, _initialTargetPublication);
        _initialTargetPublication = publicationIdentity;
        return scope;
    }

    /// <inheritdoc/>
    internal override void CompleteTargetInvalidation()
    {
        _pendingFailedVisualActivation = _retainsDeferredTargetPublication && !IsDetached;
        _pendingGetterFallback = false;
    }

    /// <inheritdoc/>
    internal override bool TryPrepareTargetInvalidation(out object? value, out object? previous)
    {
        if (!_pendingFailedVisualActivation || !_pendingGetterFallback || TargetProperty is not { } property)
        {
            value = null;
            previous = null;
            return false;
        }

        previous = Target.GetValue(property);
        value = ResolveSourceOnlyActivationValue();
        return true;
    }

    /// <summary>Gets the pending metadata default while the attachment still owns the target value.</summary>
    /// <param name="property">The target property being read.</param>
    /// <param name="value">The provisional value, when available.</param>
    /// <returns>Whether the provisional value still owns the read.</returns>
    internal bool TryGetSourceOnlyActivationValue(DependencyProperty property, out object? value)
    {
        var scope = _sourceOnlyActivationScope;
        if (scope?.Visible == true && ReferenceEquals(TargetProperty, property) &&
            (_preparingSourceOnlyProposal || CaptureValueRequestState().EffectiveRevision == scope.EffectiveRevision))
        {
            value = property.GetMetadata(Target.GetType()).ResolveDefault(Target, property);
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>Checks whether a target proposal may update its source before publication.</summary>
    /// <returns>Whether source-only proposal processing is active.</returns>
    private bool CanPrepareSourceOnlyTargetProposal() =>
        _mode == BindingMode.OneWayToSource && _trigger == UpdateSourceTrigger.PropertyChanged &&
        !IsDetached && !_transferringTarget && (!_updating || _sourceOnlyActivationScope is not null) && IsPriorityActive &&
        !(BindingGroup is not null && ParentBinding.UpdateSourceTrigger == UpdateSourceTrigger.Default);

    /// <summary>Checks whether the initial visual getter can retain its attachment after a critical failure.</summary>
    /// <returns>Whether the current expression uses the supported visual attachment route.</returns>
    private bool CanRetainInitialGetterFailure() =>
        _mode is BindingMode.OneWay or BindingMode.TwoWay && _priorityOwner is null && TargetProperty is not null &&
        !UsesRawLocalStorage && !_template && !IsDetached;

    /// <summary>Checks whether initial converter setup can retain this visual expression.</summary>
    /// <returns>Whether the current expression uses a supported visual attachment route.</returns>
    private bool CanRetainInitialConverterFailure() =>
        _priorityOwner is null && TargetProperty is not null && !UsesRawLocalStorage && !_template && !IsDetached;

    /// <summary>Retains a qualifying initial getter failure while preserving its original exception.</summary>
    /// <param name="request">The initial attachment request.</param>
    /// <param name="initialized">Whether this was already an initialized expression.</param>
    private void RefreshSourceObserverWithFailureRetention(ulong request, bool initialized)
    {
        var revision = CaptureValueRequestState().EffectiveRevision;
        try
        {
            RefreshSourceObserver(initialized);
        }
        catch (Exception exception) when (!initialized &&
            ((CanRetainInitialGetterFailure() && _source.IsCriticalGetterFailure(exception)) ||
             (CanRetainInitialConverterFailure() && _source.IsConverterSetupFailure(exception))))
        {
            RetainFailedVisualGetter(request, revision);
            throw;
        }
    }

    /// <summary>Installs the default and fallback cache for a failed initial getter.</summary>
    /// <param name="request">The original attachment request.</param>
    /// <param name="revision">The effective revision before source resolution.</param>
    private void RetainFailedVisualGetter(ulong request, ulong revision)
    {
        if (TargetProperty is not { } property || !ReferenceEquals(Target.ReadProjectedLocalExpression(property), this))
        {
            return;
        }

        _retainsFailedVisualAttachment = true;
        _retainsDeferredTargetPublication = true;
        _failedGetterAwaitingRead = true;
        _pendingGetterFallback = true;
        if (revision == CaptureValueRequestState().EffectiveRevision)
        {
            _pendingFailedVisualActivation = Target.CachePendingExpressionValue(property, DependencyProperty.UnsetValue, this, request, initialDefault: true);
        }
        else
        {
            var value = _mode == BindingMode.TwoWay ? Target.GetValue(property) : DependencyProperty.UnsetValue;
            var currentRequest = BeginValueRequest();
            _pendingFailedVisualActivation = Target.CachePendingExpressionValue(property, value, this, currentRequest, initialDefault: false);
            _pendingGetterFallback = _mode != BindingMode.TwoWay;
        }

        RefreshBindingGroupMembership();
    }

    /// <summary>Retains a TwoWay target edit without writing to a source whose initial getter has not recovered.</summary>
    /// <param name="value">The accepted target value.</param>
    /// <returns>Whether the pending getter handled the edit.</returns>
    private bool AcceptPendingGetterTargetEdit(object? value)
    {
        if (!_failedGetterAwaitingRead)
        {
            return false;
        }

        if (_mode != BindingMode.TwoWay || !_pendingFailedVisualActivation || TargetProperty is not { } property)
        {
            return true;
        }

        var request = BeginValueRequest();
        if (!Target.CachePendingExpressionValue(property, value, this, request, initialDefault: false))
        {
            return true;
        }

        _pendingGetterFallback = false;
        return true;
    }

    /// <summary>Retains a recovered TwoWay target edit as the pending binding base.</summary>
    /// <param name="value">The accepted target value.</param>
    private void RetainRecoveredGetterTargetEdit(object? value)
    {
        if (!_pendingFailedVisualActivation || _mode != BindingMode.TwoWay || TargetProperty is not { } property)
        {
            return;
        }

        var request = BeginValueRequest();
        _ = Target.CachePendingExpressionValue(property, value, this, request, initialDefault: false);
    }

    /// <summary>Records a target mutation that belongs to an in-progress source transfer.</summary>
    /// <param name="value">The accepted target value.</param>
    /// <returns>Whether the source transfer owns this mutation.</returns>
    private bool AcceptTransferringTargetMutation(object? value)
    {
        if (!_transferringTarget)
        {
            return false;
        }

        if (!_source.IsReadingSourceNotification)
        {
            return true;
        }

        _lastTransferredTargetValue = value;
        _hasTransferredTargetValue = true;
        return true;
    }

    /// <summary>Writes the activation value and publishes it on initial attachment.</summary>
    /// <param name="request">The current value request.</param>
    /// <param name="initialized">Whether this expression had already initialized.</param>
    private void CompleteSourceOnlyRefresh(ulong request, bool initialized)
    {
        var activationValue = ResolveSourceOnlyActivationValue();
        if (IsDetached || !IsValueRequestCurrent(request))
        {
            return;
        }

        _sourceOnlyActivationValue = activationValue;
        _hasSourceOnlyActivationValue = true;
        if (!initialized)
        {
            _priorityOwner?.AcceptChildValue(this, activationValue);
        }

        RefreshNotificationErrors();
        if (IsDetached || !IsValueRequestCurrent(request))
        {
            return;
        }

        CompleteSourceOnlyActivation(request, initialized, activationValue);
    }

    /// <summary>Writes the source and completes the initial target publication.</summary>
    /// <param name="request">The active value request.</param>
    /// <param name="initialized">Whether initialization had already completed.</param>
    /// <param name="activationValue">The fallback or metadata default.</param>
    private void CompleteSourceOnlyActivation(ulong request, bool initialized, object? activationValue)
    {
        var property = !initialized && _priorityOwner is null ? TargetProperty : null;
        var previous = property is null ? null : Target.CaptureExpressionPublicationPrevious(property);
        var revision = CaptureValueRequestState().EffectiveRevision;
        _criticalSourceSetterFailure = false;
        try
        {
            UpdateSource();
        }
        catch (Exception exception) when (_criticalSourceSetterFailure && IsCriticalException(exception))
        {
            RetainFailedSourceOnlyActivation(property, activationValue, request, revision);
            throw;
        }

        if (PublishReenteredSourceOnlyActivation(property, previous, revision, request))
        {
            return;
        }

        if (!CanPublishSourceOnlyActivation(request, initialized))
        {
            return;
        }

        PublishSourceOnlyActivation(TargetProperty!, activationValue, request);
    }

    /// <summary>Retains the uncommitted visual expression after its initial critical source failure.</summary>
    /// <param name="property">The initial target identity, if applicable.</param>
    /// <param name="value">The cached initial expression value.</param>
    /// <param name="request">The attachment authority.</param>
    /// <param name="revision">The target revision before entering the setter.</param>
    private void RetainFailedSourceOnlyActivation(DependencyProperty? property, object? value, ulong request, ulong revision)
    {
        if (property is null || UsesRawLocalStorage || _template || IsDetached ||
            !ReferenceEquals(Target.ReadProjectedLocalExpression(property), this))
        {
            return;
        }

        _retainsFailedVisualAttachment = true;
        _retainsDeferredTargetPublication = true;
        if (revision != CaptureValueRequestState().EffectiveRevision)
        {
            var retainedState = CaptureValueRequestState();
            var retainedValue = Target.GetValue(property);
            if (retainedState == CaptureValueRequestState() && !IsDetached && ReferenceEquals(Target.ReadProjectedLocalExpression(property), this))
            {
                var retainedRequest = BeginValueRequest();
                _pendingFailedVisualActivation = Target.CachePendingExpressionValue(property, retainedValue, this, retainedRequest, initialDefault: false);
            }

            return;
        }

        _pendingFailedVisualActivation = Target.CachePendingExpressionValue(property, value, this, request, initialDefault: true);
    }

    /// <summary>Caches an explicit target refresh while its initial effective publication remains pending.</summary>
    /// <param name="value">The converted target proposal.</param>
    /// <param name="request">The active transfer request.</param>
    /// <returns>Whether the pending lifetime handled this proposal.</returns>
    private bool CacheFailedVisualTargetValue(object? value, ulong request)
    {
        if (!_pendingFailedVisualActivation || TargetProperty is not { } property)
        {
            return false;
        }

        if (!Target.CachePendingExpressionValue(property, value, this, request, initialDefault: false))
        {
            return true;
        }

        _failedGetterAwaitingRead = false;
        _pendingGetterFallback = false;
        if (_mode != BindingMode.OneWayToSource)
        {
            return true;
        }

        _sourceOnlyActivationValue = value;
        _hasSourceOnlyActivationValue = true;
        return true;
    }

    /// <summary>Checks whether the initial source-only target publication is still authoritative.</summary>
    /// <param name="request">The captured value request.</param>
    /// <param name="initialized">Whether attachment had already completed.</param>
    /// <returns>Whether the activation can publish its target value.</returns>
    private bool CanPublishSourceOnlyActivation(ulong request, bool initialized) =>
        !initialized && _priorityOwner is null && TargetProperty is not null && !IsDetached && IsValuePublicationCurrent(request);

    /// <summary>Publishes the initial fallback without treating it as an application edit.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The activation fallback or metadata default.</param>
    /// <param name="request">The retained publication authority.</param>
    private void PublishSourceOnlyActivation(DependencyProperty property, object? value, ulong request)
    {
        _sourceOnlyActivationScope?.Hide(request);
        var previous = _transferringTarget;
        _transferringTarget = true;
        try
        {
            Target.SetExpressionValue(property, value, this, request, _template);
        }
        finally
        {
            _transferringTarget = previous;
        }
    }

    /// <summary>Publishes the retained nested value with the initial attachment history.</summary>
    /// <param name="property">The initial target property.</param>
    /// <param name="previous">The value before attachment.</param>
    /// <param name="revision">The effective revision before the setter.</param>
    /// <param name="request">The initial request.</param>
    /// <returns>Whether the nested value was published.</returns>
    private bool PublishReenteredSourceOnlyActivation(DependencyProperty? property, object? previous, ulong revision, ulong request)
    {
        if (property is null || !IsValueRequestCurrent(request) || revision == CaptureValueRequestState().EffectiveRevision)
        {
            return false;
        }

        var retainedValue = Target.GetValue(property);
        var retainedRequest = BeginValueRequest();
        using var history = Target.BeginExpressionPublicationHistory(property, this, retainedRequest, previous);
        PublishSourceOnlyActivation(property, retainedValue, retainedRequest);
        return true;
    }

    /// <summary>Resolves a source-only fallback using WPF's target-property converter policy.</summary>
    /// <returns>The valid fallback or target metadata default.</returns>
    private object? ResolveSourceOnlyActivationValue()
    {
        if (TargetProperty is not { } property)
        {
            return ResolveExpressionTargetValue(DependencyProperty.UnsetValue);
        }

        var fallback = ParentBinding.FallbackValue;
        if (ReferenceEquals(fallback, DependencyProperty.UnsetValue))
        {
            return property.GetMetadata(Target.GetType()).ResolveDefault(Target, property);
        }

        if (property.IsValidValue(fallback))
        {
            return fallback;
        }

        var converter = RPF.RuntimeTypeRegistry.GetConverter(property.PropertyType);
        if (converter.CanConvertFrom(fallback!.GetType()))
        {
            try
            {
                var converted = converter.ConvertFrom(null, CultureInfo.InvariantCulture, fallback);
                if (property.IsValidValue(converted))
                {
                    return converted;
                }
            }
            catch (Exception)
            {
                // WPF uses the target default when fallback conversion fails.
                return property.GetMetadata(Target.GetType()).ResolveDefault(Target, property);
            }
        }

        return property.GetMetadata(Target.GetType()).ResolveDefault(Target, property);
    }

    /// <summary>Closes a provisional scope at the end of its lexical lifetime.</summary>
    /// <param name="scope">The optional scope.</param>
    private readonly struct SourceOnlyActivationLease(SourceOnlyActivationScope? scope) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => scope?.Close();
    }

    /// <summary>Scopes a provisional target value and restores a nested predecessor.</summary>
    private sealed class SourceOnlyActivationScope
    {
        /// <summary>The expression owning this scope.</summary>
        private readonly BindingExpression _owner;

        /// <summary>The prior nested scope, if any.</summary>
        private readonly SourceOnlyActivationScope? _previous;

        /// <summary>Initializes a new instance of the <see cref="SourceOnlyActivationScope"/> class.</summary>
        /// <param name="owner">The expression owning the scope.</param>
        /// <param name="request">The captured value request.</param>
        internal SourceOnlyActivationScope(BindingExpression owner, ulong request)
        {
            _owner = owner;
            _previous = owner._sourceOnlyActivationScope;
            Request = request;
            EffectiveRevision = owner.CaptureValueRequestState().EffectiveRevision;
            Visible = true;
        }

        /// <summary>Gets the captured value request.</summary>
        internal ulong Request { get; }

        /// <summary>Gets the target revision captured before attachment callbacks.</summary>
        internal ulong EffectiveRevision { get; }

        /// <summary>Gets whether the provisional value remains visible.</summary>
        internal bool Visible { get; private set; }

        /// <summary>Restores the predecessor while this scope remains current.</summary>
        internal void Close()
        {
            if (!ReferenceEquals(_owner._sourceOnlyActivationScope, this))
            {
                return;
            }

            _owner._sourceOnlyActivationScope = _previous;
        }

        /// <summary>Stops projecting the default before publishing the accepted value.</summary>
        /// <param name="request">The value request authorizing publication.</param>
        internal void Hide(ulong request)
        {
            if (Request != request)
            {
                return;
            }

            Visible = false;
        }
    }
}

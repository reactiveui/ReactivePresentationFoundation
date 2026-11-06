// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
namespace System.Windows.Data;

/// <summary>Projects source-only attachment values without prematurely publishing them.</summary>
public sealed partial class BindingExpression
{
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
        UpdateSource();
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

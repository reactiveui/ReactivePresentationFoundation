// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Accepts physical deferred bases and genuine coercion modifiers independently.</summary>
public partial class DependencyObject
{
    /// <summary>Accepts and publishes a physical mutation through actual custom metadata.</summary>
    /// <param name="property">The writable property.</param>
    /// <param name="previous">The old native reference.</param>
    /// <param name="physicalBase">The already mutated physical value.</param>
    /// <param name="projection">The live physical projection.</param>
    /// <param name="trustedBaseCoerce">The known metadata callback whose physical input is already accepted.</param>
    internal void PublishPhysicalCurrentValue(
        DependencyProperty property,
        DeferredCurrentValueSnapshot previous,
        object? physicalBase,
        Func<object?> projection,
        CoerceValueCallback trustedBaseCoerce) =>
        PublishPhysicalCurrentValueCore(property, previous, physicalBase, projection, trustedBaseCoerce, default);

    /// <summary>Accepts and publishes a physical mutation while preserving explicitly captured observer history.</summary>
    /// <param name="property">The writable property.</param>
    /// <param name="previous">The old native reference.</param>
    /// <param name="physicalBase">The already mutated physical value.</param>
    /// <param name="projection">The live physical projection.</param>
    /// <param name="trustedBaseCoerce">The known metadata callback whose physical input is already accepted.</param>
    /// <param name="observerPrevious">The independently captured typed value before the physical mutation.</param>
    /// <param name="publishEqualValues">Whether this physical mutation publishes even when its typed values are equal.</param>
    internal void PublishPhysicalCurrentValueWithHistory(
        DependencyProperty property,
        DeferredCurrentValueSnapshot previous,
        object? physicalBase,
        Func<object?> projection,
        CoerceValueCallback trustedBaseCoerce,
        object? observerPrevious,
        bool publishEqualValues = false)
        => PublishPhysicalCurrentValueCore(property, previous, physicalBase, projection, trustedBaseCoerce, new(true, observerPrevious), publishEqualValues);

    /// <summary>Captures a known physical prior value without resolving or caching a deferred property.</summary>
    /// <param name="property">The physical property's identity.</param>
    /// <param name="previous">The exact accepted old native reference or ordinary effective cache.</param>
    /// <param name="physicalPrevious">The known physical aggregate before the change.</param>
    /// <returns>The actual ordinary prior value, or the demanded unresolved physical aggregate.</returns>
    internal object? CapturePhysicalObserverPrevious(DependencyProperty property, DeferredCurrentValueSnapshot previous, Func<object?> physicalPrevious)
    {
        VerifyAccess();
        if (_properties?.HasObservers(property.Storage) != true)
        {
            return null;
        }

        return previous.Value is DeferredPropertyValue ? physicalPrevious() : previous.Value;
    }

    /// <summary>Inspects actual accepted current entry ownership without evaluating its base.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether a current-value entry, rather than a coercion modifier, is selected.</returns>
    internal bool HasCurrentValueModifier(DependencyProperty property)
    {
        VerifyAccess();
        return ReadCurrentValueModifier(property) is { Coerced: null };
    }

    /// <summary>Inspects actual accepted coercion ownership without evaluating its base.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether a composed coercion modifier is selected.</returns>
    internal bool HasCoercedValueModifier(DependencyProperty property)
    {
        VerifyAccess();
        return ReadCurrentValueModifier(property) is not null ||
            (Volatile.Read(ref _localValues) is CurrentValueStorage storage && storage.HasMetadataCoercion(property));
    }

    /// <summary>Checks whether the accepted owner retains an actual physical or deferred base reference.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether physical ownership participates in the selected composition.</returns>
    internal bool HasPhysicalValueModifier(DependencyProperty property)
    {
        VerifyAccess();
        var modifier = ReadCurrentValueModifier(property);
        return modifier?.Deferred is not null || modifier?.Coerced?.BaseReference is not null;
    }

    /// <summary>Shares physical acceptance while distinguishing omitted from explicitly null observer history.</summary>
    /// <param name="property">The writable property.</param>
    /// <param name="previous">The old native reference.</param>
    /// <param name="physicalBase">The already mutated physical value.</param>
    /// <param name="projection">The live physical projection.</param>
    /// <param name="trustedBaseCoerce">The known metadata callback whose physical input is already accepted.</param>
    /// <param name="observerPrevious">The optional typed value captured before the physical mutation.</param>
    /// <param name="publishEqualValues">Whether this physical mutation includes equal typed values.</param>
    private void PublishPhysicalCurrentValueCore(
        DependencyProperty property,
        DeferredCurrentValueSnapshot previous,
        object? physicalBase,
        Func<object?> projection,
        CoerceValueCallback trustedBaseCoerce,
        ObserverPreviousSnapshot observerPrevious,
        bool publishEqualValues = false)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(projection);
        property.EnsureWritable();
        VerifyMutationAccess();
        if (ReferenceEquals(property.GetMetadata(GetType()).CoerceValueCallback, trustedBaseCoerce))
        {
            PublishAcceptedDeferredMutationCore(property, previous, projection, observerPrevious, publishEqualValues);

            return;
        }

        using var phase = BeginValuePublication(property);
        var publication = new ValuePublication(Phase: phase);
        var value = physicalBase;
        if (!TryPreparePhysicalValue(property, ref value, ref previous, publication))
        {
            return;
        }

        var unchanged = Equals(value, physicalBase);
        var request = AcceptDeferredCurrentValueRequest(property, projection);
        if (request?.Deferred is not { } deferred)
        {
            return;
        }

        if (unchanged)
        {
            var coercionReference = new DeferredCoercionReference(projection);
            deferred.Reference = new(coercionReference.Read, coercionReference.Accept);
            PublishInstalledPhysicalMutation(property, previous, request, deferred.Reference, ResolveObserverPrevious(property, observerPrevious), publishEqualValues);
            return;
        }

        var typedPrevious = ResolveObserverPrevious(property, observerPrevious);
        request.Coerced = new(deferred.Reference!, value);
        request.Deferred = null;
        request.Value = physicalBase;
        GetPropertyStore().MaterializeValue(property.Storage, value);
        PublishInstalledPhysicalMutation(property, previous, request, value, typedPrevious, publishEqualValues);
    }

    /// <summary>Composes an actual distinct ordinary current coercion result with its preserved source.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The accepted effective candidate.</param>
    /// <param name="publication">The exact current authority.</param>
    /// <returns>Whether the comparison retained publication authority.</returns>
    private bool AcceptPreparedCurrentCoercion(DependencyProperty property, object? value, in ValuePublication publication)
    {
        if (publication.CurrentValue is not { Deferred: null } request)
        {
            return true;
        }

        var unchanged = Equals(request.Value, value);
        if (!CanPublishValue(property, publication))
        {
            return false;
        }

        request.Coerced = unchanged ? null : new(null, value);
        return true;
    }

    /// <summary>Runs custom acceptance while preserving the actual old deferred getter.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The physical candidate and prepared effective result.</param>
    /// <param name="previous">The old native reference or actual getter snapshot.</param>
    /// <param name="publication">The exact lexical authority.</param>
    /// <returns>Whether this candidate remains accepted.</returns>
    private bool TryPreparePhysicalValue(
        DependencyProperty property,
        ref object? value,
        ref DeferredCurrentValueSnapshot previous,
        in ValuePublication publication)
    {
        using var frame = previous.Value is DeferredPropertyValue reference
            ? new DeferredPreviousRead(this, property, publication.Phase!, reference)
            : null;
        if (frame is not null)
        {
            _activeDeferredPreviousRead = frame;
        }

        ValidateDeferredValueType(property, value);
        ValidateRequestedValue(property, value);
        value = EvaluateEffectiveValue(property, value);
        value = CoerceEffectiveValue(property, value, out _);
        if (frame is not null)
        {
            previous = new(frame.Value);
        }

        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return false;
        }

        ValidateDeferredValueType(property, value);
        ValidateChildAccess(value);
        return true;
    }

    /// <summary>Owns a physical base reference and its distinct accepted coercion result; a value held in its modifier, so that a coercion allocates no record.</summary>
    /// <param name="BaseReference">The independent physical base projection.</param>
    /// <param name="Value">The ordinary accepted effective value.</param>
    private readonly record struct CoercedCurrentValue(DeferredPropertyValue? BaseReference, object? Value);

    /// <summary>Owns an identity-coerced reference until an actual effective read caches its accepted result.</summary>
    /// <param name="projection">The live accepted physical projection.</param>
    private sealed class DeferredCoercionReference(Func<object?> projection)
    {
        /// <summary>Stores the live factory until effective cache acceptance.</summary>
        private Func<object?>? _projection = projection;

        /// <summary>Stores the actual effective cache result independently of request retirement.</summary>
        private object? _value;

        /// <summary>Reads a live or actually cached coercion reference.</summary>
        /// <returns>The ordinary value.</returns>
        internal object? Read() => _projection is { } factory ? factory() : _value;

        /// <summary>Accepts only a real effective cache read.</summary>
        /// <param name="value">The materialized ordinary value.</param>
        internal void Accept(object? value)
        {
            _value = value;
            _projection = null;
        }
    }
}

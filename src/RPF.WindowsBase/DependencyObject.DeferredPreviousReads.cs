// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains actual prior deferred reads only during effective-value preparation.</summary>
public partial class DependencyObject
{
    /// <summary>Stores lexical previous-value read authority on the owner thread.</summary>
    [ThreadStatic]
    private static DeferredPreviousRead? _activeDeferredPreviousRead;

    /// <summary>Prepares a replacement while preserving actual old deferred getter semantics.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The prepared candidate.</param>
    /// <param name="previous">The old reference or getter snapshot.</param>
    /// <param name="publication">The exact authority.</param>
    /// <param name="template">Whether an expression occupies the template layer.</param>
    /// <returns>Whether the prepared candidate remains accepted.</returns>
    private bool TryPrepareWithDeferredPrevious(
        DependencyProperty property,
        ref object? value,
        ref object? previous,
        in ValuePublication publication,
        bool template)
    {
        if (previous is not DeferredPropertyValue reference)
        {
            return TryPrepareEffectiveValue(property, ref value, previous, publication, template);
        }

        using var frame = new DeferredPreviousRead(this, property, publication.Phase!, reference);
        _activeDeferredPreviousRead = frame;
        bool prepared;
        try
        {
            prepared = TryPrepareEffectiveValue(property, ref value, previous, publication, template);
        }
        catch (Exception exception)
        {
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            try
            {
                frame.Restore();
            }
            catch (Exception cleanup)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(cleanup);
            }

            failure.Throw();
            throw;
        }

        previous = frame.Value;
        if (!prepared)
        {
            frame.Restore();
            return false;
        }

        return CanPublishValue(property, publication);
    }

    /// <summary>Reads a deferred old entry while its replacing candidate is being prepared.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The actual old effective value or reentrant winner.</param>
    /// <returns>Whether a live preparation owns this previous read.</returns>
    private bool TryReadDeferredPreviousValue(DependencyProperty property, out object? value)
    {
        for (var frame = _activeDeferredPreviousRead; frame is not null; frame = frame.Previous)
        {
            if (ReferenceEquals(frame.Owner, this) && ReferenceEquals(frame.Property, property) && frame.Phase.IsCurrent(this, property))
            {
                value = frame.Read();
                return true;
            }
        }

        value = null;
        return false;
    }

    /// <summary>Owns an old deferred entry through one callback-capable preparation.</summary>
    private sealed class DeferredPreviousRead : IDisposable
    {
        /// <summary>Stores the live projection until this lexical scope ends.</summary>
        private readonly DeferredPropertyValue _reference;

        /// <summary>Rejects recursive projection while permitting genuine typed prior storage.</summary>
        private bool _evaluating;

        /// <summary>Initializes a new instance of the <see cref="DeferredPreviousRead"/> class.</summary>
        /// <param name="owner">The owner.</param>
        /// <param name="property">The property.</param>
        /// <param name="phase">The exact publication authority.</param>
        /// <param name="reference">The prior live entry.</param>
        internal DeferredPreviousRead(DependencyObject owner, DependencyProperty property, ValuePublicationPhase phase, DeferredPropertyValue reference)
        {
            Owner = owner;
            Property = property;
            Phase = phase;
            phase.MarkEscaped();
            _reference = reference;
            Value = reference;
            Previous = _activeDeferredPreviousRead;
        }

        /// <summary>Gets the owner identity.</summary>
        internal DependencyObject Owner { get; }

        /// <summary>Gets the property identity.</summary>
        internal DependencyProperty Property { get; }

        /// <summary>Gets the lexical acceptance authority.</summary>
        internal ValuePublicationPhase Phase { get; }

        /// <summary>Gets the enclosing read frame.</summary>
        internal DeferredPreviousRead? Previous { get; }

        /// <summary>Gets the live reference or an actual effective-read snapshot.</summary>
        internal object? Value { get; private set; }

        /// <inheritdoc/>
        public void Dispose() => _activeDeferredPreviousRead = Previous;

        /// <summary>Preserves the earlier accepted entry when its replacement preparation fails.</summary>
        internal void Restore()
        {
            if (_reference.IsFactoryDefault)
            {
                // A demanded factory default already owns its ordinary default
                // cache. A failed proposal must never convert it to a current value.
                return;
            }

            if (!Phase.IsCurrent(Owner, Property))
            {
                return;
            }

            var reference = _reference;
            var request = Owner.AcceptDeferredCurrentValueRequest(Property, reference.Read);
            if (request?.Deferred is not { } deferred || ReferenceEquals(Value, reference))
            {
                return;
            }

            request.Value = Value;
            deferred.Factory = null;
            deferred.Reference = null;
            Owner.GetPropertyStore().MaterializeValue(Property.Storage, Value);
        }

        /// <summary>Projects and silently caches an actual old effective read.</summary>
        /// <returns>The old typed value or accepted reentrant successor.</returns>
        internal object? Read()
        {
            if (_reference.IsFactoryDefault)
            {
                var previous = _reference.Read();
                if (!Phase.IsCurrent(Owner, Property))
                {
                    return Owner.GetValue(Property);
                }

                Value = previous;
                return previous;
            }

            if (_evaluating)
            {
                return Owner.ReadPreviousTypedEffectiveValue(Property);
            }

            if (!ReferenceEquals(Value, _reference))
            {
                return Value;
            }

            _evaluating = true;
            try
            {
                var selected = Owner.ReadCurrentValueModifier(Property);
                var value = selected?.Deferred is { Factory: not null } deferred && ReferenceEquals(deferred.Reference, _reference)
                    ? Owner.MaterializeDeferredCurrentValue(Property, selected)
                    : _reference.Read();
                if (!Phase.IsCurrent(Owner, Property))
                {
                    return Owner.GetValue(Property);
                }

                ValidateDeferredValueType(Property, value);
                ValidateChildAccess(value);
                Value = value;
                _reference.AcceptEffectiveRead(value);
                Owner.GetPropertyStore().MaterializeValue(Property.Storage, value);
                return value;
            }
            finally
            {
                _evaluating = false;
            }
        }
    }
}

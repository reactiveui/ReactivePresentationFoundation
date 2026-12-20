// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Connects accepted animation sources to the existing lexical publication chain.</summary>
public partial class DependencyObject
{
    /// <summary>Gets whether this thread has any effective-value attempt to invalidate.</summary>
    internal static bool HasActiveValuePublication => _activePublicationPhase is not null;

    /// <summary>Reads an accepted animation output without invoking a timeline.</summary>
    /// <param name="property">The animated property.</param>
    /// <param name="value">The accepted uncoerced output.</param>
    /// <returns>Whether a live animation owns a cached output.</returns>
    internal virtual bool TryReadAnimationOutput(DependencyProperty property, out object? value)
    {
        value = null;
        return false;
    }

    /// <summary>Promotes an evaluated animation output at acceptance.</summary>
    /// <param name="property">The animated property.</param>
    /// <param name="identity">The exact evaluated animation storage.</param>
    /// <param name="value">The evaluated output.</param>
    /// <param name="producesValue">Whether active animation contributes the output.</param>
    internal virtual void AcceptAnimationOutput(DependencyProperty property, object identity, object? value, bool producesValue)
    {
    }

    /// <summary>Stages an animation output under its exact lexical authority.</summary>
    /// <param name="property">The animated property.</param>
    /// <param name="identity">The exact evaluated animation storage.</param>
    /// <param name="value">The evaluated output.</param>
    /// <param name="producesValue">Whether active animation contributes the output.</param>
    internal void StageAnimationOutput(DependencyProperty property, object identity, object? value, bool producesValue)
    {
        for (var phase = _activePublicationPhase; phase is not null; phase = phase.Previous)
        {
            if (phase.IsOwnedBy(this, property))
            {
                phase.AnimationIdentity = identity;
                phase.AnimationOutput = value;
                phase.AnimationProducesValue = producesValue;
                return;
            }
        }
    }

    /// <summary>Reads the accepted constrained base without its animation output.</summary>
    /// <param name="property">The animated property.</param>
    /// <returns>The accepted current or constrained base.</returns>
    internal object? ReadAnimationBaseValue(DependencyProperty property)
    {
        if (ReadCurrentValueModifier(property) is { } modifier)
        {
            return modifier.Coerced is { } coerced ? coerced.Value : ReadCurrentValueBase(property, modifier);
        }

        return GetBaseValue(property);
    }

    /// <summary>Begins one opaque animation attempt without an additional token allocation.</summary>
    /// <param name="property">The animated identity.</param>
    /// <returns>The exact lexical phase.</returns>
    internal object BeginAnimationPublication(DependencyProperty property)
    {
        VerifyPropertyStoreAccess();
        var phase = BeginValuePublication(property);
        phase.MarkEscaped();
        return phase;
    }

    /// <summary>Checks whether the exact live animation attempt may continue.</summary>
    /// <param name="property">The animated identity.</param>
    /// <param name="token">The exact opaque phase.</param>
    /// <returns>Whether no later accepted mutation superseded the attempt.</returns>
    internal bool IsAnimationPublicationCurrent(DependencyProperty property, object token) =>
        RequireAnimationPublication(property, token).IsCurrent(this, property);

    /// <summary>Checks the enclosing animation evaluation without adding another phase.</summary>
    /// <param name="property">The evaluated identity.</param>
    /// <returns>The newest matching phase's authority, or true outside a publication.</returns>
    internal bool IsAnimationEvaluationCurrent(DependencyProperty property)
    {
        // Synchronous callback scopes finish before returning, restoring this evaluation's
        // exact enclosing phase. A direct protected extension invocation has no phase.
        for (var phase = _activePublicationPhase; phase is not null; phase = phase.Previous)
        {
            if (phase.IsOwnedBy(this, property))
            {
                return phase.IsCurrent(this, property);
            }
        }

        return true;
    }

    /// <summary>Initializes and reads an origin using the animation's own authority.</summary>
    /// <param name="property">The animated identity.</param>
    /// <param name="token">The exact opaque phase.</param>
    /// <returns>The effective origin, or null when the attempt became obsolete.</returns>
    internal object? ReadAnimationOrigin(DependencyProperty property, object token)
    {
        var phase = RequireAnimationPublication(property, token);
        if (!phase.IsCurrent(this, property))
        {
            return null;
        }

        InitializeStorage(property, phase: phase);
        return phase.IsCurrent(this, property) ? GetValue(property) : null;
    }

    /// <summary>Refreshes an accepted animation using its existing lexical phase.</summary>
    /// <param name="property">The animated identity.</param>
    /// <param name="token">The exact opaque phase.</param>
    internal void RefreshAnimationPublication(DependencyProperty property, object token)
    {
        var phase = RequireAnimationPublication(property, token);
        if (!phase.IsCurrent(this, property))
        {
            return;
        }

        VerifyMutationAccess();
        if (!phase.IsCurrent(this, property))
        {
            return;
        }

        InvalidateExpressionValueRequest(property, ExpressionValuePriority.Local, false);
        if (!phase.IsCurrent(this, property))
        {
            return;
        }

        InvalidateInheritedValueRequest(property);
        phase.ConsumesAnimationCurrent = true;
        RefreshEffectiveValue(property, phase);
    }

    /// <summary>Records an actual animation mutation without invoking any application callback.</summary>
    /// <param name="property">The identity whose animation state was actually changed.</param>
    /// <param name="token">The exact producing phase.</param>
    internal void AcceptAnimationPublication(DependencyProperty property, object token) =>
        InvalidateOlderValuePublications(property, RequireAnimationPublication(property, token));

    /// <summary>Records accepted clock state before any later virtual or event callback.</summary>
    /// <param name="property">An actually attached animated identity.</param>
    internal void AcceptAnimationClockMutation(DependencyProperty property)
    {
        VerifyPropertyStoreAccess();
        InvalidateOlderValuePublications(property);
    }

    /// <summary>Finishes exactly the calling thread's head phase, including an invalidated head.</summary>
    /// <param name="property">The animated identity.</param>
    /// <param name="token">The exact opaque phase.</param>
    internal void EndAnimationPublication(DependencyProperty property, object token)
    {
        var phase = RequireAnimationPublication(property, token);
        if (!ReferenceEquals(_activePublicationPhase, phase))
        {
            throw new InvalidOperationException("Only the executing thread's head publication can finish.");
        }

        phase.Dispose();
    }

    /// <summary>Validates token identity and lexical membership without application code.</summary>
    /// <param name="property">The animated identity.</param>
    /// <param name="token">The exact opaque phase.</param>
    /// <returns>The validated existing phase.</returns>
    private ValuePublicationPhase RequireAnimationPublication(DependencyProperty property, object token)
    {
        if (!ReferenceEquals(_propertyOwner, Thread.CurrentThread) || token is not ValuePublicationPhase phase ||
            !phase.IsOwnedBy(this, property))
        {
            throw new InvalidOperationException("The publication must belong to this owner, property and executing thread.");
        }

        for (var active = _activePublicationPhase; active is not null; active = active.Previous)
        {
            if (ReferenceEquals(active, phase))
            {
                return phase;
            }
        }

        throw new InvalidOperationException("The publication is outside its lexical lifetime.");
    }
}

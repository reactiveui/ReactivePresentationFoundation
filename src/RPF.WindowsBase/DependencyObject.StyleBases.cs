// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using InheritedValueContext = (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion);

namespace System.Windows;

/// <content>Retains accepted native style bases independently of rejected raw definitions.</content>
public partial class DependencyObject
{
    /// <summary>Captures the uncoerced value selected by one explicit resolution scope.</summary>
    /// <param name="value">The actual selected value.</param>
    /// <param name="phase">The owning resolution.</param>
    /// <returns>The selected value, unchanged.</returns>
    private static object? CaptureResolvedBase(object? value, ValuePublicationPhase? phase)
    {
        if (phase is not null)
        {
            phase.ResolvedBase = value;
            phase.HasResolvedBase = true;
        }

        return value;
    }

    /// <summary>Determines whether an accepted value needs its raw base retained.</summary>
    /// <param name="property">The accepted identity.</param>
    /// <param name="phase">The accepting preparation.</param>
    /// <param name="storage">The next accepted snapshot.</param>
    /// <returns>Whether a constrained or native style entry needs raw state.</returns>
    private static bool NeedsStyleBase(DependencyProperty property, ValuePublicationPhase phase, CurrentValueStorage storage) =>
        storage.StyleBases?.ContainsKey(property) == true || phase.HasMetadataCoercion;

    /// <summary>Requires a retained base to match the producer actually accepted by Core.</summary>
    /// <param name="storage">The captured accepted snapshot.</param>
    /// <param name="property">The selected identity.</param>
    /// <returns>The retained base only while its actual producer remains accepted.</returns>
    private static AcceptedStyleBase? ReadCertifiedStyleBase(CurrentValueStorage storage, DependencyProperty property)
    {
        var retained = storage.StyleBases?.GetValueOrDefault(property);
        return retained is { RetainsBase: true } accepted && storage.TryReadAcceptedSource(property, out var source) && source == accepted.Source
            ? accepted
            : null;
    }

    /// <summary>Initializes a selected layer using its actual producer policy.</summary>
    /// <param name="property">The selected identity.</param>
    /// <param name="priority">The layer precedence.</param>
    /// <param name="styleSource">The actual style producer.</param>
    /// <param name="guardParentContext">Whether parent authority is guarded.</param>
    /// <param name="context">The parent authority.</param>
    private void InitializeLayerStorage(DependencyProperty property, ExpressionValuePriority priority, StyleValueProducer styleSource, bool guardParentContext, InheritedValueContext context)
    {
        if (priority == ExpressionValuePriority.Style)
        {
            SetStyleBaseRetention(property, styleSource.RetainsBase);
        }

        if (styleSource.RetainsBase)
        {
            InitializeStyleStorage(property, guardParentContext, context);
        }
        else
        {
            InitializeStorage(property, guardParentContext: guardParentContext, context: context);
        }
    }

    /// <summary>Changes native style reevaluation without changing ordinary raw-layer extensions.</summary>
    /// <param name="property">The affected identity.</param>
    /// <param name="retain">The selected reevaluation policy.</param>
    private void SetStyleBaseRetention(DependencyProperty property, bool retain)
    {
        if (!retain && (_localValues is not CurrentValueStorage existing || existing.StyleBases?.ContainsKey(property) != true))
        {
            return;
        }

        var storage = CreateAcceptanceStorage(false);
        var bases = storage.EnsureStyleBases();
        if (bases.GetValueOrDefault(property) is { } accepted)
        {
            bases[property] = accepted with { RetainsBase = retain };
        }
        else if (retain)
        {
            bases[property] = null;
        }
        else
        {
            _ = bases.Remove(property);
        }

        Volatile.Write(ref _localValues, storage);
    }

    /// <summary>Stores a raw base only at the existing effective acceptance boundary.</summary>
    /// <param name="property">The accepted identity.</param>
    /// <param name="phase">The exact accepting preparation.</param>
    /// <param name="storage">The exclusively owned next snapshot.</param>
    private void RetainStyleBase(DependencyProperty property, ValuePublicationPhase phase, CurrentValueStorage storage)
    {
        if (!NeedsStyleBase(property, phase, storage) || phase.ResolvedSource is not { IsExpression: false } source)
        {
            return;
        }

        var bases = storage.EnsureStyleBases();
        var retains = bases.TryGetValue(property, out var old) && (old?.RetainsBase != false);
        if (phase.Candidate is { } candidate)
        {
            bases[property] = new(candidate.RawBase, source, candidate.IsCurrent ? candidate.Origin : CurrentValueOrigin.Local, retains);
        }
        else if (phase.HasResolvedBase)
        {
            var origin = ReadCurrentValueOrigin(property);
            bases[property] = new(phase.ResolvedBase, source, origin == CurrentValueOrigin.Unknown ? CurrentValueOrigin.Fallback : origin, retains);
        }
    }

    /// <summary>Reuses a previously accepted native style base until explicit invalidation.</summary>
    /// <param name="property">The current operation's identity.</param>
    /// <param name="candidate">The current operation.</param>
    /// <param name="phase">The exact source capture.</param>
    /// <param name="value">The retained uncoerced value.</param>
    /// <returns>Whether the accepted base supplies this operation.</returns>
    private bool TryReadAcceptedStyleBase(DependencyProperty property, EffectiveValueCandidate candidate, ValuePublicationPhase phase, out object? value)
    {
        value = null;
        if (candidate.InvalidatesCurrent || !HasStoredValue(property) || HasLocalExpression(property) ||
            _localValues is not CurrentValueStorage storage || ReadCertifiedStyleBase(storage, property) is not { } accepted)
        {
            return false;
        }

        value = accepted.Value;
        candidate.Origin = accepted.Origin;
        phase.ResolvedSource = accepted.Source;
        return true;
    }

    /// <summary>Captures the previous raw base without coercing an unselected default during style initialization.</summary>
    /// <param name="property">The affected identity.</param>
    /// <param name="guardParentContext">Whether the parent request must remain current.</param>
    /// <param name="context">The parent request.</param>
    private void InitializeStyleStorage(DependencyProperty property, bool guardParentContext, InheritedValueContext context)
    {
        if (HasInitializedCurrentStorage(property))
        {
            return;
        }

        if (ReadCurrentValueModifier(property) is not null)
        {
            InitializeStorage(property, guardParentContext: guardParentContext, context: context);
            return;
        }

        using var phase = BeginValuePublication(property);
        var publication = new ValuePublication(GuardParentContext: guardParentContext, Context: context, Phase: phase);
        var value = ResolveValue(property, phase);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        AcceptInitialStorage(property, value, false, phase);
    }

    /// <summary>Stores the accepted value and its already certified producer.</summary>
    /// <param name="Value">The actual uncoerced value.</param>
    /// <param name="Source">The producer certified by the existing lexical resolution.</param>
    /// <param name="Origin">The selected raw precedence.</param>
    /// <param name="RetainsBase">Whether native style reevaluation uses this base.</param>
    private readonly record struct AcceptedStyleBase(object? Value, ValueSourceIdentity Source, CurrentValueOrigin Origin, bool RetainsBase);

    /// <summary>Groups the actual style producer and its reevaluation policy.</summary>
    /// <param name="Source">The selected producer.</param>
    /// <param name="RetainsBase">Whether native style operations retain their accepted base.</param>
    private readonly record struct StyleValueProducer(BaseValueSourceInternal Source = BaseValueSourceInternal.Style, bool RetainsBase = false);
}

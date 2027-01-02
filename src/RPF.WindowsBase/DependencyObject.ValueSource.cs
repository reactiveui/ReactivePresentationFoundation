// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Exposes source identity to framework consumers without comparing only effective values.</summary>
public partial class DependencyObject
{
    /// <summary>Targets only the explicit source resolution currently running on this thread.</summary>
    [ThreadStatic]
    private static ValuePublicationPhase? _activeSourceResolution;

    /// <summary>Stores only defaults certified by immutable snapshot producers, never by value equality.</summary>
    private HashSet<DependencyProperty>? _frozenDefaultSources;

    /// <summary>Describes whether an ancestor has a real property contribution, rather than only metadata defaults.</summary>
    internal enum InheritanceContribution
    {
        /// <summary>No effective contribution exists for this identity.</summary>
        Absent,

        /// <summary>An actual base or modified default contributes.</summary>
        Present,

        /// <summary>An extension stored a value without certifying its producer.</summary>
        Unknown,
    }

    /// <summary>Gets the trusted framework route used only when this owner has no accepted property entry.</summary>
    internal virtual DependencyObject? ValueSourceInheritanceParent => null;

    /// <summary>Gets whether a detached initialization boundary preserves this owner's accepted inherited cache.</summary>
    internal virtual bool UsesCachedDetachedBoundaryInheritance => false;

    /// <summary>Determines whether an inherited property can cross this owner's edge to its parent.</summary>
    /// <param name="property">The inherited property identity.</param>
    /// <param name="parent">The immediate inheritance parent.</param>
    /// <returns>Whether the property can cross the edge.</returns>
    internal virtual bool CanInheritFromParent(DependencyProperty property, DependencyObject parent) =>
        AllowsCapturedInheritanceBoundary(property, parent.GetType(), CaptureInheritanceBoundary(parent)) ||
        CanReadRetainedChildBoundary(property, parent);

    /// <summary>Captures the property-independent boundary on an actual parent edge.</summary>
    /// <param name="parent">The immediate inheritance parent.</param>
    /// <returns>The boundary flags observed at synchronization.</returns>
    internal virtual InheritanceBoundaryFlags CaptureInheritanceBoundary(DependencyObject parent) => InheritanceBoundaryFlags.None;

    /// <summary>Checks a captured boundary without reading mutable behavior from either endpoint.</summary>
    /// <param name="property">The inherited property identity.</param>
    /// <param name="parentType">The captured immediate parent's type.</param>
    /// <param name="boundary">The captured boundary flags.</param>
    /// <returns>Whether the property may cross the captured edge.</returns>
    internal virtual bool AllowsCapturedInheritanceBoundary(DependencyProperty property, Type parentType, InheritanceBoundaryFlags boundary) => true;

    /// <summary>Reads accepted or structural uncached source identity without evaluating a value provider.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="modifiers">Only this owner's accepted modifiers, never the ancestor's modifiers.</param>
    /// <returns>The certified source, a structural default/inherited source, or unknown for an uncertified stored value.</returns>
    internal BaseValueSourceInternal ReadValueSource(
        DependencyProperty property,
        out (bool IsExpression, bool IsAnimated, bool IsCoerced, bool IsCurrent) modifiers)
    {
        if (GetReadOnlyValueGetter(property) is { } read)
        {
            VerifyAccess();
            modifiers = default;
            return read(this).Source;
        }

        return ReadOrdinaryValueSource(property, out modifiers);
    }

    /// <summary>Identifies the base being coerced without exposing an uncommitted source to ordinary readers.</summary>
    /// <param name="property">The property undergoing coercion.</param>
    /// <returns>Whether the pending base or, outside publication, the accepted base is the default.</returns>
    internal bool IsDefaultCoercionBase(DependencyProperty property) =>
        _activePublicationPhase is { ResolvedSource: { } source } phase && phase.IsOwnedBy(this, property)
            ? source.Source == BaseValueSourceInternal.Default && !source.IsExpression
            : ReadValueSource(property, out _) == BaseValueSourceInternal.Default;

    /// <summary>Distinguishes actual ancestor contributions from initialized metadata defaults and uncertified providers.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The structural contribution state, independent of equality with any default.</returns>
    internal InheritanceContribution ReadInheritanceContribution(DependencyProperty property)
    {
        var source = ReadValueSource(property, out var modifiers);
        if (source == BaseValueSourceInternal.Unknown)
        {
            return InheritanceContribution.Unknown;
        }

        return source != BaseValueSourceInternal.Default || modifiers.IsExpression || modifiers.IsAnimated || modifiers.IsCoerced || modifiers.IsCurrent
            ? InheritanceContribution.Present
            : InheritanceContribution.Absent;
    }

    /// <summary>Evaluates an actual ancestor contribution during normal resolution, never an absent metadata default.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="value">The ancestor value from the one normal getter evaluation.</param>
    /// <returns>Whether a contribution remains after that callback-capable read.</returns>
    internal bool TryReadInheritedValue(DependencyProperty property, out object? value)
    {
        value = null;
        if (ReadInheritanceContribution(property) == InheritanceContribution.Absent)
        {
            return false;
        }

        value = GetValue(property);
        return ReadInheritanceContribution(property) != InheritanceContribution.Absent;
    }

    /// <summary>Captures the actual default producer during the existing callback-capable freeze read.</summary>
    /// <param name="property">The observed identity.</param>
    /// <param name="metadataDefault">Whether the actual resolution certified a metadata or factory default.</param>
    /// <returns>The value obtained by the one existing getter evaluation.</returns>
    internal object? ReadValueForFrozenCapture(DependencyProperty property, out bool metadataDefault)
    {
        var phase = new ValuePublicationPhase();
        phase.Begin(this, property, null, NoExpressionPublication, null);
        using var resolution = new SourceResolutionScope(phase);
        var value = GetValue(property);
        metadataDefault = phase.ResolvedSource is { Source: BaseValueSourceInternal.Default, IsExpression: false };
        return value;
    }

    /// <summary>Reads modifiers only when an accepted entry or completed expression publication certifies a local base source.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="modifiers">The accepted expression, animation, coercion, and current flags.</param>
    /// <returns>Whether accepted local ownership is available, independently of unresolved raw layers.</returns>
    /// <remarks>This does not resolve absent entries or classify lower sources. Inspection never evaluates the local expression.</remarks>
    internal bool TryReadAcceptedLocalValueSource(
        DependencyProperty property,
        out (bool IsExpression, bool IsAnimated, bool IsCoerced, bool IsCurrent) modifiers)
    {
        if (TryReadAcceptedValueSource(property, out var source, out modifiers) && source == BaseValueSourceInternal.Local)
        {
            return true;
        }

        modifiers = default;
        return false;
    }

    /// <summary>Reads only source identities certified by actual resolution and effective storage acceptance.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="source">The accepted base source, or unknown when no certificate exists.</param>
    /// <param name="modifiers">The accepted expression, animation, coercion, and current flags.</param>
    /// <returns>Whether accepted source ownership is available without evaluating any value provider.</returns>
    internal bool TryReadAcceptedValueSource(
        DependencyProperty property,
        out BaseValueSourceInternal source,
        out (bool IsExpression, bool IsAnimated, bool IsCoerced, bool IsCurrent) modifiers)
    {
        VerifyAccess();
        if (Volatile.Read(ref _localValues) is not CurrentValueStorage storage)
        {
            source = BaseValueSourceInternal.Unknown;
            modifiers = default;
            return false;
        }

        var hasEntry = storage.AcceptedEntries.TryGetValue(property, out var entry);
        var hasIdentity = storage.TryReadAcceptedSource(property, out var identity);
        if (hasEntry && entry is { IsPendingDefault: true, Origin: CurrentValueOrigin.Local })
        {
            identity = new(BaseValueSourceInternal.Local, entry.RawExpression is not null);
        }
        else if (!hasIdentity && hasEntry && entry is { Origin: CurrentValueOrigin.Local })
        {
            identity = new(BaseValueSourceInternal.Local, entry.RawExpression is not null);
        }
        else if (!hasIdentity)
        {
            source = BaseValueSourceInternal.Unknown;
            modifiers = default;
            return false;
        }

        source = identity.Source;
        var current = ReadSnapshotCurrentValueModifier(property, storage);
        modifiers = (
            identity.IsExpression,
            TryReadAnimationOutput(property, out _),
            current is not null || storage.HasMetadataCoercion(property),
            current is { Coerced: null });
        return true;
    }

    /// <summary>Certifies the branch that supplied a value during an explicitly targeted source resolution.</summary>
    /// <param name="property">The property being resolved.</param>
    /// <param name="source">The selected producer.</param>
    /// <param name="expression">Whether the actual selected base belongs to an expression.</param>
    internal void StageResolvedValueSource(DependencyProperty property, BaseValueSourceInternal source, bool expression = false)
    {
        if (_activeSourceResolution is not { } phase || !phase.IsOwnedBy(this, property))
        {
            return;
        }

        phase.ResolvedSource = new(source, expression);
    }

    /// <summary>Reads the stored style layer's source without evaluating a value or refreshing framework resources.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The producer identity, or unknown when the style layer is absent.</returns>
    internal BaseValueSourceInternal ReadStoredStyleValueSource(DependencyProperty property)
    {
        VerifyAccess();
        if (!HasLayerValue(_styleValues, property))
        {
            return BaseValueSourceInternal.Unknown;
        }

        return _styleValues is StyleValueStorage storage && storage.Sources.TryGetValue(property, out var source)
            ? source
            : BaseValueSourceInternal.Style;
    }

    /// <summary>Stores a producer-certified style source at the same boundary as its raw value.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The accepted style candidate.</param>
    /// <param name="source">The actual theme, implicit, or application style producer.</param>
    internal void SetStyleValue(DependencyProperty property, object? value, BaseValueSourceInternal source) =>
        SetLayerValue(ref _styleValues, property, value, ExpressionValuePriority.Style, styleSource: new(source, true));

    /// <summary>Checks whether an assignment or modifier supplies a value independently of metadata defaults.</summary>
    /// <param name="property">The property whose effective source is inspected.</param>
    /// <returns>Whether a nondefault source or effective modifier supplies the value.</returns>
    internal bool HasNonDefaultValueSource(DependencyProperty property)
    {
        VerifyAccess();
        if (ReadCurrentValueModifier(property) is not null)
        {
            return true;
        }

        var value = GetValue(property);
        return HasValueAboveInheritance(property) || HasLocalExpression(property) || TryGetDefaultStyleValue(property, out _) ||
            HasLayerValue(_inheritedValues, property) || HasCurrentAssignmentModifier(property, value);
    }

    /// <summary>Writes raw values and their style provenance without an application callback between them.</summary>
    /// <param name="layer">The raw layer.</param>
    /// <param name="property">The accepted identity.</param>
    /// <param name="value">The accepted value.</param>
    /// <param name="priority">The raw layer priority.</param>
    /// <param name="source">The style producer when this is the style layer.</param>
    private static void StoreLayerValue(
        ref Dictionary<DependencyProperty, object?>? layer,
        DependencyProperty property,
        object? value,
        ExpressionValuePriority priority,
        BaseValueSourceInternal source)
    {
        if (priority == ExpressionValuePriority.Template && layer is TemplateValueStorage template)
        {
            _ = template.Expressions.Remove(property);
        }

        if (priority != ExpressionValuePriority.Style || (source == BaseValueSourceInternal.Style && layer is not StyleValueStorage))
        {
            (layer ??= [])[property] = value;
            return;
        }

        var storage = layer as StyleValueStorage ?? new StyleValueStorage(layer);
        storage[property] = value;
        if (source == BaseValueSourceInternal.Style)
        {
            _ = storage.Sources.Remove(property);
        }
        else
        {
            storage.Sources[property] = source;
        }

        layer = storage;
    }

    /// <summary>Removes the raw source and its provenance before removal callbacks can run.</summary>
    /// <param name="layer">The actual layer.</param>
    /// <param name="property">The removed identity.</param>
    /// <returns>Whether an actual raw assignment was removed.</returns>
    private static bool RemoveStoredLayerValue(Dictionary<DependencyProperty, object?>? layer, DependencyProperty property)
    {
        if (layer?.Remove(property) != true)
        {
            return false;
        }

        _ = (layer as StyleValueStorage)?.Sources.Remove(property);
        _ = (layer as TemplateValueStorage)?.Expressions.Remove(property);
        return true;
    }

    /// <summary>Reads the source and modifiers of a property governed by the precedence store.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="modifiers">The accepted owner modifiers.</param>
    /// <returns>The source of the effective value.</returns>
    private BaseValueSourceInternal ReadOrdinaryValueSource(
        DependencyProperty property,
        out (bool IsExpression, bool IsAnimated, bool IsCoerced, bool IsCurrent) modifiers)
    {
        if (TryReadInheritedParentSource(property, out var inheritedSource))
        {
            modifiers = default;
            return inheritedSource;
        }

        if (TryReadAcceptedValueSource(property, out var source, out modifiers))
        {
            return source;
        }

        if (_frozenDefaultSources?.Contains(property) == true)
        {
            return BaseValueSourceInternal.Default;
        }

        if (HasUnclassifiedStoredValue(property))
        {
            return BaseValueSourceInternal.Unknown;
        }

        return property.GetMetadata(GetType()).IsInherited && ValueSourceInheritanceParent is { } parent && CanInheritFromParent(property, parent)
            ? parent.ReadInheritanceContribution(property) switch
            {
                InheritanceContribution.Present => BaseValueSourceInternal.Inherited,
                InheritanceContribution.Absent => BaseValueSourceInternal.Default,
                _ => BaseValueSourceInternal.Unknown,
            }
            : BaseValueSourceInternal.Default;
    }

    /// <summary>Stores a template expression's scalar and producer tag at the same raw acceptance boundary.</summary>
    /// <param name="property">The actual template property.</param>
    /// <param name="value">The accepted raw expression base.</param>
    private void StoreTemplateExpressionValue(DependencyProperty property, object? value)
    {
        var storage = _templateValues as TemplateValueStorage ?? new TemplateValueStorage(_templateValues);
        storage[property] = value;
        _ = storage.Expressions.Add(property);
        _templateValues = storage;
    }

    /// <summary>Resolves the highest priority property assignment.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="phase">The exact accepting attempt, or no capture for ordinary reads.</param>
    /// <returns>The effective value.</returns>
    private object? ResolveValue(DependencyProperty property, ValuePublicationPhase? phase = null)
    {
        using var resolution = new SourceResolutionScope(phase);
        if (TryGetLocalBaseValue(property, out var value, out var expression))
        {
            StageResolvedValueSource(property, BaseValueSourceInternal.Local, expression);
            return CaptureResolvedBase(value, phase);
        }

        return ResolveValueBelowLocal(property, phase);
    }

    /// <summary>Resolves the fallback while an unresolved local expression retains its slot.</summary>
    /// <param name="property">The requested property.</param>
    /// <param name="phase">The exact accepting attempt, or no capture for ordinary reads.</param>
    /// <returns>The highest available lower precedence value.</returns>
    private object? ResolveValueBelowLocal(DependencyProperty property, ValuePublicationPhase? phase = null)
    {
        using var resolution = new SourceResolutionScope(phase);
        if (TryGetLayerValue(_parentTemplateTriggerValues, property, out var value))
        {
            StageResolvedValueSource(property, BaseValueSourceInternal.ParentTemplateTrigger);
        }
        else if (TryGetLayerValue(_templateValues, property, out value))
        {
            StageResolvedValueSource(property, BaseValueSourceInternal.ParentTemplate, _templateValues is TemplateValueStorage template && template.Expressions.Contains(property));
        }
        else if (TryGetLayerValue(_styleTriggerValues, property, out value))
        {
            StageResolvedValueSource(property, BaseValueSourceInternal.StyleTrigger);
        }
        else if (TryGetLayerValue(_templateTriggerValues, property, out value))
        {
            StageResolvedValueSource(property, BaseValueSourceInternal.TemplateTrigger);
        }
        else if (TryGetLayerValue(_styleValues, property, out value))
        {
            StageResolvedValueSource(property, ReadStoredStyleValueSource(property));
        }
        else if (TryGetDefaultStyleValue(property, out value))
        {
            StageResolvedValueSource(property, BaseValueSourceInternal.ThemeStyle);
        }
        else if (TryResolveIndirectInheritedValue(property, out value))
        {
            return CaptureResolvedBase(value, phase);
        }
        else if (TryGetLayerValue(_inheritedValues, property, out value))
        {
            value = ResolveImportedInheritedValue(property, value);
            StageResolvedValueSource(property, ReadInheritedLayerSource(property));
        }
        else
        {
            return CaptureResolvedBase(ResolveFallbackValue(property), phase);
        }

        return CaptureResolvedBase(value, phase);
    }

    /// <summary>Certifies the inherited reconciliation path without repeating its fallback provider.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="phase">The exact accepting attempt.</param>
    /// <returns>The actual ancestor or fallback value.</returns>
    private object? ResolveUnmaskedInheritedSource(DependencyProperty property, ValuePublicationPhase phase)
    {
        using var resolution = new SourceResolutionScope(phase);
        if (!TryGetLayerValue(_inheritedValues, property, out var value))
        {
            return ResolveFallbackValue(property);
        }

        value = ResolveImportedInheritedValue(property, value);
        StageResolvedValueSource(property, ReadInheritedLayerSource(property));
        return value;
    }

    /// <summary>Reads only the source accepted by Core, excluding a newer raw pending expression admission.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The previous accepted base source or structural default.</returns>
    private BaseValueSourceInternal ReadStoredBaseValueSource(DependencyProperty property)
    {
        if (_localValues is CurrentValueStorage storage && storage.TryReadAcceptedSource(property, out var source))
        {
            return source.Source;
        }

        return HasUnclassifiedStoredValue(property) ? BaseValueSourceInternal.Unknown : BaseValueSourceInternal.Default;
    }

    /// <summary>Certifies an accepted deferred modifier's actual selected base without reading its projection.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="origin">The raw producer selected by the guarded request admission.</param>
    /// <returns>The selected scalar certificate, or unavailable for an uncertified fallback.</returns>
    private ValueSourceIdentity? ReadDeferredValueSource(DependencyProperty property, CurrentValueOrigin origin)
    {
        var source = origin switch
        {
            CurrentValueOrigin.Local => new ValueSourceIdentity(BaseValueSourceInternal.Local, HasLocalExpression(property)),
            CurrentValueOrigin.ParentTemplateTrigger => new(BaseValueSourceInternal.ParentTemplateTrigger, false),
            CurrentValueOrigin.Template => new(BaseValueSourceInternal.ParentTemplate, _templateValues is TemplateValueStorage template && template.Expressions.Contains(property)),
            CurrentValueOrigin.StyleTrigger => new(BaseValueSourceInternal.StyleTrigger, false),
            CurrentValueOrigin.TemplateTrigger => new(BaseValueSourceInternal.TemplateTrigger, false),
            CurrentValueOrigin.Style => new(ReadStoredStyleValueSource(property), false),
            CurrentValueOrigin.DefaultStyle => new(BaseValueSourceInternal.ThemeStyle, false),
            CurrentValueOrigin.Inherited => new(BaseValueSourceInternal.Inherited, false),
            _ => new(ReadValueSource(property, out _), false),
        };

        // A stale certificate from a removed higher raw layer cannot identify a fallback.
        return source.Source == BaseValueSourceInternal.Unknown ||
            (origin == CurrentValueOrigin.Fallback && source.Source is not (BaseValueSourceInternal.Default or BaseValueSourceInternal.Inherited))
            ? null
            : source;
    }

    /// <summary>Checks actual storage without entering a frozen object's owner-thread Core store.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>Whether an effective value exists without a usable producer certificate.</returns>
    private bool HasUnclassifiedStoredValue(DependencyProperty property) =>
        Volatile.Read(ref _frozenValues) is { } frozen ? frozen.ContainsKey(property) : HasStoredValue(property);

    /// <summary>Propagates an accepted equal-value source transition without invoking value-change metadata callbacks.</summary>
    /// <param name="change">The accepted property and preserved value identities.</param>
    /// <param name="publication">The exact accepting authority.</param>
    private void NotifyUnchangedSource(DependencyPropertyChangedEventArgs change, in ValuePublication publication)
    {
        // EffectiveCommit.Compare already synchronized the accepted child, even for equal values.
        // A second virtual GetValue can refresh a stale style and invalidate this source transition.
        if (publication.Phase?.InheritedSourceChanged != true || !CanPublishValue(change.Property, publication))
        {
            return;
        }

        OnPropertyChanged(change.AsSourceChange());
    }

    /// <summary>Reads the layers above a pending template expression without invoking application code.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The higher-priority value.</param>
    /// <returns>Whether a higher-priority layer currently contributes.</returns>
    private bool TryGetTemplateHigherValue(DependencyProperty property, out object? value) =>
        TryGetTemplateHigherValue(property, out value, out _);

    /// <summary>Captures a template mask's source alongside its actual resolved value.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The selected higher value.</param>
    /// <param name="source">The producer selected by this exact lookup.</param>
    /// <returns>Whether a higher value masks the template expression.</returns>
    private bool TryGetTemplateHigherValue(DependencyProperty property, out object? value, out ValueSourceIdentity? source)
    {
        if (TryGetLocalBaseValue(property, out value, out var expression))
        {
            source = new(BaseValueSourceInternal.Local, expression);
            return true;
        }

        if (TryGetLayerValue(_parentTemplateTriggerValues, property, out value))
        {
            source = new(BaseValueSourceInternal.ParentTemplateTrigger, false);
            return true;
        }

        source = null;
        return false;
    }

    /// <summary>Resolves the current higher-priority mask over a pending template value.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The pending expression value.</param>
    /// <param name="template">Whether the expression occupies the template layer.</param>
    /// <param name="expression">The source defining unresolved result semantics.</param>
    /// <param name="source">The producer actually selected by this candidate lookup.</param>
    /// <returns>The candidate effective base value.</returns>
    private object? ResolveExpressionCandidate(DependencyProperty property, object? value, bool template, Expression expression, out ValueSourceIdentity? source)
    {
        if (template && TryGetTemplateHigherValue(property, out var higher, out source))
        {
            return higher;
        }

        source = new(template ? BaseValueSourceInternal.ParentTemplate : BaseValueSourceInternal.Local, true);
        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            if (expression.UnsetUsesDefault)
            {
                return property.GetMetadata(GetType()).ResolveDefault(this, property);
            }

            source = null;
            return ResolveValueBelowLocal(property);
        }

        return value;
    }

    /// <summary>Stores source identity independently of values, expressions, and runtime source authority.</summary>
    /// <param name="Source">The selected base producer.</param>
    /// <param name="IsExpression">Whether the selected base belongs to an expression.</param>
    private readonly record struct ValueSourceIdentity(BaseValueSourceInternal Source, bool IsExpression);

    /// <summary>Prevents nested reads from staging provenance into a different lexical resolution.</summary>
    private readonly struct SourceResolutionScope : IDisposable
    {
        /// <summary>The immediately enclosing explicit resolution.</summary>
        private readonly ValuePublicationPhase? _previous;

        /// <summary>Initializes a new instance of the <see cref="SourceResolutionScope"/> struct.</summary>
        /// <param name="phase">The exact target phase, or null for an uncaptured read.</param>
        internal SourceResolutionScope(ValuePublicationPhase? phase)
        {
            _previous = _activeSourceResolution;
            _activeSourceResolution = phase;
        }

        /// <inheritdoc/>
        public void Dispose() => _activeSourceResolution = _previous;
    }

    /// <summary>Promotes only template layers that require a scalar expression producer tag.</summary>
    private sealed class TemplateValueStorage : Dictionary<DependencyProperty, object?>
    {
        /// <summary>Initializes a new instance of the <see cref="TemplateValueStorage"/> class.</summary>
        /// <param name="previous">The raw template values already present.</param>
        internal TemplateValueStorage(Dictionary<DependencyProperty, object?>? previous)
        {
            if (previous is null)
            {
                return;
            }

            foreach (var pair in previous)
            {
                Add(pair.Key, pair.Value);
            }
        }

        /// <summary>Gets the raw slots whose actual producer was a template expression.</summary>
        internal HashSet<DependencyProperty> Expressions { get; } = [];
    }

    /// <summary>Promotes only style layers that need producer identity beyond ordinary application setters.</summary>
    private sealed class StyleValueStorage : Dictionary<DependencyProperty, object?>
    {
        /// <summary>Initializes a new instance of the <see cref="StyleValueStorage"/> class.</summary>
        /// <param name="previous">The previous raw layer, if already allocated.</param>
        internal StyleValueStorage(Dictionary<DependencyProperty, object?>? previous)
        {
            if (previous is null)
            {
                return;
            }

            foreach (var pair in previous)
            {
                Add(pair.Key, pair.Value);
            }
        }

        /// <summary>Gets nonordinary producer identities independently of style value equality.</summary>
        internal Dictionary<DependencyProperty, BaseValueSourceInternal> Sources { get; } = [];
    }
}

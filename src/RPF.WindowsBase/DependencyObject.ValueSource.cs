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

        _ = storage.AcceptedEntries.TryGetValue(property, out var entry);
        var hasIdentity = storage.TryReadAcceptedSource(property, out var identity);
        if (entry is { IsPendingDefault: true, Origin: CurrentValueOrigin.Local })
        {
            identity = new(BaseValueSourceInternal.Local, entry.RawExpression is not null);
        }
        else if (!hasIdentity && entry is { Origin: CurrentValueOrigin.Local })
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
        SetLayerValue(ref _styleValues, property, value, ExpressionValuePriority.Style, styleSource: source);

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
            return value;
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
        else if (TryGetLayerValue(_inheritedValues, property, out value))
        {
            StageResolvedValueSource(property, BaseValueSourceInternal.Inherited);
        }
        else
        {
            return ResolveFallbackValue(property);
        }

        return value;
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

        StageResolvedValueSource(property, BaseValueSourceInternal.Inherited);
        return value;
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

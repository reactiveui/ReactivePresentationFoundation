// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Exposes source identity to framework consumers without comparing only effective values.</summary>
public partial class DependencyObject
{
    /// <summary>Reads modifiers only when an accepted entry or completed expression publication certifies a local base source.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="modifiers">The accepted expression, animation, coercion, and current flags.</param>
    /// <returns>Whether accepted local ownership is available, independently of unresolved raw layers.</returns>
    /// <remarks>This does not resolve absent entries or classify lower sources. Inspection never evaluates the local expression.</remarks>
    internal bool TryReadAcceptedLocalValueSource(
        DependencyProperty property,
        out (bool IsExpression, bool IsAnimated, bool IsCoerced, bool IsCurrent) modifiers)
    {
        VerifyAccess();
        if (Volatile.Read(ref _localValues) is not CurrentValueStorage storage)
        {
            modifiers = default;
            return false;
        }

        var hasEntry = storage.AcceptedEntries.TryGetValue(property, out var entry);
        if (hasEntry ? entry!.Origin != CurrentValueOrigin.Local : !storage.HasAcceptedLocalExpression(property))
        {
            modifiers = default;
            return false;
        }

        var current = ReadSnapshotCurrentValueModifier(property, storage);
        modifiers = (
            !hasEntry || entry!.RawExpression is not null,
            TryReadAnimationOutput(property, out _),
            current is not null || storage.HasMetadataCoercion(property),
            current is { Coerced: null });
        return true;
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
        return true;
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

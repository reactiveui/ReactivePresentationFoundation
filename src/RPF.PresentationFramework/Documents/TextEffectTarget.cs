// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Associates a resolved text effect with the element receiving it.</summary>
#nullable disable annotations
public class TextEffectTarget
{
    /// <summary>Initializes a new instance of the <see cref="TextEffectTarget"/> class.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="effect">The resolved effect.</param>
    internal TextEffectTarget(DependencyObject element, TextEffect effect)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(effect);
        Element = element;
        TextEffect = effect;
    }

    /// <summary>Gets the target element.</summary>
    public DependencyObject Element { get; }

    /// <summary>Gets the resolved effect.</summary>
    public TextEffect TextEffect { get; }

    /// <summary>Gets whether the current collection contains this effect instance.</summary>
    public bool IsEnabled => Element.GetValue(TextElement.TextEffectsProperty) is TextEffectCollection effects && ContainsEffect(effects);

    /// <summary>Adds this effect instance to the current collection unless already present.</summary>
    public void Enable()
#nullable enable annotations
    {
        var effects = (TextEffectCollection?)Element.GetValue(TextElement.TextEffectsProperty);
        if (effects is null)
        {
            effects = new();
            Element.SetValue(TextElement.TextEffectsProperty, effects);
        }

        for (var index = 0; index < effects.Count; index++)
        {
            if (ReferenceEquals(effects[index], TextEffect))
            {
                return;
            }
        }

        effects.Add(TextEffect);
    }
#nullable disable annotations

    /// <summary>Removes the first occurrence of this effect instance from the current collection.</summary>
    public void Disable()
    {
        if (Element.GetValue(TextElement.TextEffectsProperty) is not TextEffectCollection effects)
        {
            return;
        }

        for (var index = 0; index < effects.Count; index++)
        {
            if (ReferenceEquals(effects[index], TextEffect))
            {
                effects.RemoveAt(index);
                return;
            }
        }
    }

    /// <summary>Checks collection membership by effect identity.</summary>
    /// <param name="effects">The collection.</param>
    /// <returns>Whether this effect occurs in the collection.</returns>
    private bool ContainsEffect(TextEffectCollection effects)
    {
        for (var index = 0; index < effects.Count; index++)
        {
            if (ReferenceEquals(effects[index], TextEffect))
            {
                return true;
            }
        }

        return false;
    }
}

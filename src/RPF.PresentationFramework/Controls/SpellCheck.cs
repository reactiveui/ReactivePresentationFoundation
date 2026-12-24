// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Collections;
using System.Globalization;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Provides real-time spell checking functionality for text editing controls such as <see cref="TextBox"/> and <see cref="RichTextBox"/>.</summary>
/// <remarks>
/// RPF checks spelling with a managed engine that reads Hunspell dictionaries (see docs/documents/spell-check.md). A language that has no dictionary is not
/// checked, as in WPF for a language that has no speller.
/// </remarks>
public sealed class SpellCheck
{
    /// <summary>Identifies the IsEnabled attached property.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        nameof(IsEnabled),
        typeof(bool),
        typeof(SpellCheck),
        new FrameworkPropertyMetadata(false, OnIsEnabledChanged));

    /// <summary>Identifies the SpellingReform attached property.</summary>
    public static readonly DependencyProperty SpellingReformProperty = DependencyProperty.RegisterAttached(
        nameof(SpellingReform),
        typeof(SpellingReform),
        typeof(SpellCheck),
        new FrameworkPropertyMetadata(
            CultureInfo.CurrentCulture.TwoLetterISOLanguageName == GermanLanguageCode ? SpellingReform.Postreform : SpellingReform.PreAndPostreform,
            OnSpellingReformChanged));

    /// <summary>Identifies the CustomDictionaries attached property.</summary>
    public static readonly DependencyProperty CustomDictionariesProperty;

    /// <summary>The ISO language code that defaults to the postreform rules.</summary>
    private const string GermanLanguageCode = "de";

    /// <summary>Holds the key of the read-only CustomDictionaries property.</summary>
    private static readonly DependencyPropertyKey CustomDictionariesPropertyKey;

    /// <summary>Holds the owner that the instance members read from.</summary>
    private readonly TextBoxBase _owner;

    /// <summary>Initializes static members of the <see cref="SpellCheck"/> class.</summary>
    static SpellCheck()
    {
        CustomDictionariesPropertyKey = DependencyProperty.RegisterAttachedReadOnly(nameof(CustomDictionaries), typeof(IList), typeof(SpellCheck), new(null));
        CustomDictionariesProperty = CustomDictionariesPropertyKey.DependencyProperty;
    }

    /// <summary>Initializes a new instance of the <see cref="SpellCheck"/> class.</summary>
    /// <param name="owner">The text editing control the settings belong to.</param>
    internal SpellCheck(TextBoxBase owner) => _owner = owner;

    /// <summary>Gets or sets whether spell checking is enabled on the associated control.</summary>
    public bool IsEnabled
    {
        get => GetIsEnabled(_owner);
        set => SetIsEnabled(_owner, value);
    }

    /// <summary>Gets or sets the spelling reform mode of the associated control.</summary>
    public SpellingReform SpellingReform
    {
        get => (SpellingReform)_owner.GetValue(SpellingReformProperty)!;
        set => SetSpellingReform(_owner, value);
    }

    /// <summary>Gets the collection of custom dictionary locations of the associated control.</summary>
    public IList CustomDictionaries => GetCustomDictionaries(_owner);

    /// <summary>Enables or disables spell checking within a text editing control.</summary>
    /// <param name="textBoxBase">The control to change.</param>
    /// <param name="value">True to enable spell checking.</param>
    public static void SetIsEnabled(TextBoxBase textBoxBase, bool value)
    {
        ArgumentNullException.ThrowIfNull(textBoxBase);
        textBoxBase.SetValue(IsEnabledProperty, value);
    }

    /// <summary>Gets whether spell checking is enabled within a text editing control.</summary>
    /// <param name="textBoxBase">The control to query.</param>
    /// <returns>True when spell checking is enabled.</returns>
    public static bool GetIsEnabled(TextBoxBase textBoxBase)
    {
        ArgumentNullException.ThrowIfNull(textBoxBase);
        return (bool)textBoxBase.GetValue(IsEnabledProperty)!;
    }

    /// <summary>Sets the spelling reform mode of a text editing control.</summary>
    /// <param name="textBoxBase">The control to change.</param>
    /// <param name="value">The spelling reform mode.</param>
    public static void SetSpellingReform(TextBoxBase textBoxBase, SpellingReform value)
    {
        ArgumentNullException.ThrowIfNull(textBoxBase);
        textBoxBase.SetValue(SpellingReformProperty, value);
    }

    /// <summary>Gets the spelling reform mode of a text editing control.</summary>
    /// <param name="textBoxBase">The control to query.</param>
    /// <returns>The spelling reform mode.</returns>
    public static SpellingReform GetSpellingReform(TextBoxBase textBoxBase)
    {
        ArgumentNullException.ThrowIfNull(textBoxBase);
        return (SpellingReform)textBoxBase.GetValue(SpellingReformProperty)!;
    }

    /// <summary>Gets the collection of custom dictionary locations of a text editing control.</summary>
    /// <param name="textBoxBase">The control to query.</param>
    /// <returns>A collection of <see cref="Uri"/> values; the collection is created on first use.</returns>
    public static IList GetCustomDictionaries(TextBoxBase textBoxBase)
    {
        ArgumentNullException.ThrowIfNull(textBoxBase);
        if (textBoxBase.GetValue(CustomDictionariesProperty) is IList existing)
        {
            return existing;
        }

        var created = new CustomDictionarySources(textBoxBase);
        textBoxBase.SetValue(CustomDictionariesPropertyKey, created);
        return created;
    }

    /// <summary>Starts or stops the spell checking of a control when its <see cref="IsEnabledProperty"/> changes.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The property change.</param>
    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBoxBase textBoxBase)
        {
            return;
        }

        textBoxBase.SetSpellCheckEnabled((bool)e.NewValue!);
    }

    /// <summary>Tells the spell checking of a control that its <see cref="SpellingReformProperty"/> changed.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The property change.</param>
    private static void OnSpellingReformChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBoxBase textBoxBase)
        {
            return;
        }

        textBoxBase.SetSpellCheckReform((SpellingReform)e.NewValue!);
    }
}

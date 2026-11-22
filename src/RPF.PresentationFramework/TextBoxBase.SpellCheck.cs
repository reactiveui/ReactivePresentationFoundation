// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using RPF.Presentation.Spelling;

namespace System.Windows.Controls.Primitives;

/// <summary>Spell checking of the text editing controls: the session that tracks the errors, and what the controls give it to check.</summary>
public abstract partial class TextBoxBase
{
    /// <summary>The longest selection that still reports the spelling error at its start, as in WPF.</summary>
    private const int MaxSelectionLengthForSpelling = 256;

    /// <summary>The session that tracks the misspelled words while spell checking is enabled, or null.</summary>
    private SpellCheckSession? _spellSession;

    /// <summary>Gets the session that tracks the misspelled words, or null while spell checking is disabled.</summary>
    internal SpellCheckSession? SpellSession => _spellSession;

    /// <summary>Gets the text that is checked, with the offsets that the controls report errors in.</summary>
    internal virtual string SpellText => string.Empty;

    /// <summary>Gets the language of the text where no run says otherwise.</summary>
    internal virtual string SpellDefaultLanguage => Language.IetfLanguageTag;

    /// <summary>Gets the start and the length of the selection.</summary>
    internal virtual (int Start, int Length) SpellSelection => (0, 0);

    /// <summary>Registers the handlers of the commands that correct and ignore a spelling error.</summary>
    internal static void RegisterSpellingCommands()
    {
        CommandManager.RegisterClassCommandBinding(typeof(TextBoxBase), new(EditingCommands.CorrectSpellingError, OnCorrectSpellingError, OnQuerySpellingError));
        CommandManager.RegisterClassCommandBinding(typeof(TextBoxBase), new(EditingCommands.IgnoreSpellingError, OnIgnoreSpellingError, OnQuerySpellingError));
    }

    /// <summary>Appends the words of a language that the control checks to a list.</summary>
    /// <param name="runs">The list. A control with a single language adds one run for the whole text.</param>
    /// <param name="textLength">The length of the text.</param>
    internal virtual void FillSpellLanguageRuns(List<SpellLanguageRun> runs, int textLength) => runs.Add(new(0, textLength, SpellDefaultLanguage));

    /// <summary>Replaces a part of the text as one edit that can be undone.</summary>
    /// <param name="start">The UTF-16 offset of the first replaced character.</param>
    /// <param name="length">The number of replaced UTF-16 units.</param>
    /// <param name="replacement">The new text.</param>
    internal virtual void ReplaceSpellText(int start, int length, string replacement)
    {
    }

    /// <summary>Draws the text again after the errors changed.</summary>
    internal virtual void RefreshSpellDecorations() => InvalidateVisual();

    /// <summary>Starts or stops the spell checking.</summary>
    /// <param name="enabled">Whether spell checking is enabled.</param>
    internal void SetSpellCheckEnabled(bool enabled)
    {
        if (enabled == (_spellSession is not null))
        {
            return;
        }

        if (!enabled)
        {
            _spellSession!.Close();
            _spellSession = null;
            RefreshSpellDecorations();
            return;
        }

        _spellSession = new(this);
        _spellSession.SetReform(SpellCheck.GetSpellingReform(this));
        _spellSession.NotifyTextChanged();
    }

    /// <summary>Passes a change of the spelling reform on to the session.</summary>
    /// <param name="reform">The new reform.</param>
    internal void SetSpellCheckReform(SpellingReform reform)
    {
        _spellSession?.SetReform(reform);
        RefreshSpellDecorations();
    }

    /// <summary>Tells the session that the list of custom dictionaries changed.</summary>
    internal void NotifySpellDictionariesChanged() => _spellSession?.NotifyDictionariesChanged();

    /// <summary>Tells the session that a property that can change the errors changed.</summary>
    /// <param name="property">The property.</param>
    internal void NotifySpellProperty(DependencyProperty property)
    {
        if (property != LanguageProperty)
        {
            return;
        }

        _spellSession?.NotifyContextChanged();
    }

    /// <summary>Finds the spelling error at the start of the selection, as the context menu and the spelling commands define it.</summary>
    /// <returns>The error, or null when the selection start is not in a misspelled word or the selection is large.</returns>
    internal SpellingError? GetSpellingErrorAtSelection()
    {
        if (_spellSession is not { } session)
        {
            return null;
        }

        var (start, length) = SpellSelection;
        var text = SpellText;
        if (length >= MaxSelectionLengthForSpelling || text.AsSpan(start, length).ContainsAny('\r', '\n'))
        {
            return null;
        }

        var offset = start;
        if (length > 0)
        {
            while (offset < start + length && char.IsWhiteSpace(text[offset]))
            {
                offset++;
            }
        }

        var span = FindErrorNear(session, text, offset, length == 0);
        return span is { } found ? new SpellingError(this, session, found) : null;
    }

    /// <summary>Finds the error at a position: the character behind it, or the character before it when that one is white space or missing.</summary>
    /// <param name="session">The session.</param>
    /// <param name="text">The text.</param>
    /// <param name="offset">The position.</param>
    /// <param name="tryBackward">Whether the character before the position may be used.</param>
    /// <returns>The error, or null.</returns>
    private static SpellingErrorSpan? FindErrorNear(SpellCheckSession session, string text, int offset, bool tryBackward)
    {
        if (offset < text.Length && !char.IsWhiteSpace(text[offset]))
        {
            return session.GetErrorAt(offset);
        }

        return tryBackward && offset > 0 && !char.IsWhiteSpace(text[offset - 1]) ? session.GetErrorAt(offset - 1) : null;
    }

    /// <summary>Corrects the error at the selection with the text of the command parameter.</summary>
    /// <param name="sender">The control.</param>
    /// <param name="e">The command data.</param>
    private static void OnCorrectSpellingError(object sender, ExecutedRoutedEventArgs e)
    {
        if (e.Parameter is string correctedText && ((TextBoxBase)sender).GetSpellingErrorAtSelection() is { } error)
        {
            error.Correct(correctedText);
        }

        e.Handled = true;
    }

    /// <summary>Ignores the error at the selection and every error with the same word.</summary>
    /// <param name="sender">The control.</param>
    /// <param name="e">The command data.</param>
    private static void OnIgnoreSpellingError(object sender, ExecutedRoutedEventArgs e)
    {
        ((TextBoxBase)sender).GetSpellingErrorAtSelection()?.IgnoreAll();
        e.Handled = true;
    }

    /// <summary>Reports that the spelling commands can run when the selection start is in a misspelled word.</summary>
    /// <param name="sender">The control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQuerySpellingError(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = ((TextBoxBase)sender).GetSpellingErrorAtSelection() is not null;
        e.Handled = true;
    }
}

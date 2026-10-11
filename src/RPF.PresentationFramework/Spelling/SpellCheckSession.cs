// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace RPF.Presentation.Spelling;

/// <summary>
/// Tracks the misspelled words of one text control while its spell checking is enabled. Edits mark the changed words as dirty and a background
/// operation of the dispatcher checks them; the members that report errors check what is still dirty first, so they always answer for the current text.
/// </summary>
internal sealed partial class SpellCheckSession
{
    /// <summary>The control whose text is checked.</summary>
    private readonly TextBoxBase _owner;

    /// <summary>The engine that checks the words.</summary>
    private readonly IConfigurableSpellingEngine _engine = CompositeSpellingEngine.Create(PresentationRuntime.SpellCheckBackendFactory?.Create());

    /// <summary>The misspelled words of the text, in order.</summary>
    private readonly List<SpellingErrorSpan> _errors = [];

    /// <summary>The text that the errors and the dirty range are for.</summary>
    private string _text = string.Empty;

    /// <summary>Whether the whole text has to be checked.</summary>
    private bool _allDirty = true;

    /// <summary>The start of the part of the text that has to be checked, when <see cref="_hasDirtyRange"/> is set.</summary>
    private int _dirtyStart;

    /// <summary>The end of the part of the text that has to be checked.</summary>
    private int _dirtyEnd;

    /// <summary>Whether a part of the text has to be checked.</summary>
    private bool _hasDirtyRange;

    /// <summary>Whether the custom dictionaries have to be read again.</summary>
    private bool _lexiconsStale = true;

    /// <summary>The version of the dictionary store the errors were found with.</summary>
    private long _storeVersion = -1;

    /// <summary>The operation that checks in the background, or null.</summary>
    private DispatcherOperation? _operation;

    /// <summary>Whether the session was closed.</summary>
    private bool _isClosed;

    /// <summary>Initializes a new instance of the <see cref="SpellCheckSession"/> class.</summary>
    /// <param name="owner">The control whose text is checked.</param>
    internal SpellCheckSession(TextBoxBase owner) => _owner = owner;

    /// <summary>Gets the errors that were found so far, without checking what is dirty.</summary>
    internal IReadOnlyList<SpellingErrorSpan> CurrentErrors => _errors;

    /// <summary>Gets a value indicating whether part of the text still has to be checked.</summary>
    internal bool IsDirty => _allDirty || _hasDirtyRange;

    /// <summary>Gets the text the errors are for.</summary>
    internal string Text => _text;

    /// <summary>Gets the engine.</summary>
    internal ISpellingEngine Engine => _engine;

    /// <summary>Stops checking: forgets the errors and the ignored words, and cancels the background operation.</summary>
    internal void Close()
    {
        _isClosed = true;
        _operation?.Abort();
        _operation = null;
        _errors.Clear();
        _engine.Release();
    }

    /// <summary>Takes note that the text changed, and has the changed words checked.</summary>
    internal void NotifyTextChanged()
    {
        if (_isClosed)
        {
            return;
        }

        if (!Synchronize())
        {
            _allDirty = true;
        }

        ScheduleCheck();
    }

    /// <summary>Takes note that something other than the text changed that can change the errors, such as a language.</summary>
    internal void NotifyContextChanged()
    {
        if (_isClosed)
        {
            return;
        }

        _allDirty = true;
        ScheduleCheck();
    }

    /// <summary>Takes note that the list of custom dictionaries changed.</summary>
    internal void NotifyDictionariesChanged()
    {
        _lexiconsStale = true;
        NotifyContextChanged();
    }

    /// <summary>Sets the reform whose spelling is checked.</summary>
    /// <param name="reform">The reform.</param>
    internal void SetReform(SpellingReform reform)
    {
        _engine.Reform = reform;
        NotifyContextChanged();
    }

    /// <summary>Checks everything that is dirty.</summary>
    internal void EnsureChecked()
    {
        if (_isClosed)
        {
            return;
        }

        _ = Synchronize();
        if (_storeVersion != SpellDictionaryStore.Version)
        {
            _storeVersion = SpellDictionaryStore.Version;
            _allDirty = true;
        }

        if (_lexiconsStale)
        {
            _engine.SetLexicons(CustomDictionaryLoader.Load(_owner));
            _lexiconsStale = false;
            _allDirty = true;
        }

        if (_allDirty)
        {
            _errors.Clear();
            _allDirty = false;
            _hasDirtyRange = false;
            CheckRange(0, _text.Length);
            return;
        }

        if (!_hasDirtyRange)
        {
            return;
        }

        _hasDirtyRange = false;
        CheckRange(_dirtyStart, Math.Min(_dirtyEnd, _text.Length));
    }

    /// <summary>Makes the session ignore a word in every language and drops the errors of the word.</summary>
    /// <param name="word">The word.</param>
    internal void IgnoreWord(string word)
    {
        EnsureChecked();
        _engine.IgnoreWord(word);
        for (var index = _errors.Count - 1; index >= 0; index--)
        {
            var error = _errors[index];
            if (string.Equals(_text.AsSpan(error.Start, error.Length).ToString(), word, StringComparison.OrdinalIgnoreCase))
            {
                _errors.RemoveAt(index);
            }
        }

        _owner.RefreshSpellDecorations();
    }

    /// <summary>Finds the language of the word at a position.</summary>
    /// <param name="offset">The offset of the first character of the word.</param>
    /// <returns>The IETF language tag.</returns>
    internal string LanguageAt(int offset)
    {
        var runs = new List<SpellLanguageRun>();
        _owner.FillSpellLanguageRuns(runs, _text.Length);
        return LanguageAt(runs, offset);
    }

    /// <summary>Finds the language of a position in a list of runs.</summary>
    /// <param name="runs">The runs, in order.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The IETF language tag.</returns>
    private string LanguageAt(List<SpellLanguageRun> runs, int offset)
    {
        foreach (var run in runs)
        {
            if (offset >= run.Start && offset < run.End)
            {
                return run.Language;
            }
        }

        return _owner.SpellDefaultLanguage;
    }

    /// <summary>Schedules the background check when none is pending.</summary>
    private void ScheduleCheck()
    {
        if (_operation is not null)
        {
            return;
        }

        _operation = _owner.Dispatcher.BeginInvoke(RunBackgroundCheck, DispatcherPriority.Background);
    }

    /// <summary>Checks what is dirty and has the control draw the result.</summary>
    private void RunBackgroundCheck()
    {
        _operation = null;
        if (_isClosed)
        {
            return;
        }

        EnsureChecked();
        _owner.RefreshSpellDecorations();
    }
}

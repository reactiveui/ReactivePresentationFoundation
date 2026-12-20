// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/MsSpellCheckLib/SpellChecker/SpellChecker.cs.
namespace RPF.Platform.Windows.Spelling;

/// <summary>
/// The speller of one language with the retries of WPF's <c>SpellChecker</c>: a check, a check with its suggestions, and <c>Ignore</c> are tried up to three times, and before each
/// further attempt the speller is created again through the service (which retries that in turn). A check that still fails reports no error and no suggestion. When the speller
/// cannot be created again, it is gone and the language is no longer checked by the service.
/// </summary>
internal sealed class WindowsSpeller : IDisposable
{
    /// <summary>The service that creates the speller.</summary>
    private readonly WindowsSpellingService _service;

    /// <summary>The IETF language tag of the speller.</summary>
    private readonly string _languageTag;

    /// <summary>The words the backend ignores, which a speller created again has to ignore too.</summary>
    private readonly List<string> _ignored;

    /// <summary>The suggestions of one error, read before they are merged.</summary>
    private readonly List<string> _errorSuggestions = [];

    /// <summary>The speller of the service, or null when it is gone.</summary>
    private IWindowsSpellChecker? _checker;

    /// <summary>Initializes a new instance of the <see cref="WindowsSpeller"/> class.</summary>
    /// <param name="service">The service that creates the speller again after a failure.</param>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <param name="checker">The speller; the instance disposes it.</param>
    /// <param name="ignored">The words the backend ignores; the list is read when the speller is created again.</param>
    internal WindowsSpeller(WindowsSpellingService service, string languageTag, IWindowsSpellChecker checker, List<string> ignored)
    {
        _service = service;
        _languageTag = languageTag;
        _checker = checker;
        _ignored = ignored;
    }

    /// <summary>Gets a value indicating whether the speller exists; it is gone when it could not be created again after a failure.</summary>
    internal bool IsAlive => _checker is not null;

    /// <inheritdoc/>
    public void Dispose()
    {
        _checker?.Dispose();
        _checker = null;
    }

    /// <summary>Checks a text and collects its errors (<c>ComprehensiveCheck</c>).</summary>
    /// <param name="text">The text.</param>
    /// <param name="errors">The list that receives the errors; it is cleared first.</param>
    /// <returns>Whether the check succeeded; the list is empty when it did not.</returns>
    internal bool ComprehensiveCheck(string text, List<WindowsSpellingError> errors)
    {
        for (var attempt = 1; attempt <= WindowsSpellingRetry.Attempts; attempt++)
        {
            errors.Clear();
            if (_checker is null)
            {
                return false;
            }

            var result = _checker.ComprehensiveCheck(text, errors);
            if (result >= 0)
            {
                return true;
            }

            if (!CanRetry(result, attempt))
            {
                errors.Clear();
                break;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks a text and collects the suggestions of its errors: the suggestions of the service for an error that asks for them and the replacement of an automatic correction,
    /// without repeats. As in WPF, a failure while the suggestions are read retries the whole check.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="errors">The list that receives the errors; it is cleared first.</param>
    /// <param name="suggestions">The list that receives the suggestions; it is cleared first.</param>
    /// <returns>Whether the check succeeded; both lists are empty when it did not.</returns>
    internal bool CheckWithSuggestions(string text, List<WindowsSpellingError> errors, List<string> suggestions)
    {
        for (var attempt = 1; attempt <= WindowsSpellingRetry.Attempts; attempt++)
        {
            errors.Clear();
            suggestions.Clear();
            if (_checker is null)
            {
                return false;
            }

            var result = _checker.ComprehensiveCheck(text, errors);
            if (result >= 0)
            {
                result = AddSuggestions(_checker, text, errors, suggestions);
            }

            if (result >= 0)
            {
                return true;
            }

            if (!CanRetry(result, attempt))
            {
                errors.Clear();
                suggestions.Clear();
                break;
            }
        }

        return false;
    }

    /// <summary>Makes the speller accept a word.</summary>
    /// <param name="word">The word.</param>
    internal void Ignore(string word)
    {
        for (var attempt = 1; attempt <= WindowsSpellingRetry.Attempts; attempt++)
        {
            if (_checker is null)
            {
                return;
            }

            var result = _checker.Ignore(word);
            if (result >= 0 || !CanRetry(result, attempt))
            {
                return;
            }
        }
    }

    /// <summary>Adds the suggestions that a list does not hold yet.</summary>
    /// <param name="target">The list.</param>
    /// <param name="suggestions">The suggestions.</param>
    private static void AddDistinct(List<string> target, List<string> suggestions)
    {
        for (var index = 0; index < suggestions.Count; index++)
        {
            if (!target.Contains(suggestions[index]))
            {
                target.Add(suggestions[index]);
            }
        }
    }

    /// <summary>Reads the suggestions of the errors of a text.</summary>
    /// <param name="checker">The speller.</param>
    /// <param name="text">The text.</param>
    /// <param name="errors">The errors of the text.</param>
    /// <param name="suggestions">The list that receives the suggestions.</param>
    /// <returns>The <c>HRESULT</c> of the first failing <c>Suggest</c>, or 0.</returns>
    private int AddSuggestions(IWindowsSpellChecker checker, string text, List<WindowsSpellingError> errors, List<string> suggestions)
    {
        for (var index = 0; index < errors.Count; index++)
        {
            var error = errors[index];
            if (error.Action == WindowsSpellingErrorAction.GetSuggestions)
            {
                _errorSuggestions.Clear();
                var result = checker.Suggest(text, _errorSuggestions);
                if (result < 0)
                {
                    return result;
                }

                AddDistinct(suggestions, _errorSuggestions);
            }
            else if (error.Action == WindowsSpellingErrorAction.Replace && error.Replacement.Length > 0 && !suggestions.Contains(error.Replacement))
            {
                suggestions.Add(error.Replacement);
            }
        }

        return 0;
    }

    /// <summary>Decides whether a failed attempt is followed by another, and creates the speller again for it (<c>SpellChecker.Init</c>).</summary>
    /// <param name="result">The <c>HRESULT</c> of the failed attempt.</param>
    /// <param name="attempt">The number of the failed attempt, from 1.</param>
    /// <returns>Whether the failure is transient, an attempt is left and the speller was created again.</returns>
    private bool CanRetry(int result, int attempt) => WindowsSpellingRetry.IsTransient(result) && attempt < WindowsSpellingRetry.Attempts && Recreate();

    /// <summary>Replaces the speller by a new one of the service; the words that are ignored are passed to the new one.</summary>
    /// <returns>Whether a new speller was created; when none was, the speller is gone.</returns>
    private bool Recreate()
    {
        var replacement = _service.CreateSpellChecker(_languageTag, true);
        _checker?.Dispose();
        _checker = replacement;
        if (replacement is null)
        {
            return false;
        }

        for (var index = 0; index < _ignored.Count; index++)
        {
            _ = replacement.Ignore(_ignored[index]);
        }

        return true;
    }
}

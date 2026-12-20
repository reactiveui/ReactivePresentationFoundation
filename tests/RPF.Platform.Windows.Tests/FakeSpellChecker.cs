// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Spelling;

namespace RPF.Platform.Windows.Tests;

/// <summary>A fake speller of the Windows spell checking service that answers from the tables of its service and fails when the service says so.</summary>
internal sealed class FakeSpellChecker : IWindowsSpellChecker
{
    /// <summary>The service that created the speller.</summary>
    private readonly FakeSpellCheckerFactory _factory;

    /// <summary>Initializes a new instance of the <see cref="FakeSpellChecker"/> class.</summary>
    /// <param name="factory">The service that created the speller.</param>
    internal FakeSpellChecker(FakeSpellCheckerFactory factory) => _factory = factory;

    /// <summary>Gets the errors by word, shared by every speller of the service.</summary>
    internal Dictionary<string, WindowsSpellingError[]> Errors => _factory.Errors;

    /// <summary>Gets the suggestions by word, shared by every speller of the service.</summary>
    internal Dictionary<string, string[]> Suggestions => _factory.Suggestions;

    /// <summary>Gets the words that were ignored.</summary>
    internal List<string> Ignored { get; } = [];

    /// <summary>Gets a value indicating whether the speller was disposed.</summary>
    internal bool IsDisposed { get; private set; }

    /// <inheritdoc/>
    public int ComprehensiveCheck(string text, List<WindowsSpellingError> errors)
    {
        _factory.Checks++;
        if (Errors.TryGetValue(text, out var found))
        {
            errors.AddRange(found);
        }

        // A failure is reported after the errors were read, as when reading the enumeration of the service fails midway.
        return _factory.CheckFailures.TryDequeue(out var failure) ? failure : 0;
    }

    /// <inheritdoc/>
    public int Suggest(string word, List<string> suggestions)
    {
        if (_factory.SuggestFailures.TryDequeue(out var failure))
        {
            return failure;
        }

        if (Suggestions.TryGetValue(word, out var found))
        {
            suggestions.AddRange(found);
        }

        return 0;
    }

    /// <inheritdoc/>
    public int Ignore(string word)
    {
        if (_factory.IgnoreFailures.TryDequeue(out var failure))
        {
            return failure;
        }

        Ignored.Add(word);
        return 0;
    }

    /// <inheritdoc/>
    public void Dispose() => IsDisposed = true;
}

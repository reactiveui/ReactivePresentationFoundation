// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Spelling;

namespace RPF.Platform.Windows.Tests;

/// <summary>A fake Windows spell checking service; each call fails with the next <c>HRESULT</c> queued for it, and succeeds when none is queued.</summary>
internal sealed class FakeSpellCheckerFactory : IWindowsSpellCheckerFactory
{
    /// <summary>Initializes a new instance of the <see cref="FakeSpellCheckerFactory"/> class.</summary>
    /// <param name="languages">The languages the service supports.</param>
    internal FakeSpellCheckerFactory(string[] languages) => Languages = languages;

    /// <summary>Gets the supported languages.</summary>
    internal string[] Languages { get; }

    /// <summary>Gets the languages a speller was created for, once for each speller.</summary>
    internal List<string> Created { get; } = [];

    /// <summary>Gets the spellers that were created, in order.</summary>
    internal List<FakeSpellChecker> AllCheckers { get; } = [];

    /// <summary>Gets the latest speller of each language.</summary>
    internal Dictionary<string, FakeSpellChecker> Checkers { get; } = [];

    /// <summary>Gets the errors by word that every speller reports.</summary>
    internal Dictionary<string, WindowsSpellingError[]> Errors { get; } = [];

    /// <summary>Gets the suggestions by word that every speller reports.</summary>
    internal Dictionary<string, string[]> Suggestions { get; } = [];

    /// <summary>Gets the dictionaries that are registered.</summary>
    internal List<(string Path, string Language)> Registered { get; } = [];

    /// <summary>Gets the dictionaries that were unregistered.</summary>
    internal List<(string Path, string Language)> Unregistered { get; } = [];

    /// <summary>Gets the failures of the next calls of <see cref="IsSupported"/>.</summary>
    internal Queue<int> SupportFailures { get; } = new();

    /// <summary>Gets the failures of the next calls of <see cref="CreateSpellChecker"/>.</summary>
    internal Queue<int> CreateFailures { get; } = new();

    /// <summary>Gets the failures of the next calls of <see cref="RegisterUserDictionary"/>.</summary>
    internal Queue<int> RegisterFailures { get; } = new();

    /// <summary>Gets the failures of the next calls of <see cref="UnregisterUserDictionary"/>.</summary>
    internal Queue<int> UnregisterFailures { get; } = new();

    /// <summary>Gets the failures of the next checks of any speller.</summary>
    internal Queue<int> CheckFailures { get; } = new();

    /// <summary>Gets the failures of the next suggestion calls of any speller.</summary>
    internal Queue<int> SuggestFailures { get; } = new();

    /// <summary>Gets the failures of the next ignore calls of any speller.</summary>
    internal Queue<int> IgnoreFailures { get; } = new();

    /// <summary>Gets or sets the number of checks of every speller.</summary>
    internal int Checks { get; set; }

    /// <summary>Gets the number of calls of <see cref="IsSupported"/>.</summary>
    internal int SupportCalls { get; private set; }

    /// <summary>Gets the number of calls of <see cref="CreateSpellChecker"/>.</summary>
    internal int CreateCalls { get; private set; }

    /// <summary>Gets the number of times the service object was created again.</summary>
    internal int Reinitializations { get; private set; }

    /// <summary>Gets or sets a value indicating whether the service object cannot be created again.</summary>
    internal bool RefuseReinitialize { get; set; }

    /// <summary>Gets or sets a value indicating whether the service refuses dictionaries.</summary>
    internal bool RefuseDictionaries { get; set; }

    /// <summary>Gets a value indicating whether the service was disposed.</summary>
    internal bool IsDisposed { get; private set; }

    /// <inheritdoc/>
    public int IsSupported(string languageTag, out bool supported)
    {
        SupportCalls++;
        supported = false;
        if (SupportFailures.TryDequeue(out var failure))
        {
            return failure;
        }

        var requested = languageTag;
        supported = Array.Exists(Languages, language => string.Equals(language, requested, StringComparison.OrdinalIgnoreCase));

        return 0;
    }

    /// <inheritdoc/>
    public int CreateSpellChecker(string languageTag, out IWindowsSpellChecker? checker)
    {
        CreateCalls++;
        checker = null;
        if (CreateFailures.TryDequeue(out var failure))
        {
            return failure;
        }

        Created.Add(languageTag);
        FakeSpellChecker created = new(this);
        AllCheckers.Add(created);
        Checkers[languageTag] = created;
        checker = created;
        return 0;
    }

    /// <inheritdoc/>
    public int RegisterUserDictionary(string dictionaryPath, string languageTag)
    {
        if (RegisterFailures.TryDequeue(out var failure))
        {
            return failure;
        }

        if (RefuseDictionaries)
        {
            return WindowsSpellingRetry.NoInterface;
        }

        Registered.Add((dictionaryPath, languageTag));
        return 0;
    }

    /// <inheritdoc/>
    public int UnregisterUserDictionary(string dictionaryPath, string languageTag)
    {
        if (UnregisterFailures.TryDequeue(out var failure))
        {
            return failure;
        }

        _ = Registered.Remove((dictionaryPath, languageTag));
        Unregistered.Add((dictionaryPath, languageTag));
        return 0;
    }

    /// <inheritdoc/>
    public bool Reinitialize()
    {
        Reinitializations++;
        return !RefuseReinitialize;
    }

    /// <inheritdoc/>
    public void Dispose() => IsDisposed = true;
}

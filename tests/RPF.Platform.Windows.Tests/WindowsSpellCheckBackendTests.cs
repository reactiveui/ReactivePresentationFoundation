// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Spelling;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks how the backend over the Windows spell checking service maps the errors, suggestions and user dictionaries of the service, with a fake service.</summary>
public sealed class WindowsSpellCheckBackendTests
{
    /// <summary>The language of the checks.</summary>
    private const string English = "en-US";

    /// <summary>A second language.</summary>
    private const string German = "de-DE";

    /// <summary>The word that the fake service finds wrong.</summary>
    private const string Misspelled = "wrold";

    /// <summary>The length of the byte order mark of UTF-16.</summary>
    private const int ByteOrderMarkLength = 2;

    /// <summary>The first byte of the byte order mark of UTF-16 little endian.</summary>
    private const byte FirstMarkByte = 0xFF;

    /// <summary>The second byte of the byte order mark of UTF-16 little endian.</summary>
    private const byte SecondMarkByte = 0xFE;

    /// <summary>A word that is spelled correctly.</summary>
    private const string Hello = "hello";

    /// <summary>A suggested word.</summary>
    private const string World = "world";

    /// <summary>A word of a custom dictionary.</summary>
    private const string FooBar = "foobar";

    /// <summary>The byte order mark of UTF-16 in little endian.</summary>
    private static readonly byte[] ByteOrderMark = [FirstMarkByte, SecondMarkByte];

    /// <summary>A language the service does not support has no checker, and the backend says it cannot check it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlySupportedLanguagesCanBeChecked()
    {
        using var scope = new Scope(English);

        await Assert.That(scope.Backend.CanCheck(English)).IsTrue();
        await Assert.That(scope.Backend.CanCheck(German)).IsFalse();
        await Assert.That(scope.Backend.CanCheck(string.Empty)).IsFalse();
        await Assert.That(scope.Factory.Created).IsEquivalentTo([English]);
    }

    /// <summary>The checker of a language is created once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckersAreCreatedOncePerLanguage()
    {
        using var scope = new Scope(English);

        _ = scope.Backend.CanCheck(English);
        _ = scope.Backend.IsCorrect(English, Hello);
        _ = scope.Backend.IsCorrect("EN-us", Hello);

        await Assert.That(scope.Factory.Created.Count).IsEqualTo(1);
    }

    /// <summary>A word with no error is correct, and a word with an error that asks for suggestions or a correction is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorsThatNeedAnActionMakeAWordWrong()
    {
        using var scope = new Scope(English);
        scope.Checker.Errors[Hello] = [];
        scope.Checker.Errors[Misspelled] = [new(0, Misspelled.Length, WindowsSpellingErrorAction.GetSuggestions, string.Empty)];
        scope.Checker.Errors["teh"] = [new(0, "teh".Length, WindowsSpellingErrorAction.Replace, "the")];
        scope.Checker.Errors["xx"] = [new(0, "xx".Length, WindowsSpellingErrorAction.Delete, string.Empty)];
        scope.Checker.Errors["fine"] = [new(0, "fine".Length, WindowsSpellingErrorAction.None, string.Empty)];

        using (Assert.Multiple())
        {
            await Assert.That(scope.Backend.IsCorrect(English, Hello)).IsTrue();
            await Assert.That(scope.Backend.IsCorrect(English, Misspelled)).IsFalse();
            await Assert.That(scope.Backend.IsCorrect(English, "teh")).IsFalse();
            await Assert.That(scope.Backend.IsCorrect(English, "xx")).IsFalse();
            await Assert.That(scope.Backend.IsCorrect(English, "fine")).IsTrue();
        }
    }

    /// <summary>A language the service cannot check reports every word as correct.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedLanguagesAcceptEveryWord()
    {
        using var scope = new Scope(English);

        await Assert.That(scope.Backend.IsCorrect(German, Misspelled)).IsTrue();
        await Assert.That(scope.Backend.Suggest(German, Misspelled)).IsEmpty();
    }

    /// <summary>The suggestions are the suggestions of the service for an error, and the replacement of an automatic correction; a deletion has none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuggestionsFollowTheCorrectiveAction()
    {
        using var scope = new Scope(English);
        scope.Checker.Errors[Misspelled] = [new(0, Misspelled.Length, WindowsSpellingErrorAction.GetSuggestions, string.Empty)];
        scope.Checker.Suggestions[Misspelled] = [World, "wrote", World];
        scope.Checker.Errors["teh"] = [new(0, "teh".Length, WindowsSpellingErrorAction.Replace, "the")];
        scope.Checker.Errors["xx"] = [new(0, "xx".Length, WindowsSpellingErrorAction.Delete, string.Empty)];

        using (Assert.Multiple())
        {
            await Assert.That(scope.Backend.Suggest(English, Misspelled)).IsEquivalentTo([World, "wrote"]);
            await Assert.That(scope.Backend.Suggest(English, "teh")).IsEquivalentTo(["the"]);
            await Assert.That(scope.Backend.Suggest(English, "xx")).IsEmpty();
            await Assert.That(scope.Backend.Suggest(English, Hello)).IsEmpty();
        }
    }

    /// <summary>An ignored word is passed to the checkers that exist and to those that are created later.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnoredWordsReachEveryChecker()
    {
        using var scope = new Scope(English, German);
        _ = scope.Backend.CanCheck(English);

        scope.Backend.IgnoreWord(Misspelled);
        _ = scope.Backend.CanCheck(German);

        await Assert.That(scope.Factory.Checkers[English].Ignored).IsEquivalentTo([Misspelled]);
        await Assert.That(scope.Factory.Checkers[German].Ignored).IsEquivalentTo([Misspelled]);
    }

    /// <summary>
    /// A custom dictionary of a language is written to a temporary UTF-16 file with a byte order mark, registered for the language,
    /// and unregistered and deleted when it is taken out.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomDictionariesAreRegisteredAsTemporaryFiles()
    {
        using var scope = new Scope(English);

        var handle = scope.Backend.AddCustomDictionary(English, [FooBar, "bazqux"]);

        await Assert.That(scope.Factory.Registered.Count).IsEqualTo(1);
        var path = scope.Factory.Registered[0].Path;
        await Assert.That(scope.Factory.Registered[0].Language).IsEqualTo(English);
        await Assert.That(Path.GetExtension(path)).IsEqualTo(".dic");
        var bytes = await File.ReadAllBytesAsync(path);
        await Assert.That(bytes[..ByteOrderMarkLength]).IsEquivalentTo(ByteOrderMark);
        await Assert.That(System.Text.Encoding.Unicode.GetString(bytes[ByteOrderMarkLength..]).Replace("\r\n", "\n", StringComparison.Ordinal)).IsEqualTo("foobar\nbazqux\n");

        handle.Dispose();
        handle.Dispose();

        await Assert.That(scope.Factory.Registered).IsEmpty();
        await Assert.That(scope.Factory.Unregistered).IsEquivalentTo([(path, English)]);
        await Assert.That(File.Exists(path)).IsFalse();
    }

    /// <summary>A custom dictionary with no language is registered for every language that has a checker, now and later.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DictionariesWithoutALanguageApplyToEveryChecker()
    {
        using var scope = new Scope(English, German);
        _ = scope.Backend.CanCheck(English);

        var handle = scope.Backend.AddCustomDictionary(string.Empty, [FooBar]);
        _ = scope.Backend.CanCheck(German);

        await Assert.That(LanguagesOf(scope.Factory.Registered)).IsEquivalentTo([English, German]);

        handle.Dispose();

        await Assert.That(scope.Factory.Registered).IsEmpty();
        await Assert.That(scope.Factory.Unregistered.Count).IsEqualTo(scope.Factory.Languages.Length);
    }

    /// <summary>A dictionary the service refuses is not registered, and its file is deleted when it is taken out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefusedDictionariesLeaveNoFile()
    {
        using var scope = new Scope(English);
        scope.Factory.RefuseDictionaries = true;

        var handle = scope.Backend.AddCustomDictionary(English, [FooBar]);
        var files = Directory.GetFiles(scope.Directory);

        await Assert.That(files.Length).IsEqualTo(1);

        handle.Dispose();

        await Assert.That(Directory.GetFiles(scope.Directory)).IsEmpty();
        await Assert.That(scope.Factory.Unregistered).IsEmpty();
    }

    /// <summary>Disposing the backend unregisters the dictionaries that are still registered, disposes the checkers and the service, and stops the backend from checking.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposingTheBackendReleasesEverything()
    {
        using var scope = new Scope(English);
        _ = scope.Backend.CanCheck(English);
        _ = scope.Backend.AddCustomDictionary(English, [FooBar]);

        scope.Backend.Dispose();

        await Assert.That(scope.Factory.Registered).IsEmpty();
        await Assert.That(Directory.GetFiles(scope.Directory)).IsEmpty();
        await Assert.That(scope.Factory.Checkers[English].IsDisposed).IsTrue();
        await Assert.That(scope.Factory.IsDisposed).IsTrue();
        await Assert.That(scope.Backend.CanCheck(English)).IsFalse();
    }

    /// <summary>Gets the languages of the registrations.</summary>
    /// <param name="registrations">The registrations.</param>
    /// <returns>The languages, in the order of the registrations.</returns>
    private static string[] LanguagesOf(List<(string Path, string Language)> registrations)
    {
        var languages = new string[registrations.Count];
        for (var index = 0; index < languages.Length; index++)
        {
            languages[index] = registrations[index].Language;
        }

        return languages;
    }

    /// <summary>A fake service, a backend over it, and the temporary folder of its dictionaries.</summary>
    private sealed class Scope : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="Scope"/> class.</summary>
        /// <param name="languages">The languages the fake service supports.</param>
        internal Scope(params string[] languages)
        {
            Directory = Path.Combine(Path.GetTempPath(), $"spell-windows-{Guid.NewGuid():N}");
            Factory = new(languages);
            Backend = new(Factory, Directory);
        }

        /// <summary>Gets the folder of the dictionary files.</summary>
        internal string Directory { get; }

        /// <summary>Gets the fake service.</summary>
        internal FakeFactory Factory { get; }

        /// <summary>Gets the backend.</summary>
        internal WindowsSpellCheckBackend Backend { get; }

        /// <summary>Gets the checker of the first language.</summary>
        internal FakeChecker Checker
        {
            get
            {
                _ = Backend.CanCheck(Factory.Languages[0]);
                return Factory.Checkers[Factory.Languages[0]];
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            Backend.Dispose();
            if (System.IO.Directory.Exists(Directory))
            {
                System.IO.Directory.Delete(Directory, true);
            }
        }
    }

    /// <summary>A fake service.</summary>
    private sealed class FakeFactory : IWindowsSpellCheckerFactory
    {
        /// <summary>Initializes a new instance of the <see cref="FakeFactory"/> class.</summary>
        /// <param name="languages">The languages the service supports.</param>
        internal FakeFactory(string[] languages) => Languages = languages;

        /// <summary>Gets the supported languages.</summary>
        internal string[] Languages { get; }

        /// <summary>Gets the languages a checker was created for.</summary>
        internal List<string> Created { get; } = [];

        /// <summary>Gets the checkers by language.</summary>
        internal Dictionary<string, FakeChecker> Checkers { get; } = [];

        /// <summary>Gets the dictionaries that are registered.</summary>
        internal List<(string Path, string Language)> Registered { get; } = [];

        /// <summary>Gets the dictionaries that were unregistered.</summary>
        internal List<(string Path, string Language)> Unregistered { get; } = [];

        /// <summary>Gets or sets a value indicating whether the service refuses dictionaries.</summary>
        internal bool RefuseDictionaries { get; set; }

        /// <summary>Gets a value indicating whether the service was disposed.</summary>
        internal bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        public bool IsSupported(string languageTag)
        {
            var requested = languageTag;
            return Array.Exists(Languages, language => string.Equals(language, requested, StringComparison.OrdinalIgnoreCase));
        }

        /// <inheritdoc/>
        public IWindowsSpellChecker? CreateSpellChecker(string languageTag)
        {
            Created.Add(languageTag);
            FakeChecker checker = new();
            Checkers[languageTag] = checker;
            return checker;
        }

        /// <inheritdoc/>
        public bool RegisterUserDictionary(string dictionaryPath, string languageTag)
        {
            if (RefuseDictionaries)
            {
                return false;
            }

            Registered.Add((dictionaryPath, languageTag));
            return true;
        }

        /// <inheritdoc/>
        public void UnregisterUserDictionary(string dictionaryPath, string languageTag)
        {
            _ = Registered.Remove((dictionaryPath, languageTag));
            Unregistered.Add((dictionaryPath, languageTag));
        }

        /// <inheritdoc/>
        public void Dispose() => IsDisposed = true;
    }

    /// <summary>A fake checker that answers from tables.</summary>
    private sealed class FakeChecker : IWindowsSpellChecker
    {
        /// <summary>Gets the errors by word.</summary>
        internal Dictionary<string, WindowsSpellingError[]> Errors { get; } = [];

        /// <summary>Gets the suggestions by word.</summary>
        internal Dictionary<string, string[]> Suggestions { get; } = [];

        /// <summary>Gets the words that were ignored.</summary>
        internal List<string> Ignored { get; } = [];

        /// <summary>Gets a value indicating whether the checker was disposed.</summary>
        internal bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<WindowsSpellingError> ComprehensiveCheck(string text) => Errors.TryGetValue(text, out var errors) ? errors : [];

        /// <inheritdoc/>
        public IReadOnlyList<string> Suggest(string word) => Suggestions.TryGetValue(word, out var suggestions) ? suggestions : [];

        /// <inheritdoc/>
        public void Ignore(string word) => Ignored.Add(word);

        /// <inheritdoc/>
        public void Dispose() => IsDisposed = true;
    }
}

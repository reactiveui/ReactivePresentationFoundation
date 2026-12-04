// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how text controls use the spell checker of the platform (<see cref="ISpellCheckBackend"/>) before the Hunspell dictionaries.</summary>
[NotInParallel]
public sealed class SpellCheckBackendTests
{
    /// <summary>The language the fake backend checks.</summary>
    private const string BackendLanguage = "en-US";

    /// <summary>A word that only the fake backend finds wrong.</summary>
    private const string BackendError = "zorp";

    /// <summary>The suggestion of the fake backend.</summary>
    private const string BackendSuggestion = "zorn";

    /// <summary>Registers the Hunspell dictionary and the fake backend.</summary>
    [Before(Test)]
    public void BeforeTest() => SpellCheckTestDictionaries.RegisterEnglish();

    /// <summary>Removes the dictionaries and the factory of the backend.</summary>
    [After(Test)]
    public void AfterTest()
    {
        PresentationRuntime.SpellCheckBackendFactory = null;
        SpellCheckDictionaries.Clear();
    }

    /// <summary>A language the backend checks is not checked with the Hunspell dictionary: the backend decides which words are errors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheBackendDecidesForItsLanguages()
    {
        var backend = Install(BackendLanguage);
        var box = SpellCheckTestDictionaries.CreateBox("the dgo zorp");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo([BackendError]);
        await Assert.That(backend.Checked).Contains(BackendError);
    }

    /// <summary>A language the backend cannot check falls back to the Hunspell dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LanguagesTheBackendCannotCheckUseHunspell()
    {
        var backend = Install("de-DE");
        var box = SpellCheckTestDictionaries.CreateBox("the dgo zorp");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["dgo", "zorp"]);
        await Assert.That(backend.Checked).IsEmpty();
    }

    /// <summary>The suggestions of an error are those of the backend.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuggestionsComeFromTheBackend()
    {
        _ = Install(BackendLanguage);
        var box = SpellCheckTestDictionaries.CreateBox("zorp");

        var error = box.GetSpellingError(0);

        await Assert.That(error).IsNotNull();
        await Assert.That(SpellCheckTestDictionaries.FirstSuggestion(error!)).IsEqualTo(BackendSuggestion);
    }

    /// <summary>Ignoring all of an error tells the backend, so it stays ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnoreAllReachesTheBackend()
    {
        var backend = Install(BackendLanguage);
        var box = SpellCheckTestDictionaries.CreateBox("zorp");

        box.GetSpellingError(0)!.IgnoreAll();

        await Assert.That(backend.Ignored).IsEquivalentTo([BackendError]);
        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEmpty();
    }

    /// <summary>A custom dictionary of the control is added to the backend with its language and words, and taken out when the dictionary leaves the list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomDictionariesAreAddedToAndRemovedFromTheBackend()
    {
        var backend = Install(BackendLanguage);
        var path = Path.Combine(Path.GetTempPath(), $"spell-backend-{Guid.NewGuid():N}.lex");
        await File.WriteAllTextAsync(path, "#LID 1033\nfoobar\nbazqux\n");
        try
        {
            var box = SpellCheckTestDictionaries.CreateBox("zorp");
            var uri = new Uri(path);
            _ = box.SpellCheck.CustomDictionaries.Add(uri);
            _ = SpellCheckTestDictionaries.ErrorsOf(box);

            await Assert.That(backend.Dictionaries.Count).IsEqualTo(1);
            await Assert.That(backend.Dictionaries[0].LanguageTag).IsEqualTo("en-US");
            await Assert.That(backend.Dictionaries[0].Words).IsEquivalentTo(["foobar", "bazqux"]);
            await Assert.That(backend.Dictionaries[0].IsDisposed).IsFalse();

            box.SpellCheck.CustomDictionaries.Remove(uri);
            _ = SpellCheckTestDictionaries.ErrorsOf(box);

            await Assert.That(backend.Dictionaries[0].IsDisposed).IsTrue();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Turning spell checking off releases the backend of the control.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisablingSpellCheckDisposesTheBackend()
    {
        var backend = Install(BackendLanguage);
        var box = SpellCheckTestDictionaries.CreateBox("zorp");
        _ = SpellCheckTestDictionaries.ErrorsOf(box);

        box.SpellCheck.IsEnabled = false;

        await Assert.That(backend.IsDisposed).IsTrue();
    }

    /// <summary>Installs a factory that hands out a fake backend.</summary>
    /// <param name="language">The language the backend checks.</param>
    /// <returns>The backend.</returns>
    private static FakeSpellCheckBackend Install(string language)
    {
        var backend = new FakeSpellCheckBackend(language);
        PresentationRuntime.SpellCheckBackendFactory = new FakeFactory(backend);
        return backend;
    }

    /// <summary>A factory that hands out one backend.</summary>
    /// <param name="backend">The backend.</param>
    private sealed class FakeFactory(ISpellCheckBackend backend) : ISpellCheckBackendFactory
    {
        /// <inheritdoc/>
        public ISpellCheckBackend? Create() => backend;
    }

    /// <summary>A backend that checks one language and finds one word wrong.</summary>
    /// <param name="language">The language it checks.</param>
    private sealed class FakeSpellCheckBackend(string language) : ISpellCheckBackend
    {
        /// <summary>Gets the words that were checked.</summary>
        internal List<string> Checked { get; } = [];

        /// <summary>Gets the words that were ignored.</summary>
        internal List<string> Ignored { get; } = [];

        /// <summary>Gets the custom dictionaries that were added.</summary>
        internal List<FakeDictionary> Dictionaries { get; } = [];

        /// <summary>Gets a value indicating whether the backend was disposed.</summary>
        internal bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        public bool CanCheck(string languageTag)
        {
            var requested = languageTag;
            return string.Equals(requested, language, StringComparison.OrdinalIgnoreCase);
        }

        /// <inheritdoc/>
        public bool IsCorrect(string languageTag, string word)
        {
            Checked.Add(word);
            return !string.Equals(word, BackendError, StringComparison.Ordinal) || Ignored.Contains(word);
        }

        /// <inheritdoc/>
        public IReadOnlyList<string> Suggest(string languageTag, string word) => [BackendSuggestion];

        /// <inheritdoc/>
        public void IgnoreWord(string word) => Ignored.Add(word);

        /// <inheritdoc/>
        public IDisposable AddCustomDictionary(string languageTag, IReadOnlyCollection<string> words)
        {
            FakeDictionary dictionary = new(languageTag, [.. words]);
            Dictionaries.Add(dictionary);
            return dictionary;
        }

        /// <inheritdoc/>
        public void Dispose() => IsDisposed = true;
    }

    /// <summary>A custom dictionary that was added to the fake backend.</summary>
    private sealed class FakeDictionary : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="FakeDictionary"/> class.</summary>
        /// <param name="languageTag">The language tag.</param>
        /// <param name="words">The words.</param>
        internal FakeDictionary(string languageTag, string[] words)
        {
            LanguageTag = languageTag;
            Words = words;
        }

        /// <summary>Gets the language tag.</summary>
        internal string LanguageTag { get; }

        /// <summary>Gets the words.</summary>
        internal string[] Words { get; }

        /// <summary>Gets a value indicating whether the dictionary was taken out.</summary>
        internal bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        public void Dispose() => IsDisposed = true;
    }
}

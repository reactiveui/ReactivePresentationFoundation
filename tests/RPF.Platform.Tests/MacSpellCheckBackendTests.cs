// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the language mapping and the rules of the backend over <c>NSSpellChecker</c> with a fake spell checker, which need no AppKit and so run on every platform.</summary>
public sealed class MacSpellCheckBackendTests
{
    /// <summary>The tag of the spell document of the fake.</summary>
    private const int DocumentTag = 7;

    /// <summary>A misspelled word.</summary>
    private const string Wrold = "wrold";

    /// <summary>A word of a custom dictionary.</summary>
    private const string FooBar = "foobar";

    /// <summary>Another word of a custom dictionary.</summary>
    private const string Other = "other";

    /// <summary>A tag of American English.</summary>
    private const string EnglishUs = "en-US";

    /// <summary>The language of the spell checker for British English.</summary>
    private const string EnglishGbLanguage = "en_GB";

    /// <summary>The language of the spell checker for German.</summary>
    private const string GermanLanguage = "de_DE";

    /// <summary>The languages the fake spell checker names.</summary>
    private static readonly string[] Languages = ["en", "en_US", EnglishGbLanguage, GermanLanguage, "fr", "zh_Hans"];

    /// <summary>An exact tag finds the language of the spell checker, whatever the separator and the case.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactTagsFindTheirLanguage()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MacSpellLanguages.Resolve(EnglishUs, Languages)).IsEqualTo("en_US");
            await Assert.That(MacSpellLanguages.Resolve("en_gb", Languages)).IsEqualTo(EnglishGbLanguage);
            await Assert.That(MacSpellLanguages.Resolve("DE-de", Languages)).IsEqualTo(GermanLanguage);
        }
    }

    /// <summary>A tag with no exact language loses its last parts, and then finds a language of the same primary language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherTagsFallBackToTheirLanguage()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MacSpellLanguages.Resolve("en-AU", Languages)).IsEqualTo("en");
            await Assert.That(MacSpellLanguages.Resolve("fr-CA", Languages)).IsEqualTo("fr");
            await Assert.That(MacSpellLanguages.Resolve("zh-Hans-CN", Languages)).IsEqualTo("zh_Hans");
            await Assert.That(MacSpellLanguages.Resolve("de-AT", Languages)).IsEqualTo(GermanLanguage);
            await Assert.That(MacSpellLanguages.Resolve("de", Languages)).IsEqualTo(GermanLanguage);
        }
    }

    /// <summary>A language the spell checker has no dictionary for, and an empty tag, have no language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownTagsHaveNoLanguage()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MacSpellLanguages.Resolve("qq-QQ", Languages)).IsNull();
            await Assert.That(MacSpellLanguages.Resolve(string.Empty, Languages)).IsNull();
            await Assert.That(MacSpellLanguages.Resolve(EnglishUs, [])).IsNull();
        }
    }

    /// <summary>A range at <c>NSNotFound</c> or of no length is no misspelling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyARealRangeIsAMisspelling()
    {
        using (Assert.Multiple())
        {
            await Assert.That(new MacSpellRange(MacSpellRange.NotFound, 0).IsMisspelling).IsFalse();
            await Assert.That(new MacSpellRange(0, 0).IsMisspelling).IsFalse();
            await Assert.That(new MacSpellRange(0, Wrold.Length).IsMisspelling).IsTrue();
        }
    }

    /// <summary>A word is correct when the spell checker finds no misspelling in it, and the language of the tag is the one the spell checker was asked for.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WordsAreCheckedInTheResolvedLanguage()
    {
        var checker = new FakeChecker();
        using var backend = new MacSpellCheckBackend(checker);
        _ = checker.Misspelled.Add(Wrold);

        using (Assert.Multiple())
        {
            await Assert.That(backend.CanCheck("en-AU")).IsTrue();
            await Assert.That(backend.CanCheck("qq")).IsFalse();
            await Assert.That(backend.IsCorrect("en-GB", "world")).IsTrue();
            await Assert.That(backend.IsCorrect("en-GB", Wrold)).IsFalse();
            await Assert.That(backend.IsCorrect("qq", Wrold)).IsTrue();
        }

        await Assert.That(checker.CheckedLanguages).IsEquivalentTo([EnglishGbLanguage, EnglishGbLanguage]);
    }

    /// <summary>The suggestions are the guesses of the spell checker, and a language without a spell checker has none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuggestionsAreTheGuessesOfTheSpellChecker()
    {
        var checker = new FakeChecker();
        using var backend = new MacSpellCheckBackend(checker);

        using (Assert.Multiple())
        {
            await Assert.That(backend.Suggest(EnglishUs, Wrold)).IsEquivalentTo(["wrold1", "wrold2"]);
            await Assert.That(backend.Suggest("qq", Wrold)).IsEmpty();
        }
    }

    /// <summary>Each backend opens its own spell document and closes it when it is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSpellDocumentLivesWithTheBackend()
    {
        var checker = new FakeChecker();
        var backend = new MacSpellCheckBackend(checker);
        _ = backend.IsCorrect(EnglishUs, "word");

        await Assert.That(checker.OpenedTags).IsEquivalentTo([DocumentTag]);
        await Assert.That(checker.UsedTags).IsEquivalentTo([DocumentTag]);

        backend.Dispose();
        backend.Dispose();

        await Assert.That(checker.ClosedTags).IsEquivalentTo([DocumentTag]);
        await Assert.That(backend.CanCheck(EnglishUs)).IsFalse();
    }

    /// <summary>An ignored word is passed to the spell document, and is kept when the custom dictionaries change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnoredWordsStayInTheSpellDocument()
    {
        var checker = new FakeChecker();
        using var backend = new MacSpellCheckBackend(checker);

        backend.IgnoreWord(Wrold);
        using var handle = backend.AddCustomDictionary(string.Empty, [FooBar]);

        await Assert.That(checker.Ignored).IsEquivalentTo([Wrold]);
        await Assert.That(checker.IgnoredSets[^1]).IsEquivalentTo([Wrold, FooBar]);
    }

    /// <summary>The words of a custom dictionary are held in the spell document until the dictionary is taken out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomDictionariesAreHeldInTheSpellDocument()
    {
        var checker = new FakeChecker();
        using var backend = new MacSpellCheckBackend(checker);

        var first = backend.AddCustomDictionary(string.Empty, [FooBar, "bazqux"]);
        var second = backend.AddCustomDictionary(string.Empty, [Other]);

        await Assert.That(checker.IgnoredSets[^1]).IsEquivalentTo([FooBar, "bazqux", Other]);

        first.Dispose();
        first.Dispose();

        await Assert.That(checker.IgnoredSets[^1]).IsEquivalentTo([Other]);

        second.Dispose();

        await Assert.That(checker.IgnoredSets[^1]).IsEmpty();
    }

    /// <summary>
    /// A dictionary that is limited to a language is not given to the spell document, which accepts words in every language,
    /// so that the engine of the control keeps checking it by language.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DictionariesOfOneLanguageStayWithTheEngine()
    {
        var checker = new FakeChecker();
        using var backend = new MacSpellCheckBackend(checker);

        backend.AddCustomDictionary(EnglishUs, [FooBar]).Dispose();

        await Assert.That(checker.IgnoredSets).IsEmpty();
    }

    /// <summary>A fake spell checker.</summary>
    private sealed class FakeChecker : IMacSpellChecker
    {
        /// <inheritdoc/>
        public IReadOnlyList<string> AvailableLanguages => Languages;

        /// <summary>Gets the words that are misspelled.</summary>
        internal HashSet<string> Misspelled { get; } = [];

        /// <summary>Gets the languages words were checked in.</summary>
        internal List<string> CheckedLanguages { get; } = [];

        /// <summary>Gets the tags of the documents that were opened.</summary>
        internal List<int> OpenedTags { get; } = [];

        /// <summary>Gets the tags of the documents that were used.</summary>
        internal List<int> UsedTags { get; } = [];

        /// <summary>Gets the tags of the documents that were closed.</summary>
        internal List<int> ClosedTags { get; } = [];

        /// <summary>Gets the words that were ignored one by one.</summary>
        internal List<string> Ignored { get; } = [];

        /// <summary>Gets the sets of words that were given to the document.</summary>
        internal List<string[]> IgnoredSets { get; } = [];

        /// <inheritdoc/>
        public nint OpenDocument()
        {
            OpenedTags.Add(DocumentTag);
            return DocumentTag;
        }

        /// <inheritdoc/>
        public void CloseDocument(nint tag) => ClosedTags.Add((int)tag);

        /// <inheritdoc/>
        public MacSpellRange CheckSpelling(string text, string language, nint tag)
        {
            CheckedLanguages.Add(language);
            UsedTags.Add((int)tag);
            return Misspelled.Contains(text) ? new(0, text.Length) : new(MacSpellRange.NotFound, 0);
        }

        /// <inheritdoc/>
        public IReadOnlyList<string> Guesses(string word, string language, nint tag) => [$"{word}1", $"{word}2"];

        /// <inheritdoc/>
        public void IgnoreWord(string word, nint tag) => Ignored.Add(word);

        /// <inheritdoc/>
        public void SetIgnoredWords(IReadOnlyList<string> words, nint tag) => IgnoredSets.Add([.. words]);
    }
}

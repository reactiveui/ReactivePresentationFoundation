// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Markup;
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the settings of spell checking take effect while the control runs: custom dictionaries, the spelling reform, and disabling.</summary>
[NotInParallel]
public sealed class SpellCheckSettingsTests
{
    /// <summary>The first location of the collection tests.</summary>
    private const string FirstLocation = "file:///tmp/a.lex";

    /// <summary>The word of the custom dictionaries.</summary>
    private const string Word = "foobar";

    /// <summary>A text of one word of the custom dictionary and one misspelled word.</summary>
    private const string Text = "foobar wrld";

    /// <summary>The content of a dictionary file with one word.</summary>
    private const string LexiconContent = $"{Word}\n";

    /// <summary>The German language.</summary>
    private const string German = "de-DE";

    /// <summary>The number of locations that stay in the collection after the duplicate was ignored.</summary>
    private const int ExpectedCount = 3;

    /// <summary>The affix file of the German test dictionaries.</summary>
    private const string GermanAffix = "SET UTF-8\n";

    /// <summary>Registers the pack URI scheme, which the application does in WPF.</summary>
    static SpellCheckSettingsTests() => _ = System.Windows.Navigation.BaseUriHelper.BaseUriProperty;

    /// <summary>Registers the test dictionary.</summary>
    [Before(Test)]
    public void BeforeTest() => SpellCheckTestDictionaries.RegisterEnglish();

    /// <summary>Removes every dictionary.</summary>
    [After(Test)]
    public void AfterTest() => SpellCheckDictionaries.Clear();

    /// <summary>The collection of custom dictionaries takes paths, relative paths and pack URIs, rejects other locations and null, and ignores a location that is already in it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomDictionaryCollectionValidatesItsLocations()
    {
        var box = new TextBox();
        var list = box.SpellCheck.CustomDictionaries;
        _ = list.Add(new Uri(FirstLocation));
        _ = list.Add(new Uri(FirstLocation));
        _ = list.Add(new Uri("b.lex", UriKind.Relative));
        _ = list.Add(new Uri("pack://application:,,,/c.lex"));

        await Assert.That(list.Count).IsEqualTo(ExpectedCount);
        await Assert.That(() => list.Add(new Uri("http://example.com/e.lex"))).Throws<NotSupportedException>();
        await Assert.That(() => list.Add(null)).Throws<ArgumentException>();
        await Assert.That(() => list.Insert(0, new Uri(FirstLocation))).Throws<ArgumentException>();
        await Assert.That(() => list[0] = new Uri("ftp://example.com/f.lex")).Throws<NotSupportedException>();
        list.Insert(0, new Uri("file:///tmp/g.lex"));
        list.RemoveAt(0);
        list.Remove(new Uri("b.lex", UriKind.Relative));
        await Assert.That(list.Count).IsEqualTo(ExpectedCount - 1);
        await Assert.That(list.Contains(new Uri(FirstLocation))).IsTrue();
        await Assert.That(ReferenceEquals(list, SpellCheck.GetCustomDictionaries(box))).IsTrue();
        list.Clear();
        await Assert.That(list.Count).IsEqualTo(0);
    }

    /// <summary>Adding a dictionary makes its words correct at once, and removing it, or clearing the collection, flags them again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddingAndRemovingADictionaryChecksAgain()
    {
        var path = await WriteLexicon(LexiconContent, Path.GetTempPath());
        try
        {
            var box = SpellCheckTestDictionaries.CreateBox(Text);
            var before = SpellCheckTestDictionaries.ErrorsOf(box);
            IList list = box.SpellCheck.CustomDictionaries;
            _ = list.Add(new Uri(path));
            var added = SpellCheckTestDictionaries.ErrorsOf(box);
            list.Remove(new Uri(path));
            var removed = SpellCheckTestDictionaries.ErrorsOf(box);
            _ = list.Add(new Uri(path));
            list.Clear();
            var cleared = SpellCheckTestDictionaries.ErrorsOf(box);

            await Assert.That(before).IsEquivalentTo([Word, "wrld"]);
            await Assert.That(added).IsEquivalentTo(["wrld"]);
            await Assert.That(removed).IsEquivalentTo([Word, "wrld"]);
            await Assert.That(cleared).IsEquivalentTo([Word, "wrld"]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A dictionary that was in the collection before spell checking was enabled is used, and so is one in UTF-16 with a byte order mark.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DictionariesAddedBeforeEnablingAreUsed()
    {
        var path = Path.Combine(Path.GetTempPath(), $"spell-utf16-{Guid.NewGuid():N}.lex");
        await File.WriteAllTextAsync(path, "#LID 1033\nfoobar\n", System.Text.Encoding.Unicode);
        try
        {
            var box = new TextBox { Text = Text };
            _ = box.SpellCheck.CustomDictionaries.Add(new Uri(path));
            SpellCheck.SetIsEnabled(box, true);

            await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["wrld"]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A pack URI of a content file and a relative path are resolved against the application, and a location that does not exist is skipped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackRelativeAndMissingLocations()
    {
        var path = await WriteLexicon(LexiconContent, AppContext.BaseDirectory);
        var name = Path.GetFileName(path);
        try
        {
            var pack = SpellCheckTestDictionaries.CreateBox(Text);
            _ = pack.SpellCheck.CustomDictionaries.Add(new Uri($"pack://application:,,,/{name}"));
            var relative = SpellCheckTestDictionaries.CreateBox(Text);
            _ = relative.SpellCheck.CustomDictionaries.Add(new Uri(name, UriKind.Relative));
            var missing = SpellCheckTestDictionaries.CreateBox(Text);
            _ = missing.SpellCheck.CustomDictionaries.Add(new Uri(Path.Combine(Path.GetTempPath(), "spell-does-not-exist.lex")));

            await Assert.That(SpellCheckTestDictionaries.ErrorsOf(pack)).IsEquivalentTo(["wrld"]);
            await Assert.That(SpellCheckTestDictionaries.ErrorsOf(relative)).IsEquivalentTo(["wrld"]);
            await Assert.That(SpellCheckTestDictionaries.ErrorsOf(missing)).IsEquivalentTo([Word, "wrld"]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>The spelling reform selects the dictionary: the old spelling, the new one, or both.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpellingReformSelectsTheSpelling()
    {
        SpellCheckTestDictionaries.Register(German, GermanAffix, "1\ndass\n");
        SpellCheckTestDictionaries.Register(German, GermanAffix, "1\nda\u00DF\n", SpellingReform.Prereform);
        var box = SpellCheckTestDictionaries.CreateBox("dass da\u00DF");
        box.Language = XmlLanguage.GetLanguage(German);
        SpellCheck.SetSpellingReform(box, SpellingReform.Postreform);
        var post = SpellCheckTestDictionaries.ErrorsOf(box);
        SpellCheck.SetSpellingReform(box, SpellingReform.Prereform);
        var pre = SpellCheckTestDictionaries.ErrorsOf(box);
        box.SpellCheck.SpellingReform = SpellingReform.PreAndPostreform;
        var both = SpellCheckTestDictionaries.ErrorsOf(box);

        await Assert.That(post).IsEquivalentTo(["da\u00DF"]);
        await Assert.That(pre).IsEquivalentTo(["dass"]);
        await Assert.That(both).IsEmpty();
    }

    /// <summary>Disabling spell checking clears the errors and the ignored words, and enabling it again starts over.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisablingClearsErrorsAndIgnoredWords()
    {
        var box = SpellCheckTestDictionaries.CreateBox("dgo the wrld");
        box.GetSpellingError(0)!.IgnoreAll();
        var ignored = SpellCheckTestDictionaries.ErrorsOf(box);
        SpellCheck.SetIsEnabled(box, false);
        var disabled = (box.GetSpellingError(0), box.GetSpellingErrorStart(0), box.GetNextSpellingErrorCharacterIndex(0, System.Windows.Documents.LogicalDirection.Forward));
        SpellCheck.SetIsEnabled(box, true);
        var again = SpellCheckTestDictionaries.ErrorsOf(box);

        await Assert.That(ignored).IsEquivalentTo(["wrld"]);
        await Assert.That(disabled.Item1).IsNull();
        await Assert.That(disabled.Item2).IsEqualTo(-1);
        await Assert.That(disabled.Item3).IsEqualTo(-1);
        await Assert.That(again).IsEquivalentTo(["dgo", "wrld"]);
    }

    /// <summary>The attached property can be set on any text editing control, and the instance members read and write the same value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnablingThroughTheInstanceMemberStartsChecking()
    {
        var box = new TextBox { Text = "dgo" };
        box.SpellCheck.IsEnabled = true;

        await Assert.That(SpellCheck.GetIsEnabled(box)).IsTrue();
        await Assert.That(box.GetSpellingErrorStart(0)).IsEqualTo(0);
    }

    /// <summary>Writes a dictionary file of the <c>.lex</c> format.</summary>
    /// <param name="content">The words.</param>
    /// <param name="directory">The directory.</param>
    /// <returns>The path of the file.</returns>
    private static async Task<string> WriteLexicon(string content, string directory)
    {
        var path = Path.Combine(directory, $"spell-settings-{Guid.NewGuid():N}.lex");
        await File.WriteAllTextAsync(path, content);
        return path;
    }
}

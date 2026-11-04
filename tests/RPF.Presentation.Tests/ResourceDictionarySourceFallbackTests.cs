// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents;
using System.Windows.Markup;
using TUnit.Core.Executors;

namespace RPF.Presentation.Tests;

/// <summary>Checks the interaction between portable compiled factories and URI-backed dictionary loading.</summary>
[TestExecutor<DispatcherTestExecutor>]
public sealed partial class ResourceDictionarySourceFallbackTests
{
    /// <summary>The WPF presentation namespace.</summary>
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>A key distinguishing factory and file results.</summary>
    private const string ValueKey = "value";

    /// <summary>The existing key that a failing factory must preserve.</summary>
    private const string OldKey = "old";

    /// <summary>The valid loose-file dictionary used by the fallback tests.</summary>
    private const string DictionaryMarkup = $"<ResourceDictionary xmlns='{Presentation}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
        $"<SolidColorBrush x:Key='{ValueKey}' Color='Red'/></ResourceDictionary>";

    /// <summary>An exact absolute factory registration wins over the file at the same URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExactFactoryRegistrationTakesPriorityOverLooseSource()
    {
        using var fixture = new Fixture();
        Uri file = fixture.Write("factory.xaml", DictionaryMarkup);
        var source = new Uri($"{file.AbsoluteUri}?factory=exact#fragment");
        var expected = new object();
        ResourceDictionary.RegisterSource(source, () => new() { [ValueKey] = expected });
        var dictionary = new ResourceDictionary { Source = source };

        await Assert.That(dictionary[ValueKey]).IsSameReferenceAs(expected);
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
    }

    /// <summary>A registered factory failure preserves its identity and does not switch to an otherwise valid loose source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FactoryFailureDoesNotFallBackOrClearExistingEntries()
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write("factory-failure.xaml", DictionaryMarkup);
        var expected = new InvalidOperationException("Expected registered factory failure.");
        ResourceDictionary.RegisterSource(source, () => throw expected);
        var original = new object();
        var dictionary = new ResourceDictionary { [OldKey] = original };

        InvalidOperationException? actual = await Assert.That(() => dictionary.Source = source).Throws<InvalidOperationException>();

        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(dictionary.Source).IsNull();
        await Assert.That(dictionary[OldKey]).IsSameReferenceAs(original);
        await Assert.That(dictionary.Contains(ValueKey)).IsFalse();
    }

    /// <summary>Restrictive provenance prevents a URI's registered factory from replacing restrictive XML conversion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RestrictiveSourcesBypassRegisteredFactories()
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write("restricted.xaml", DictionaryMarkup);
        var factoryCalled = false;
        ResourceDictionary.RegisterSource(source, () =>
        {
            factoryCalled = true;
            return new() { [OldKey] = new() };
        });
        Uri pageUri = fixture.Write("page.xaml", $"""
            <FixedPage xmlns='{Presentation}' Width='100' Height='100'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>
            """);
        var content = new PageContent { Source = pageUri };
        ResourceDictionary dictionary = content.GetPageRoot(false).Resources;

        dictionary.Source = source;

        await Assert.That(factoryCalled).IsFalse();
        await Assert.That(dictionary.Contains(ValueKey)).IsTrue();
        await Assert.That(dictionary.Contains(OldKey)).IsFalse();
    }

    /// <summary>A nested alias cycle is rejected and releases its source-chain visit so corrected content can be retried.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CyclicLooseSourceCanBeRepairedAndRetried()
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write("cycle one.xaml", $"<ResourceDictionary xmlns='{Presentation}'>" +
            "<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='./cycle%20one.xaml'/>" +
            "</ResourceDictionary.MergedDictionaries></ResourceDictionary>");
        var dictionary = new ResourceDictionary();

        XamlParseException? error = await Assert.That(() => dictionary.Source = source).Throws<XamlParseException>();
        bool cycleFound = false;
        for (Exception? current = error; current is not null; current = current.InnerException)
        {
            cycleFound |= current is InvalidOperationException && current.Message == "Resource dictionary sources contain a cycle.";
        }

        await Assert.That(cycleFound).IsTrue();
        _ = fixture.Write("cycle one.xaml", DictionaryMarkup);
        dictionary.Source = source;

        await Assert.That(dictionary.Contains(ValueKey)).IsTrue();
    }

    /// <summary>Completed sibling visits can load the same source without being mistaken for a cycle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedSiblingSourcesAreIndependentVisits()
    {
        const int expectedSiblings = 2;
        using var fixture = new Fixture();
        _ = fixture.Write("child.xaml", DictionaryMarkup);
        Uri source = fixture.Write("siblings.xaml", $"<ResourceDictionary xmlns='{Presentation}'>" +
            "<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='child.xaml'/>" +
            "<ResourceDictionary Source='./child.xaml'/></ResourceDictionary.MergedDictionaries></ResourceDictionary>");
        var dictionary = new ResourceDictionary { Source = source };

        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(expectedSiblings);
        await Assert.That(dictionary.Contains(ValueKey)).IsTrue();
    }

    /// <summary>Failed parser conversions close the file before the next operation opens it exclusively.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParserFailureClosesTheLooseSourceStream()
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write("malformed.xaml", "<ResourceDictionary");
        var dictionary = new ResourceDictionary();

        await Assert.That(() => dictionary.Source = source).Throws<XamlParseException>();

        await using FileStream exclusive = File.Open(source.LocalPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        await Assert.That(exclusive.CanWrite).IsTrue();
    }

    /// <summary>Owns the files used by the extension and robustness regression tests.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The test-owned directory.</summary>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), $"rpf-source-fallback-{Guid.NewGuid():N}");

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        public Fixture() => _ = Directory.CreateDirectory(_directory);

        /// <inheritdoc/>
        public void Dispose() => Directory.Delete(_directory, true);

        /// <summary>Writes or replaces a source owned by this fixture.</summary>
        /// <param name="name">The fixture-relative file name.</param>
        /// <param name="markup">The complete loose document.</param>
        /// <returns>The absolute file URI.</returns>
        internal Uri Write(string name, string markup)
        {
            string path = Path.Combine(_directory, name);
            File.WriteAllText(path, markup);
            return new(path);
        }
    }
}

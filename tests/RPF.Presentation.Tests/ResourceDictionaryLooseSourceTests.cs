// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks URI and source-chain behavior for restrictive loose dictionaries.</summary>
[NotInParallel]
public sealed class ResourceDictionaryLooseSourceTests
{
    /// <summary>The WPF presentation namespace.</summary>
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>A resource key shared by the test dictionaries.</summary>
    private const string ValueKey = "value";

    /// <summary>A simple resource entry used by the test dictionaries.</summary>
    private const string BrushMarkup = "<SolidColorBrush x:Key='value' Color='Red'/>";

    /// <summary>The number of repeated sibling dictionaries.</summary>
    private const int SiblingCount = 2;

    /// <summary>Absolute file URI suffixes do not become part of the requested file name.</summary>
    /// <param name="suffix">The query or fragment to append to the absolute URI.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("?version=1")]
    [Arguments("#section")]
    [Arguments("?version=1#section")]
    public async Task AbsoluteSourceWithSuffixLoadsTheFile(string suffix)
    {
        using var fixture = new Fixture();
        Uri file = fixture.Write("with space.xaml", DictionaryMarkup(BrushMarkup));
        var source = new Uri(file.AbsoluteUri + suffix);
        ResourceDictionary dictionary = fixture.CreateDictionary();

        dictionary.Source = source;

        await Assert.That(dictionary.Contains(ValueKey)).IsTrue();
        await Assert.That(dictionary.Source).IsEqualTo(source);
    }

    /// <summary>Escaped file name characters are decoded when opening a dictionary.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EscapedSourcePathLoadsTheIntendedFile()
    {
        using var fixture = new Fixture();
        Uri file = fixture.Write("with # marker.xaml", DictionaryMarkup(BrushMarkup));
        ResourceDictionary dictionary = fixture.CreateDictionary();

        dictionary.Source = new(file.AbsoluteUri);

        await Assert.That(file.AbsoluteUri.Contains("%23", StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(dictionary.Contains(ValueKey)).IsTrue();
    }

    /// <summary>An alias containing parent segments and escaping cannot bypass source-cycle detection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CyclicSourceAliasIsRejected()
    {
        using var fixture = new Fixture();
        _ = fixture.Write("first one.xaml", DictionaryMarkup("<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='sub/../first%20one.xaml'/></ResourceDictionary.MergedDictionaries>"));
        ResourceDictionary dictionary = fixture.CreateDictionary();

        var failure = await Assert.That(() => dictionary.Source = new("first%20one.xaml", UriKind.Relative)).Throws<XamlParseException>();
        bool cycleDetected = false;
        for (Exception? error = failure; error is not null; error = error.InnerException)
        {
            cycleDetected |= error is InvalidOperationException && error.Message == "Resource dictionary sources contain a cycle.";
        }

        await Assert.That(cycleDetected).IsTrue();
    }

    /// <summary>The same file may be loaded again after a sibling source has finished.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedSiblingSourcesAreNotCycles()
    {
        using var fixture = new Fixture();
        _ = fixture.Write("shared.xaml", DictionaryMarkup(BrushMarkup));
        _ = fixture.Write("outer.xaml", DictionaryMarkup(
            "<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='shared.xaml'/>" +
            "<ResourceDictionary Source='./shared.xaml'/></ResourceDictionary.MergedDictionaries>"));
        ResourceDictionary dictionary = fixture.CreateDictionary();

        dictionary.Source = new("outer.xaml", UriKind.Relative);

        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(SiblingCount);
        await Assert.That(dictionary.Contains(ValueKey)).IsTrue();
    }

    /// <summary>A failed source visit is released so the same URI can be retried.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedSourceCanBeRetriedWithTheSameUri()
    {
        using var fixture = new Fixture();
        ResourceDictionary dictionary = fixture.CreateDictionary();
        var source = new Uri("retry.xaml", UriKind.Relative);

        await Assert.That(() => dictionary.Source = source).Throws<WebException>();
        _ = fixture.Write("retry.xaml", DictionaryMarkup(BrushMarkup));
        dictionary.Source = source;

        await Assert.That(dictionary.Contains(ValueKey)).IsTrue();
    }

    /// <summary>Wraps entries in a presentation resource dictionary.</summary>
    /// <param name="contents">The dictionary entries.</param>
    /// <returns>The XAML document.</returns>
    private static string DictionaryMarkup(string contents) => $"<ResourceDictionary xmlns='{Presentation}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>{contents}</ResourceDictionary>";

    /// <summary>Creates isolated loose files and restrictive dictionary instances.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The test-owned directory.</summary>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), $"rpf-dictionary-{Guid.NewGuid():N}");

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        public Fixture() => _ = Directory.CreateDirectory(_directory);

        /// <summary>Deletes the test-owned files.</summary>
        public void Dispose() => Directory.Delete(_directory, true);

        /// <summary>Writes a XAML document.</summary>
        /// <param name="name">The file name relative to the fixture.</param>
        /// <param name="markup">The XAML content.</param>
        /// <returns>The absolute file URI.</returns>
        public Uri Write(string name, string markup)
        {
            string path = Path.Combine(_directory, name);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, markup);
            return new(path);
        }

        /// <summary>Creates a dictionary with loose-file restrictive provenance.</summary>
        /// <returns>The resource dictionary of the loaded page.</returns>
        public ResourceDictionary CreateDictionary()
        {
            _ = Write("page.xaml", $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
            var page = new PageContent { Source = new("page.xaml", UriKind.Relative) };
            ((IUriContext)page).BaseUri = new(Path.Combine(_directory, "container.xaml"));
            return page.GetPageRoot(false).Resources;
        }
    }
}

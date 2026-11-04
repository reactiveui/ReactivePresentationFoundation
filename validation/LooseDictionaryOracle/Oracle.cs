// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Characterizes source-backed dictionaries through genuine WPF loose document loading.</summary>
[NotInParallel]
public sealed class Oracle
{
    /// <summary>The presentation namespace.</summary>
    private const string Ns = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The XAML namespace.</summary>
    private const string X = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The merged brush key.</summary>
    private const string BrushKey = "brush";

    /// <summary>The unsafe provider key.</summary>
    private const string ProviderKey = "provider";

    /// <summary>Checks nested resolution, replacement, failure state and restrictive filtering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-dictionary-oracle-{Guid.NewGuid():N}");
        await WriteFixtureAsync(directory);
        var reference = new DocumentReference { Source = new(Path.Combine(directory, "document.xaml")) };
        var page = reference.GetDocument(false)!.Pages[0].GetPageRoot(false);
        var canvas = (System.Windows.Controls.Canvas)page.Children[0];
        await Assert.That(((SolidColorBrush)canvas.Background).Color).IsEqualTo(Colors.Red);
        var dictionary = page.Resources;
        dictionary.Source = new("next.xaml", UriKind.Relative);
        await Assert.That(dictionary.Contains(BrushKey)).IsFalse();
        await Assert.That(dictionary.Contains("next")).IsTrue();
        foreach (var name in new[] { "missing.xaml", "wrong.xaml", "malformed.xaml" })
        {
            await AssertFailedSourceAsync(dictionary, directory, name);
        }

        dictionary.Source = new("unsafe.xaml", UriKind.Relative);
        await Assert.That(dictionary.Contains(ProviderKey)).IsFalse();
        await Assert.That(dictionary.Contains("safe")).IsTrue();

        // WPF retains the malformed source stream until this isolated test process exits.
        // Each run owns a fresh temporary directory, so reruns never touch an earlier fixture.
    }

    /// <summary>Implicit and lazily created page resources do not inherit explicit dictionary restrictions.</summary>
    /// <param name="resourceMarkup">The page's resource property markup.</param>
    /// <param name="isExplicit">Whether the page contains an explicit dictionary object.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<FixedPage.Resources><SolidColorBrush x:Key='brush' Color='Red'/></FixedPage.Resources>", false)]
    [Arguments("", false)]
    [Arguments("<FixedPage.Resources><ResourceDictionary/></FixedPage.Resources>", true)]
    public async Task PageResourceDictionarySourcePolicy(string resourceMarkup, bool isExplicit)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-resource-policy-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var pagePath = Path.Combine(directory, "page.xaml");
            var dictionaryPath = Path.Combine(directory, "dictionary.xaml");
            await File.WriteAllTextAsync(pagePath, $"<FixedPage xmlns='{Ns}' xmlns:x='{X}' Width='12' Height='13'>{resourceMarkup}</FixedPage>");
            await File.WriteAllTextAsync(dictionaryPath, $"<ResourceDictionary xmlns='{Ns}' xmlns:x='{X}'><ObjectDataProvider x:Key='provider'/></ResourceDictionary>");
            var content = new PageContent { Source = new(pagePath) };
            var dictionary = content.GetPageRoot(false).Resources;
            var unsafeProperty = typeof(ResourceDictionary).GetProperty("IsUnsafe", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            await Assert.That((bool)unsafeProperty.GetValue(dictionary)!).IsEqualTo(isExplicit);
            await Assert.That(((IUriContext)dictionary).BaseUri).IsEqualTo(isExplicit ? new Uri(pagePath) : null);
            dictionary.Source = new(dictionaryPath);
            await Assert.That(dictionary.Contains(ProviderKey)).IsEqualTo(!isExplicit);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>Creates each source used by the isolated oracle.</summary>
    /// <param name="directory">The fresh fixture directory.</param>
    /// <returns>The file write task.</returns>
    private static async Task WriteFixtureAsync(string directory)
    {
        _ = Directory.CreateDirectory(Path.Combine(directory, "sub"));
        await File.WriteAllTextAsync(
            Path.Combine(directory, "sub/inner.xaml"),
            $"<ResourceDictionary xmlns='{Ns}' xmlns:x='{X}'><SolidColorBrush x:Key='brush' Color='Red'/></ResourceDictionary>");
        await File.WriteAllTextAsync(Path.Combine(directory, "outer.xaml"), $"""
            <ResourceDictionary xmlns='{Ns}'><ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source='sub/inner.xaml'/></ResourceDictionary.MergedDictionaries></ResourceDictionary>
            """);
        await File.WriteAllTextAsync(Path.Combine(directory, "document.xaml"), $"<FixedDocument xmlns='{Ns}'><PageContent Source='page.xaml'/></FixedDocument>");
        await File.WriteAllTextAsync(Path.Combine(directory, "page.xaml"), $$"""
            <FixedPage xmlns='{{Ns}}' Width='12' Height='13'><FixedPage.Resources>
            <ResourceDictionary Source='outer.xaml'/></FixedPage.Resources><Canvas Background='{StaticResource brush}'/></FixedPage>
            """);
        await File.WriteAllTextAsync(
            Path.Combine(directory, "next.xaml"),
            $"<ResourceDictionary xmlns='{Ns}' xmlns:x='{X}'><SolidColorBrush x:Key='next' Color='Blue'/></ResourceDictionary>");
        await File.WriteAllTextAsync(Path.Combine(directory, "wrong.xaml"), $"<Canvas xmlns='{Ns}'/>");
        await File.WriteAllTextAsync(Path.Combine(directory, "malformed.xaml"), "<ResourceDictionary");
        await File.WriteAllTextAsync(Path.Combine(directory, "unsafe.xaml"), $"""
            <ResourceDictionary xmlns='{Ns}' xmlns:x='{X}'><ObjectDataProvider x:Key='provider'/>
            <SolidColorBrush x:Key='safe' Color='Green'/></ResourceDictionary>
            """);
    }

    /// <summary>Checks failed assignment mutation ordering and retained resources.</summary>
    /// <param name="dictionary">The restrictive source-backed dictionary.</param>
    /// <param name="directory">The fixture directory.</param>
    /// <param name="name">The attempted source.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFailedSourceAsync(ResourceDictionary dictionary, string directory, string name)
    {
        dictionary.Source = new("outer.xaml", UriKind.Relative);
        dictionary["local"] = "local-value";
        var previousMerged = dictionary.MergedDictionaries[0];
        var previousBase = ((IUriContext)dictionary).BaseUri;
        Exception? failure = null;
        try
        {
            dictionary.Source = new(name, UriKind.Relative);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsNotNull();
        await AssertFailureChainAsync(failure!, directory, name);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(previousMerged);
        await Assert.That(((IUriContext)dictionary).BaseUri).IsEqualTo(previousBase);
        await Assert.That(dictionary.Contains("local")).IsFalse();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
        await Assert.That(dictionary.Contains(BrushKey)).IsTrue();
        await Assert.That(dictionary.Source).IsEqualTo(new(name, UriKind.Relative));
    }

    /// <summary>Checks exact exception types, nesting and request status.</summary>
    /// <param name="failure">The observed failure.</param>
    /// <param name="directory">The fixture directory.</param>
    /// <param name="name">The attempted source.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFailureChainAsync(Exception failure, string directory, string name)
    {
        switch (name)
        {
            case "missing.xaml":
            {
                var outer = await Assert.That(failure).IsTypeOf<WebException>();
                await Assert.That(outer!.Status).IsEqualTo(WebExceptionStatus.UnknownError);
                var inner = await Assert.That(outer.InnerException).IsTypeOf<WebException>();
                await Assert.That(inner!.Status).IsEqualTo(WebExceptionStatus.ConnectFailure);
                var missing = await Assert.That(inner.InnerException).IsTypeOf<FileNotFoundException>();
                await Assert.That(missing!.InnerException).IsNull();
                await Assert.That(missing.FileName).IsEqualTo(Path.Combine(directory, name));
                break;
            }

            case "wrong.xaml":
            {
                var invalid = await Assert.That(failure).IsTypeOf<InvalidOperationException>();
                await Assert.That(invalid!.InnerException).IsNull();
                break;
            }

            case "malformed.xaml":
            {
                var parse = await Assert.That(failure).IsTypeOf<XamlParseException>();
                var xml = await Assert.That(parse!.InnerException).IsTypeOf<XmlException>();
                await Assert.That(xml!.InnerException).IsNull();
                break;
            }
        }
    }
}

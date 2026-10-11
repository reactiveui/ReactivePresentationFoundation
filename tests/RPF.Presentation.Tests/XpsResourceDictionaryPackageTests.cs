// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks XPS resource dictionary loading against seeded-schema WPF.</summary>
[NotInParallel]
public sealed class XpsResourceDictionaryPackageTests
{
    /// <summary>The fixed-layout XML namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The XPS resource key namespace.</summary>
    private const string KeyNamespace = "http://schemas.microsoft.com/xps/2005/06/resourcedictionary-key";

    /// <summary>The first dictionary part name.</summary>
    private const string DictionaryName = "resources.xaml";

    /// <summary>The replacement dictionary part name.</summary>
    private const string ReplacementName = "replacement.xaml";

    /// <summary>The shared brush resource key.</summary>
    private const string BrushKey = "brush";

    /// <summary>The replacement brush resource key.</summary>
    private const string SecondKey = "second";

    /// <summary>The key used by an existing merged dictionary.</summary>
    private const string MergedKey = "merged";

    /// <summary>An external dictionary containing a brush.</summary>
    private const string DictionaryMarkup = $"<ResourceDictionary xmlns='{FixedNamespace}' xmlns:x='{KeyNamespace}'><SolidColorBrush x:Key='brush' Color='#FF112233'/></ResourceDictionary>";

    /// <summary>A replacement dictionary containing a differently keyed brush.</summary>
    private const string ReplacementMarkup = $"<ResourceDictionary xmlns='{FixedNamespace}' xmlns:x='{KeyNamespace}'><SolidColorBrush x:Key='second' Color='#FF445566'/></ResourceDictionary>";

    /// <summary>Only an explicitly loaded dictionary receives the XPS base and restrictive flag.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitDictionaryReceivesXpsProvenance()
    {
        const string start = $"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'>";
        using var implicitFixture = new XpsFixedPageMaterializerTests.Fixture($"{start}</FixedPage>");
        using var explicitFixture = new XpsFixedPageMaterializerTests.Fixture(
            $"{start}<FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
        var implicitDictionary = implicitFixture.Load().Resources;
        var explicitDictionary = explicitFixture.Load().Resources;
        var unsafeProperty = typeof(ResourceDictionary).GetProperty("IsUnsafe", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        await Assert.That((bool)unsafeProperty.GetValue(implicitDictionary)!).IsFalse();
        await Assert.That(((IUriContext)implicitDictionary).BaseUri).IsNull();
        await Assert.That((bool)unsafeProperty.GetValue(explicitDictionary)!).IsTrue();
        await Assert.That(((IUriContext)explicitDictionary).BaseUri).IsEqualTo(explicitFixture.PartPackUri);
    }

    /// <summary>The XPS schema requires a dictionary element inside page resources.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectImplicitResourceEntryIsSchemaInvalid()
    {
        const string page = $"<FixedPage xmlns='{FixedNamespace}' xmlns:x='{KeyNamespace}' Width='100' Height='200' xml:lang='en-US'>" +
            "<FixedPage.Resources><SolidColorBrush x:Key='brush' Color='#FF112233'/></FixedPage.Resources></FixedPage>";
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(page);
        await Assert.That(() => fixture.Load()).Throws<XamlParseException>();
    }

    /// <summary>Restrictive loading filters an unsafe type from a replacement dictionary.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitDictionaryFiltersUnsafeReplacementTypes()
    {
        const string page = $"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>";
        const string markup = "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><ObjectDataProvider x:Key='provider'/>" +
            "<SolidColorBrush x:Key='brush' Color='#FF112233'/></ResourceDictionary>";
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(page);
        fixture.AddDictionary(DictionaryName, markup, false);
        var dictionary = fixture.Load().Resources;
        dictionary.Source = new(DictionaryName, UriKind.Relative);
        await Assert.That(dictionary.Contains("provider")).IsFalse();
        await Assert.That(dictionary.Contains(BrushKey)).IsTrue();
    }

    /// <summary>A page resolves a declared external dictionary and its static brush resource.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclaredDictionarySuppliesStaticResource()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, true);
        var page = fixture.Load();
        var canvas = await Assert.That(page.Children[0]).IsTypeOf<Canvas>();
        var path = await Assert.That(canvas!.Children[0]).IsTypeOf<System.Windows.Shapes.Path>();
        var brush = await Assert.That(page.Resources[BrushKey]).IsTypeOf<SolidColorBrush>();
        await Assert.That(path!.Fill).IsSameReferenceAs(brush);
        await Assert.That(page.Resources.Source).IsEqualTo(new(DictionaryName, UriKind.Relative));
        await Assert.That(page.Resources.MergedDictionaries.Count).IsEqualTo(0);
    }

    /// <summary>A dictionary must be listed as a required resource of its fixed page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UndeclaredDictionaryIsRejected()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, false);
        await Assert.That(() => fixture.Load()).Throws<XamlParseException>();
    }

#if !WPF_REFERENCE
    /// <summary>A failed declared-resource load does not contaminate the next page's resource scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedResourceLoadDoesNotAffectAnotherPackage()
    {
        using var failed = CreateFixture(DictionaryName);
        failed.AddDictionary(DictionaryName, "<ResourceDictionary", true);
        await Assert.That(() => failed.Load()).Throws<XamlParseException>();

        using var successful = CreateFixture(DictionaryName);
        successful.AddDictionary(DictionaryName, DictionaryMarkup, true);
        var page = successful.Load();
        await Assert.That(page.Resources.Contains(BrushKey)).IsTrue();
    }
#endif

    /// <summary>A dictionary part can reference a second dictionary through Source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionarySourceChainResolvesNestedBrush()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, $"<ResourceDictionary xmlns='{FixedNamespace}' Source='{ReplacementName}'/>", true);
        fixture.AddDictionary(ReplacementName, DictionaryMarkup, false);
        var page = fixture.Load();
        await Assert.That(page.Resources.Contains(BrushKey)).IsTrue();
    }

    /// <summary>A nested color profile is fetched even without a page required-resource relationship.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedUnlistedColorProfileReachesPackageLookupAndRestoresContext()
    {
        var context = typeof(Visual).Assembly.GetType("MS.Internal.XpsLoadingContext", true)!
            .GetProperty("ActivePackageUri", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previous = context.GetValue(null);
        var sentinel = new Uri("file:///previous-resource-context.xps");
        context.SetValue(null, sentinel);
        try
        {
            using var fixture = CreateFixture(DictionaryName);
            const string markup = $"<ResourceDictionary xmlns='{FixedNamespace}' xmlns:x='{KeyNamespace}'>" +
                "<SolidColorBrush x:Key='brush' Color='ContextColor profile.icc 1,1,1'/></ResourceDictionary>";
            fixture.AddDictionary(DictionaryName, markup, true);
            var failure = CaptureXamlFailure(() => fixture.Load());
            await Assert.That(failure?.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(failure?.InnerException?.Message).IsEqualTo("Specified part does not exist in the package.");
            await Assert.That(context.GetValue(null)).IsEqualTo(sentinel);
        }
        finally
        {
            context.SetValue(null, previous);
        }
    }

    /// <summary>After page loading, the dictionary can load an unlisted part from the same package.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementOutsidePageLoadDoesNotReuseOldResourceList()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, true);
        fixture.AddDictionary(ReplacementName, ReplacementMarkup, false);
        var dictionary = fixture.Load().Resources;
        dictionary.MergedDictionaries.Add(new ResourceDictionary { [MergedKey] = "prior" });
        dictionary.Source = new(ReplacementName, UriKind.Relative);
        await Assert.That(dictionary.Source).IsEqualTo(new(ReplacementName, UriKind.Relative));
        await Assert.That(dictionary.Contains(BrushKey)).IsFalse();
        await Assert.That(dictionary.Contains(SecondKey)).IsTrue();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(0);
    }

    /// <summary>A replacement can contain an ordinary presentation-namespace XAML dictionary.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementCanUsePresentationNamespace()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, true);
        const string markup = "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><SolidColorBrush x:Key='second' " +
            "Color='#FF445566'/></ResourceDictionary>";
        fixture.AddDictionary(ReplacementName, markup, false);
        var dictionary = fixture.Load().Resources;
        dictionary.Source = new(ReplacementName, UriKind.Relative);
        await Assert.That(dictionary.Contains(SecondKey)).IsTrue();
    }

    /// <summary>A dictionary media type can include a charset parameter on replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementAcceptsDictionaryMimeParameters()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, true);
        fixture.AddDictionary(ReplacementName, ReplacementMarkup, false, "application/vnd.ms-package.xps-resourcedictionary+xml; charset=utf-8");
        var dictionary = fixture.Load().Resources;
        dictionary.Source = new(ReplacementName, UriKind.Relative);
        await Assert.That(dictionary.Contains(SecondKey)).IsTrue();
    }

    /// <summary>A dictionary part whose root is not a dictionary fails after clearing local entries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrongRootReplacementClearsExistingEntries()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, true);
        fixture.AddDictionary(ReplacementName, $"<Canvas xmlns='{FixedNamespace}'/>", false);
        var dictionary = fixture.Load().Resources;
        var replacement = new Uri(ReplacementName, UriKind.Relative);
        await Assert.That(() => dictionary.Source = replacement).Throws<InvalidOperationException>();
        await Assert.That(dictionary.Source).IsSameReferenceAs(replacement);
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>A fixed-page part cannot be used as a resource dictionary replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrongMimeReplacementClearsExistingEntries()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, true);
        fixture.AddPage(ReplacementName, $"<FixedPage xmlns='{FixedNamespace}' Width='1' Height='1' xml:lang='en-US'/>");
        var dictionary = fixture.Load().Resources;
        var replacement = new Uri(ReplacementName, UriKind.Relative);
        await Assert.That(() => dictionary.Source = replacement).Throws<InvalidOperationException>();
        await Assert.That(dictionary.Source).IsSameReferenceAs(replacement);
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Null and empty Source are rejected before existing resources are cleared.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidEmptySourceLeavesExistingResources()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, true);
        var dictionary = fixture.Load().Resources;
        await Assert.That(() => dictionary.Source = null!).Throws<ArgumentException>();
        await Assert.That(() => dictionary.Source = new(string.Empty, UriKind.Relative)).Throws<ArgumentException>();
        await Assert.That(dictionary.Source).IsEqualTo(new(DictionaryName, UriKind.Relative));
        await Assert.That(dictionary.Contains(BrushKey)).IsTrue();
    }

    /// <summary>A failed nonempty Source replacement records the URI and clears local resources.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedReplacementUpdatesSourceAndClearsEntries()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, true);
        var dictionary = fixture.Load().Resources;
        var merged = new ResourceDictionary { [MergedKey] = "prior" };
        dictionary.MergedDictionaries.Add(merged);
        var missing = new Uri("missing.xaml", UriKind.Relative);
        await Assert.That(() => dictionary.Source = missing).Throws<InvalidOperationException>();
        await Assert.That(dictionary.Source).IsSameReferenceAs(missing);
        await Assert.That(dictionary.Contains(BrushKey)).IsFalse();
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
        await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
        await Assert.That(dictionary.Contains(MergedKey)).IsTrue();
    }

    /// <summary>After loading, an external Source cannot cross the originating package boundary.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementCannotEscapePackage()
    {
        using var fixture = CreateFixture(DictionaryName);
        fixture.AddDictionary(DictionaryName, DictionaryMarkup, true);
        var dictionary = fixture.Load().Resources;
        var external = new Uri("https://outside.test/resources.xaml");
        await Assert.That(() => dictionary.Source = external).Throws<FileFormatException>();
        await Assert.That(dictionary.Source).IsSameReferenceAs(external);
        await Assert.That(dictionary.Contains(BrushKey)).IsFalse();
    }

    /// <summary>Creates a fixed page using a source-backed resource dictionary.</summary>
    /// <param name="source">The dictionary's relative URI.</param>
    /// <returns>The registered package fixture.</returns>
    private static XpsFixedPageMaterializerTests.Fixture CreateFixture(string source)
    {
        var markup = $$"""
            <FixedPage xmlns="{{FixedNamespace}}" Width="100" Height="200" xml:lang="en-US">
              <FixedPage.Resources><ResourceDictionary Source="{{source}}"/></FixedPage.Resources>
              <Canvas><Path Data="M 0,0 L 10,0 10,10 Z" Fill="{StaticResource brush}"/></Canvas>
            </FixedPage>
            """;
        return new(markup);
    }

    /// <summary>Captures a XAML load failure.</summary>
    /// <param name="action">The operation under test.</param>
    /// <returns>The XAML error, if present.</returns>
    private static XamlParseException? CaptureXamlFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (XamlParseException exception)
        {
            return exception;
        }
    }
}

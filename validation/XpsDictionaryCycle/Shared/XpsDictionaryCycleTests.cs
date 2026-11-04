// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks the RPF policy that rejects recursive package dictionary sources.</summary>
[NotInParallel]
public sealed class XpsDictionaryCycleTests
{
    /// <summary>The XPS fixed-layout namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The XPS resource dictionary key namespace.</summary>
    private const string KeyNamespace = "http://schemas.microsoft.com/xps/2005/06/resourcedictionary-key";

    /// <summary>The first source part name.</summary>
    private const string FirstName = "first.xaml";

    /// <summary>The second source part name.</summary>
    private const string SecondName = "second.xaml";

    /// <summary>The non-cyclic source part name.</summary>
    private const string SafeName = "safe.xaml";

    /// <summary>The valid brush key.</summary>
    private const string BrushKey = "brush";

    /// <summary>A source containing a valid brush.</summary>
    private const string SafeMarkup = $"<ResourceDictionary xmlns='{FixedNamespace}' xmlns:x='{KeyNamespace}'><SolidColorBrush x:Key='brush' Color='#FF112233'/></ResourceDictionary>";

    /// <summary>The cycle diagnostic chosen for RPF.</summary>
    private const string CycleMessage = "Resource dictionary sources contain a cycle.";

    /// <summary>A dictionary that directly references itself is rejected and a later load succeeds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelfReferenceIsRejectedAndDoesNotPoisonLaterLoad()
    {
        using var fixture = new Fixture((FirstName, SourceMarkup(FirstName)), (SafeName, SafeMarkup));
        var dictionary = fixture.Load().Resources;
        dictionary["stale"] = "value";
        var source = new Uri(FirstName, UriKind.Relative);
        var error = CaptureException(() => dictionary.Source = source);
        await AssertCycleFailure(error);
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        dictionary.Source = new(SafeName, UriKind.Relative);
        await Assert.That(dictionary.Contains(BrushKey)).IsTrue();
    }

    /// <summary>Two dictionaries whose sources point to one another are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoPartCycleIsRejected()
    {
        using var fixture = new Fixture((FirstName, SourceMarkup(SecondName)), (SecondName, SourceMarkup(FirstName)));
        var dictionary = fixture.Load().Resources;
        var error = CaptureException(() => dictionary.Source = new(FirstName, UriKind.Relative));
        await AssertCycleFailure(error);
    }

    /// <summary>Sequential loads of an acyclic chain do not retain stale cycle state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedAcyclicChainLoadsSucceed()
    {
        using var fixture = new Fixture((FirstName, SourceMarkup(SafeName)), (SafeName, SafeMarkup));
        var dictionary = fixture.Load().Resources;
        dictionary.Source = new(FirstName, UriKind.Relative);
        await Assert.That(dictionary.Contains(BrushKey)).IsTrue();
        dictionary.Source = new(FirstName, UriKind.Relative);
        await Assert.That(dictionary.Contains(BrushKey)).IsTrue();
    }

    /// <summary>Creates a dictionary that delegates to another source.</summary>
    /// <param name="source">The relative dictionary URI.</param>
    /// <returns>The XAML markup.</returns>
    private static string SourceMarkup(string source) => $"<ResourceDictionary xmlns='{FixedNamespace}' Source='{source}'/>";

    /// <summary>Captures a load failure for inspection.</summary>
    /// <param name="action">The load operation.</param>
    /// <returns>The exception, or null if no error occurs.</returns>
    private static Exception? CaptureException(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Checks the cycle guard's exception through the XAML wrapper.</summary>
    /// <param name="error">The failure returned by a source assignment.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertCycleFailure(Exception? error)
    {
        await Assert.That(error).IsTypeOf<XamlParseException>();
        var inner = error!;
        while (inner.InnerException is not null)
        {
            inner = inner.InnerException;
        }

        await Assert.That(inner).IsTypeOf<InvalidOperationException>();
        await Assert.That(inner.Message).IsEqualTo(CycleMessage);
    }

    /// <summary>Owns a read-only package so ZIP update-mode locks cannot mask recursion.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The fixed page's path.</summary>
        private static readonly Uri PagePart = new("/Pages/page.fpage", UriKind.Relative);

        /// <summary>The source package URI.</summary>
        private readonly Uri _packageUri = new($"file:///cycle-{Guid.NewGuid():N}.xps");

        /// <summary>The read-only backing stream.</summary>
        private readonly MemoryStream _bytes;

        /// <summary>The registered package.</summary>
        private readonly Package _package;

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="dictionaries">The resource parts and their markup.</param>
        public Fixture(params (string Name, string Markup)[] dictionaries)
        {
            using var output = new MemoryStream();
            using (var package = Package.Open(output, FileMode.Create, FileAccess.ReadWrite))
            {
                WritePart(
                    package,
                    PagePart,
                    "application/vnd.ms-package.xps-fixedpage+xml",
                    $"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
                foreach (var (name, markup) in dictionaries)
                {
                    WritePart(package, new($"/Pages/{name}", UriKind.Relative), "application/vnd.ms-package.xps-resourcedictionary+xml", markup);
                }
            }

            _bytes = new(output.ToArray(), false);
            _package = Package.Open(_bytes, FileMode.Open, FileAccess.Read);
            PackageStore.AddPackage(_packageUri, _package);
        }

        /// <summary>Loads the page through its public source API.</summary>
        /// <returns>The materialized page.</returns>
        public FixedPage Load() => new PageContent { Source = PackUriHelper.Create(_packageUri, PagePart) }.GetPageRoot(false);

        /// <summary>Removes registration and closes the package.</summary>
        public void Dispose()
        {
            PackageStore.RemovePackage(_packageUri);
            _package.Close();
            _bytes.Dispose();
        }

        /// <summary>Writes a package part.</summary>
        /// <param name="package">The writable package.</param>
        /// <param name="uri">The part URI.</param>
        /// <param name="type">The part MIME type.</param>
        /// <param name="markup">The part markup.</param>
        private static void WritePart(Package package, Uri uri, string type, string markup)
        {
            using var writer = new StreamWriter(package.CreatePart(uri, type).GetStream());
            writer.Write(markup);
        }
    }
}

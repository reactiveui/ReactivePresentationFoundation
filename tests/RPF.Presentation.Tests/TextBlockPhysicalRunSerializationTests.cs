// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Compression;
using System.Text;
using System.Windows.Documents;
using System.Xml.Linq;

namespace RPF.Presentation.Tests;

/// <summary>Checks physical serialization without materializing a retained parent's effective Text cache.</summary>
public sealed class TextBlockPhysicalRunSerializationTests
{
    /// <summary>The XAML serialization route.</summary>
    private const int XamlFormat = 1;

    /// <summary>The XAML package serialization route.</summary>
    private const int PackageFormat = 3;

    /// <summary>Saves physical content while preserving actual nested structure and effective cache state.</summary>
    /// <param name="format">The supported native serialization route.</param>
    /// <param name="cached">Whether the parent was effectively read before saving.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task SavingRetainedPhysicalContentDoesNotCacheParentText(
        [Matrix(0, 1, 2, 3)] int format,
        [Matrix(false, true)] bool cached)
    {
        var fixture = await TextBlockPhysicalRunDetachTests.CreateRetainedChild();
        if (cached)
        {
            await Assert.That(fixture.Source.Text).IsEqualTo("abcd");
        }

        string[] formats = [DataFormats.Text, DataFormats.Xaml, DataFormats.Rtf, DataFormats.XamlPackage];
        await using var stream = new MemoryStream();
        new TextRange(fixture.Document.ContentStart, fixture.Document.ContentEnd).Save(stream, formats[format]);
        stream.Position = 0;
        if (format is XamlFormat or PackageFormat)
        {
            await Assert.That(ContainsNestedRun(ReadXaml(stream, format))).IsTrue();
        }
        else
        {
            var restored = new FlowDocument();
            new TextRange(restored.ContentStart, restored.ContentEnd).Load(stream, formats[format]);
            await Assert.That(new TextRange(restored.ContentStart, restored.ContentEnd).Text).IsEqualTo("abcd\r\n");
        }

        fixture.Child.ContentStart.InsertTextInRun("!");
        await Assert.That(fixture.Source.Text).IsEqualTo(cached ? "abcd" : "a!bcd");
        await Assert.That(new TextRange(fixture.Document.ContentStart, fixture.Document.ContentEnd).Text).IsEqualTo("a!bcd\r\n");
    }

    /// <summary>Reads the actual emitted XAML document part.</summary>
    /// <param name="stream">The saved XAML or package bytes.</param>
    /// <param name="format">The serialization route.</param>
    /// <returns>The raw XAML.</returns>
    private static string ReadXaml(MemoryStream stream, int format)
    {
        if (format != PackageFormat)
        {
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, true);
        using var part = archive.GetEntry("Xaml/Document.xaml")!.Open();
        using var reader = new StreamReader(part, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>Recognizes the actual interrupted Run container structure.</summary>
    /// <param name="xaml">The serialized physical tree.</param>
    /// <returns>Whether a physical Run remains nested inside another Run.</returns>
    private static bool ContainsNestedRun(string xaml)
    {
        var document = XDocument.Parse(xaml);
        foreach (var element in document.Descendants())
        {
            if (element.Name.LocalName == nameof(Run) && element.Parent?.Name.LocalName == nameof(Run))
            {
                return true;
            }
        }

        return false;
    }
}

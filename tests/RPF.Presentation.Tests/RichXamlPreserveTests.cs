// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Compression;
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the preserveTextElements flag and the table support of the XAML and XAML package formats.</summary>
public sealed class RichXamlPreserveTests
{
    /// <summary>The namespace declaration a preserved custom element carries.</summary>
    private const string CustomNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The number of columns and rows of the table fixture.</summary>
    private const int Pair = 2;

    /// <summary>The name of the custom element type.</summary>
    private const string CustomName = "PreservedRun";

    /// <summary>The width in pixels of the first fixture column.</summary>
    private const double FirstColumn = 80;

    /// <summary>The width in pixels of the second fixture column.</summary>
    private const double SecondColumn = 40;

    /// <summary>Verifies custom text elements are reduced to their standard base type without the flag.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReducesCustomElementsWithoutTheFlag()
    {
        var xaml = SaveXaml(CreateDocument(), false);
        await Assert.That(xaml).Contains("<Run");
        await Assert.That(xaml).DoesNotContain(CustomName);
        await Assert.That(xaml).DoesNotContain("clr-namespace");
    }

    /// <summary>Verifies custom text elements keep their own name and namespace with the flag.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreservesCustomElementsWithTheFlag()
    {
        var xaml = SaveXaml(CreateDocument(), true);
        await Assert.That(xaml).Contains($"<RPF.Presentation.Tests:{CustomName}");
        await Assert.That(xaml).Contains(CustomNamespace);
        await Assert.That(xaml).Contains("Custom");
    }

    /// <summary>Verifies the package format honors the flag as well.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PackageHonorsTheFlag()
    {
        var plain = ReadPackageDocument(CreateDocument(), false);
        var kept = ReadPackageDocument(CreateDocument(), true);
        await Assert.That(plain).DoesNotContain(CustomName);
        await Assert.That(kept).Contains(CustomName);
    }

    /// <summary>Verifies the plain overload behaves like the flag being false.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SaveWithoutFlagDoesNotPreserve()
    {
        var document = CreateDocument();
        await using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.Xaml);
        await Assert.That(Encoding.UTF8.GetString(stream.ToArray())).DoesNotContain(CustomName);
    }

    /// <summary>Verifies a table survives a XAML round trip.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TableSurvivesXamlRoundTrip()
    {
        var source = CreateTableDocument();
        await using var stream = new MemoryStream();
        new TextRange(source.ContentStart, source.ContentEnd).Save(stream, DataFormats.Xaml);
        stream.Position = 0;
        FlowDocument restored = new();
        new TextRange(restored.ContentStart, restored.ContentEnd).Load(stream, DataFormats.Xaml);
        await AssertTable(restored);
    }

    /// <summary>Verifies a table survives a XAML package round trip.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TableSurvivesXamlPackageRoundTrip()
    {
        var source = CreateTableDocument();
        await using var stream = new MemoryStream();
        new TextRange(source.ContentStart, source.ContentEnd).Save(stream, DataFormats.XamlPackage);
        stream.Position = 0;
        FlowDocument restored = new();
        new TextRange(restored.ContentStart, restored.ContentEnd).Load(stream, DataFormats.XamlPackage);
        await AssertTable(restored);
    }

    /// <summary>Verifies saving a whole document carries tables in the RTF and XAML formats.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SavingKeepsTables()
    {
        var source = CreateTableDocument();
        await using var stream = new MemoryStream();
        new TextRange(source.ContentStart, source.ContentEnd).Save(stream, DataFormats.Rtf);
        await Assert.That(Encoding.ASCII.GetString(stream.ToArray())).Contains(@"\trowd");
        await Assert.That(SaveXaml(source, false)).Contains("<TableCell");
    }

    /// <summary>Verifies the whole-document XAML starts with the section wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WholeDocumentIsWrappedInSection()
    {
        var xaml = SaveXaml(CreateDocument(), false);
        await Assert.That(xaml).StartsWith("<Section");
    }

    /// <summary>Verifies the structure restored from a table document.</summary>
    /// <param name="restored">The restored document.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertTable(FlowDocument restored)
    {
        var table = (Table)restored.Blocks[0];
        var rows = table.RowGroups[0].Rows;
        await Assert.That(table.Columns.Count).IsEqualTo(Pair);
        await Assert.That(table.Columns[0].Width.Value).IsEqualTo(FirstColumn);
        await Assert.That(rows[0].Cells[0].ColumnSpan).IsEqualTo(Pair);
        await Assert.That(rows[1].Cells.Count).IsEqualTo(Pair);
        await Assert.That(new TextRange(restored.ContentStart, restored.ContentEnd).Text).IsEqualTo("Head\r\nL\r\nR\r\n");
    }

    /// <summary>Creates a document with a custom run.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument CreateDocument() => new(new Paragraph(new PreservedRun("Custom")));

    /// <summary>Creates a document with a two-column table.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument CreateTableDocument()
    {
        Table table = new();
        table.Columns.Add(new() { Width = new(FirstColumn) });
        table.Columns.Add(new() { Width = new(SecondColumn) });
        TableRowGroup group = new();
        table.RowGroups.Add(group);
        TableRow head = new();
        head.Cells.Add(new(new Paragraph(new Run("Head"))) { ColumnSpan = Pair });
        TableRow body = new();
        body.Cells.Add(new(new Paragraph(new Run("L"))));
        body.Cells.Add(new(new Paragraph(new Run("R"))));
        group.Rows.Add(head);
        group.Rows.Add(body);
        return new(table);
    }

    /// <summary>Serializes a document as XAML.</summary>
    /// <param name="document">The document.</param>
    /// <param name="preserve">The preserveTextElements flag.</param>
    /// <returns>The XAML text.</returns>
    private static string SaveXaml(FlowDocument document, bool preserve)
    {
        using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.Xaml, preserve);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>Serializes a document as a XAML package and returns the XAML of its main part.</summary>
    /// <param name="document">The document.</param>
    /// <param name="preserve">The preserveTextElements flag.</param>
    /// <returns>The XAML text.</returns>
    private static string ReadPackageDocument(FlowDocument document, bool preserve)
    {
        using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.XamlPackage, preserve);
        stream.Position = 0;
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
            return reader.ReadToEnd();
        }

        throw new InvalidOperationException("The package has no XAML part.");
    }
}

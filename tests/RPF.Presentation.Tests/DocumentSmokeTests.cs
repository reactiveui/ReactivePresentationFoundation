// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;

namespace DocumentAot;

/// <summary>Validates direct document and serializer calls in the presentation assembly.</summary>
public sealed class DocumentSmokeTests
{
    /// <summary>The first page width.</summary>
    private const double FirstWidth = 120;

    /// <summary>The first page height.</summary>
    private const double FirstHeight = 240;

    /// <summary>The second page width.</summary>
    private const double SecondWidth = 360;

    /// <summary>The second page height.</summary>
    private const double SecondHeight = 480;

    /// <summary>The sequence length.</summary>
    private const int ExpectedPageCount = 2;

    /// <summary>Verifies inline page identity and bounds through the fixed document paginator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FixedDocumentPreservesInlinePage()
    {
        var page = new FixedPage { Width = FirstWidth, Height = FirstHeight };
        var content = new PageContent { Child = page };
        var document = new FixedDocument();
        _ = document.Pages.Add(content);
        var paginator = document.DocumentPaginator;
        var result = paginator.GetPage(0);
        var source = paginator.Source;
        var count = paginator.PageCount;
        var visual = result.Visual;
        var size = result.Size;
        var missing = paginator.GetPage(1);

        await Assert.That(content.GetPageRoot(false)).IsSameReferenceAs(page);
        await Assert.That(source).IsSameReferenceAs(document);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(visual).IsSameReferenceAs(page);
        await Assert.That(size).IsEqualTo(new(FirstWidth, FirstHeight));
        await Assert.That(missing).IsSameReferenceAs(DocumentPage.Missing);
    }

    /// <summary>Verifies sequence pagination crosses inline document boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FixedDocumentSequencePreservesDocumentOrder()
    {
        var first = new FixedPage { Width = FirstWidth, Height = FirstHeight };
        var second = new FixedPage { Width = SecondWidth, Height = SecondHeight };
        var sequence = new FixedDocumentSequence();
        var firstDocument = new FixedDocument();
        _ = firstDocument.Pages.Add(new PageContent { Child = first });
        var secondDocument = new FixedDocument();
        _ = secondDocument.Pages.Add(new PageContent { Child = second });
        var firstReference = new DocumentReference();
        firstReference.SetDocument(firstDocument);
        var secondReference = new DocumentReference();
        secondReference.SetDocument(secondDocument);
        sequence.References.Add(firstReference);
        sequence.References.Add(secondReference);
        var paginator = sequence.DocumentPaginator;
        var count = paginator.PageCount;
        var firstVisual = paginator.GetPage(0).Visual;
        var secondResult = paginator.GetPage(1);
        var missing = paginator.GetPage(ExpectedPageCount);

        await Assert.That(count).IsEqualTo(ExpectedPageCount);
        await Assert.That(firstVisual).IsSameReferenceAs(first);
        await Assert.That(secondResult.Visual).IsSameReferenceAs(second);
        await Assert.That(secondResult.Size).IsEqualTo(new(SecondWidth, SecondHeight));
        await Assert.That(missing).IsSameReferenceAs(DocumentPage.Missing);
    }

    /// <summary>Verifies descriptor metadata and equality without reflective test discovery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerDescriptorSnapshotsFactoryMetadataAndEquality()
    {
        var first = SerializerDescriptor.CreateFromFactoryInstance(new SmokeSerializerFactory());
        var equal = SerializerDescriptor.CreateFromFactoryInstance(new SmokeSerializerFactory());
        await Assert.That(first.DisplayName).IsEqualTo("AOT serializer");
        await Assert.That(first.ManufacturerName).IsEqualTo("RPF");
        await Assert.That(first.ManufacturerWebsite).IsEqualTo(new("https://example.com/"));
        await Assert.That(first.DefaultFileExtension).IsEqualTo(".aot");
        await Assert.That(first.FactoryInterfaceName).IsEqualTo("DocumentAot.DocumentSmokeTests+SmokeSerializerFactory");
        await Assert.That(first.AssemblyName).Contains("RPF.Presentation.Tests");
        await Assert.That(first.IsLoadable).IsTrue();
        await Assert.That(first.Equals(equal)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(equal.GetHashCode());
    }

    /// <summary>Provides directly instantiated metadata without plugin discovery.</summary>
    private sealed class SmokeSerializerFactory : ISerializerFactory
    {
        /// <inheritdoc/>
        public string DisplayName => "AOT serializer";

        /// <inheritdoc/>
        public string ManufacturerName => "RPF";

        /// <inheritdoc/>
        public Uri ManufacturerWebsite => new("https://example.com/");

        /// <inheritdoc/>
        public string DefaultFileExtension => ".aot";

        /// <inheritdoc/>
        public SerializerWriter CreateSerializerWriter(Stream stream) => throw new NotSupportedException();
    }
}

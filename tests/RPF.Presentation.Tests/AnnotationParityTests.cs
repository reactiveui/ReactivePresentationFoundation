// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Tests the annotation store, helper and paginator types.</summary>
public sealed class AnnotationParityTests
{
    /// <summary>The namespace of the test annotation type.</summary>
    private const string TestNamespace = "http://example.com/annotations";

    /// <summary>Verifies annotations survive a flush and a reload of the stream.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task XmlStreamStoreRoundTripsAnnotations()
    {
        await using var stream = new MemoryStream();
        var annotation = CreateAnnotation();
        using (var store = new XmlStreamStore(stream))
        {
            store.AddAnnotation(annotation);
            store.Flush();
        }

        stream.Position = 0;
        using var reloaded = new XmlStreamStore(stream);
        var loaded = reloaded.GetAnnotation(annotation.Id);

        await Assert.That(loaded).IsNotNull();
        await Assert.That(loaded!.Authors[0]).IsEqualTo("Ada");
        await Assert.That(loaded.AnnotationType.Name).IsEqualTo("Note");
        await Assert.That(loaded.Anchors[0].Name).IsEqualTo("anchor");
        var loadedLocator = (ContentLocator)loaded.Anchors[0].ContentLocators[0];
        await Assert.That(loadedLocator.Parts[0].NameValuePairs["Count"]).IsEqualTo("3");
        await Assert.That(reloaded.GetAnnotations(loadedLocator).Count).IsEqualTo(1);
    }

    /// <summary>Verifies a store reads its stream from the current position, as WPF does, so a written stream that is not rewound has no root element.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task XmlStreamStoreReadsFromTheCurrentPosition()
    {
        await using var stream = new MemoryStream();
        using (var store = new XmlStreamStore(stream))
        {
            store.AddAnnotation(CreateAnnotation());
            store.Flush();
        }

        await Assert.That(stream.Position).IsEqualTo(stream.Length);
        await Assert.That(() => new XmlStreamStore(stream)).ThrowsExactly<System.Xml.XmlException>();
    }

    /// <summary>Verifies deleting an annotation removes it from the store.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DeleteAnnotationRemovesIt()
    {
        using var store = new XmlStreamStore(new MemoryStream());
        var annotation = CreateAnnotation();
        store.AddAnnotation(annotation);

        await Assert.That(store.DeleteAnnotation(annotation.Id)).IsSameReferenceAs(annotation);
        await Assert.That(store.GetAnnotation(annotation.Id)).IsNull();
        await Assert.That(store.DeleteAnnotation(annotation.Id)).IsNull();
    }

    /// <summary>Verifies a disposed store rejects operations.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DisposedStoreThrows()
    {
        var store = new XmlStreamStore(new MemoryStream());
        store.Dispose();

        await Assert.That(store.GetAnnotations).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Verifies elements in unknown namespaces are reported as ignored.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task UnknownNamespacesAreIgnored()
    {
        await using var stream = new MemoryStream(
            ("<anc:Annotations xmlns:anc=\"http://schemas.microsoft.com/windows/annotations/2003/11/core\">"u8
            + "<x:Other xmlns:x=\"http://example.com/other\"/></anc:Annotations>"u8).ToArray());
        using var store = new XmlStreamStore(stream);

        await Assert.That(store.IgnoredNamespaces.Count).IsEqualTo(1);
        await Assert.That(store.GetAnnotations().Count).IsEqualTo(0);
    }

    /// <summary>Verifies the well-known namespaces are exposed.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task WellKnownNamespacesAreExposed()
    {
        await Assert.That(XmlStreamStore.WellKnownNamespaces.Count).IsGreaterThan(0);
    }

    /// <summary>Verifies the helper validates the service.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task HelperValidatesService()
    {
        await Assert.That(static () => AnnotationHelper.ClearHighlightsForSelection(null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Verifies the service lookup rejects a null viewer.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task GetServiceRejectsNullViewer()
    {
        await Assert.That(static () => AnnotationService.GetService((DocumentViewerBase)null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Creates an annotation with an author, an anchor and a locator.</summary>
    /// <returns>The annotation.</returns>
    private static Annotation CreateAnnotation()
    {
        var annotation = new Annotation(new("Note", TestNamespace));
        annotation.Authors.Add("Ada");
        var anchor = new AnnotationResource("anchor");
        var locator = new ContentLocator();
        var part = new ContentLocatorPart(new("Segment", TestNamespace));
        part.NameValuePairs.Add("Count", "3");
        locator.Parts.Add(part);
        anchor.ContentLocators.Add(locator);
        annotation.Anchors.Add(anchor);
        return annotation;
    }
}

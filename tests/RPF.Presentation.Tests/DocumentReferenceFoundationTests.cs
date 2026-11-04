// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies inline document references and explicit source-loading limitations.</summary>
public sealed class DocumentReferenceFoundationTests
{
    /// <summary>Verifies the empty reference and source dependency-property contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyReferenceHasNoDocumentOrSource()
    {
        var reference = new DocumentReference();
        await Assert.That(reference.Source).IsNull();
        await Assert.That(reference.GetDocument(false)).IsNull();
        await Assert.That(reference.GetDocument(true)).IsNull();
        await Assert.That(DocumentReference.SourceProperty.Name).IsEqualTo(nameof(DocumentReference.Source));
        await Assert.That(DocumentReference.SourceProperty.OwnerType).IsEqualTo(typeof(DocumentReference));
        await Assert.That(DocumentReference.SourceProperty.PropertyType).IsEqualTo(typeof(Uri));
        await Assert.That(DocumentReference.SourceProperty.GetMetadata(typeof(DocumentReference)).DefaultValue).IsNull();
        var attribute = typeof(DocumentReference).GetCustomAttribute<UsableDuringInitializationAttribute>();
        await Assert.That(attribute).IsNotNull();
        await Assert.That(attribute!.Usable).IsFalse();
    }

    /// <summary>Verifies replacement, clearing, and precedence over forced source reloads.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitDocumentCanBeReplacedClearedAndForced()
    {
        var reference = new DocumentReference { Source = new("document.xaml", UriKind.Relative) };
        var first = new FixedDocument();
        var second = new FixedDocument();
        reference.SetDocument(first);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(first);
        await Assert.That(reference.GetDocument(true)).IsSameReferenceAs(first);
        await Assert.That(first.Parent).IsNull();
        reference.SetDocument(second);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(second);
        reference.SetDocument(null);
        await Assert.That(() => reference.GetDocument(false)).Throws<NotSupportedException>();
        reference.Source = null;
        await Assert.That(reference.GetDocument(true)).IsNull();
    }

    /// <summary>Verifies URI equality preserves attachment while source changes invalidate it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceChangesInvalidateInlineDocument()
    {
        var reference = new DocumentReference { Source = new("first.xaml", UriKind.Relative) };
        var document = new FixedDocument();
        reference.SetDocument(document);
        reference.SetValue(DocumentReference.SourceProperty, new Uri("first.xaml", UriKind.Relative));
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
        reference.SetValue(DocumentReference.SourceProperty, new Uri("second.xaml", UriKind.Relative));
        await Assert.That(() => reference.GetDocument(false)).Throws<NotSupportedException>();
        await Assert.That(() => reference.GetDocument(true)).Throws<NotSupportedException>();
        reference.SetDocument(document);
        reference.Source = null;
        await Assert.That(reference.GetDocument(false)).IsNull();
    }

    /// <summary>Verifies independent storage of the explicit URI context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BaseUriDoesNotInvalidateInlineDocument()
    {
        var reference = new DocumentReference();
        var document = new FixedDocument();
        var baseUri = new Uri("https://example.test/documents/");
        reference.SetDocument(document);
        ((IUriContext)reference).BaseUri = baseUri;
        await Assert.That(((IUriContext)reference).BaseUri).IsEqualTo(baseUri);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
        ((IUriContext)reference).BaseUri = null;
        await Assert.That(((IUriContext)reference).BaseUri).IsNull();
    }

    /// <summary>Verifies retrieval attaches to the framework-element owner only when requested.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetrievalAttachesDocumentToElementOwner()
    {
        var reference = new DocumentReference();
        var owner = new ContentControl { Content = reference };
        var document = new FixedDocument();
        reference.SetDocument(document);
        await Assert.That(document.Parent).IsNull();
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
        await Assert.That(document.Parent).IsSameReferenceAs(owner);
        await Assert.That(reference.GetDocument(true)).IsSameReferenceAs(document);
    }

    /// <summary>Verifies retrieval also attaches to a nonvisual framework-content owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetrievalAttachesDocumentToContentOwner()
    {
        var reference = new DocumentReference();
        var owner = new ContentOwner();
        owner.Attach(reference);
        var document = new FixedDocument();
        reference.SetDocument(document);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
        await Assert.That(document.Parent).IsSameReferenceAs(owner);
    }

    /// <summary>Verifies retrieval rejects a document owned by another logical parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetrievalRejectsDocumentWithAnotherOwner()
    {
        var document = new FixedDocument();
        var originalOwner = new ContentControl { Content = document };
        var reference = new DocumentReference();
        var referenceOwner = new ContentControl { Content = reference };
        reference.SetDocument(document);
        await Assert.That(() => reference.GetDocument(false)).Throws<InvalidOperationException>();
        await Assert.That(() => reference.GetDocument(true)).Throws<InvalidOperationException>();
        await Assert.That(document.Parent).IsSameReferenceAs(originalOwner);
        await Assert.That(reference.Parent).IsSameReferenceAs(referenceOwner);
    }

    /// <summary>Verifies replacement and clearing preserve previously established logical parents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacingAndClearingLeaveOldDocumentParentUnchanged()
    {
        var reference = new DocumentReference();
        var owner = new ContentControl { Content = reference };
        var original = new FixedDocument();
        var replacement = new FixedDocument();
        reference.SetDocument(original);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(original);
        reference.SetDocument(replacement);
        await Assert.That(original.Parent).IsSameReferenceAs(owner);
        await Assert.That(replacement.Parent).IsNull();
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(replacement);
        reference.SetDocument(null);
        await Assert.That(reference.GetDocument(false)).IsNull();
        await Assert.That(original.Parent).IsSameReferenceAs(owner);
        await Assert.That(replacement.Parent).IsSameReferenceAs(owner);
        reference.SetDocument(replacement);
        reference.Source = new("external.xaml", UriKind.Relative);
        await Assert.That(() => reference.GetDocument(false)).Throws<NotSupportedException>();
        await Assert.That(replacement.Parent).IsSameReferenceAs(owner);
    }

    /// <summary>Exposes protected logical attachment for the nonvisual ownership test.</summary>
    private sealed class ContentOwner : FrameworkContentElement
    {
        /// <summary>Attaches the reference to this owner.</summary>
        /// <param name="reference">The reference.</param>
        internal void Attach(DocumentReference reference) => AddLogicalChild(reference);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Input;
using Fixed = RPF.Presentation.Tests.AnnotationFixedTestHost;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Checks the locators and anchors of annotations of a fixed document through the public API only, so that the same tests run on genuine WPF.</summary>
[NotInParallel]
public sealed class AnnotationFixedContractTests
{
    /// <summary>The value that <see cref="Describe"/> gives for the highlight of all text, as genuine WPF 11 writes it.</summary>
    private const string DumpExpected = "[PageNumber(Value=0;)FixedTextRange(Count=1;Segment0=10,15,42,105;)]";

    /// <summary>A highlight of all the text of a one page fixed document is described by the page number and a fixed text range, with the points that WPF 11 writes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AHighlightOfAllTextHasThePageAndTheLineSegments()
    {
        var (viewer, service, _) = Create(1);
        ApplicationCommands.SelectAll.Execute(null, viewer);

        var highlight = AnnotationHelper.CreateHighlightForSelection(service, "Ada", null!);

        await Assert.That(Describe(highlight)).IsEqualTo(DumpExpected);
    }

    /// <summary>A stored highlight of the first word of a fixed page resolves to a public <see cref="TextAnchor"/>, as in WPF 11.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AStoredHighlightResolvesToATextAnchorOverItsText()
    {
        var (_, service, store) = Create(1);
        var highlight = Fixed.CreateAnnotation(0, Fixed.FirstWord);
        store.AddAnnotation(highlight);

        var info = AnnotationHelper.GetAnchorInfo(service, highlight);

        await Assert.That(info).IsNotNull();
        await Assert.That(info!.ResolvedAnchor?.GetType().FullName).IsEqualTo(typeof(TextAnchor).FullName);
        var anchor = (TextAnchor)info.ResolvedAnchor!;
        await Assert.That(anchor.BoundingStart).IsNotNull();
        await Assert.That(anchor.BoundingEnd).IsNotNull();
        await Assert.That(info.Annotation).IsSameReferenceAs(highlight);
    }

    /// <summary>
    /// The anchors that two queries give for one stored highlight of a fixed page are equal and differ from the anchor of the same text on another page;
    /// as in WPF, the hash code is the identity hash code of the object.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheAnchorsOfOneFixedHighlightAreEqual()
    {
        var (_, service, store) = Create(Fixed.TwoPages);
        var highlight = Fixed.CreateAnnotation(0, Fixed.FirstWord);
        var other = Fixed.CreateAnnotation(1, Fixed.FirstWord);
        store.AddAnnotation(highlight);
        store.AddAnnotation(other);

        var first = (TextAnchor)AnnotationHelper.GetAnchorInfo(service, highlight)!.ResolvedAnchor!;
        var second = (TextAnchor)AnnotationHelper.GetAnchorInfo(service, highlight)!.ResolvedAnchor!;
        var otherAnchor = (TextAnchor)AnnotationHelper.GetAnchorInfo(service, other)!.ResolvedAnchor!;

        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(RuntimeHelpers.GetHashCode(first));
        await Assert.That(first.Equals(otherAnchor)).IsFalse();
        await Assert.That(first.BoundingStart.GetType()).IsEqualTo(otherAnchor.BoundingStart.GetType());
    }

    /// <summary>Hosts a document viewer with the fixed document of the tests and enables a service on it.</summary>
    /// <param name="pages">The number of pages.</param>
    /// <returns>The viewer, the service and its store.</returns>
    private static (DocumentViewer Viewer, AnnotationService Service, XmlStreamStore Store) Create(int pages)
    {
        var viewer = new DocumentViewer { Document = Fixed.CreateDocument(pages) };
        var grid = Fixed.HostViewer(viewer);
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        Fixed.Layout(grid);
        return (viewer, service, store);
    }

    /// <summary>Writes the locators of the first anchor of an annotation as text.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <returns>Each locator in brackets, each part as its name and its items in the order of their names.</returns>
    private static string Describe(Annotation annotation)
    {
        StringBuilder text = new();
        foreach (var locatorBase in annotation.Anchors[0].ContentLocators)
        {
            if (locatorBase is ContentLocatorGroup group)
            {
                foreach (var locator in group.Locators)
                {
                    Append(text, locator);
                }
            }
            else
            {
                Append(text, (ContentLocator)locatorBase);
            }
        }

        return text.ToString();
    }

    /// <summary>Appends a locator to a description.</summary>
    /// <param name="text">The description.</param>
    /// <param name="locator">The locator.</param>
    private static void Append(StringBuilder text, ContentLocator locator)
    {
        _ = text.Append('[');
        foreach (var part in locator.Parts)
        {
            _ = text.Append(part.PartType.Name).Append('(');
            List<string> names = [.. part.NameValuePairs.Keys];
            names.Sort(StringComparer.Ordinal);
            foreach (var name in names)
            {
                _ = text.Append(name).Append('=').Append(part.NameValuePairs[name]).Append(';');
            }

            _ = text.Append(')');
        }

        _ = text.Append(']');
    }
}

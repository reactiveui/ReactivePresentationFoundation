// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Annotations/AnnotationDocumentPaginator.cs.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Anchoring;
using MS.Internal.Annotations.Component;

namespace System.Windows.Annotations;

/// <content>Puts the highlights and the sticky notes of the annotations on the pages.</content>
public sealed partial class AnnotationDocumentPaginator
{
    /// <summary>Measures and arranges an element at its desired size.</summary>
    /// <param name="element">The element.</param>
    private static void Layout(UIElement element)
    {
        element.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        element.Arrange(new(element.DesiredSize));
        element.UpdateLayout();
    }

    /// <summary>Puts the annotations over a page: the page and its annotation components are hosted in an adorner decorator that is the visual of the new page.</summary>
    /// <param name="pageNumber">The page number.</param>
    /// <param name="page">The page of the original paginator.</param>
    /// <returns>The page with the annotations, or the page when it cannot show annotations.</returns>
    private DocumentPage ComposePage(int pageNumber, DocumentPage page)
    {
        AdornerDecorator decorator = new() { FlowDirection = _flowDirection };
        decorator.SetValue(AnnotationService.HighlightLayerProperty, new AnnotationHighlightLayer());
        List<IAttachedAnnotation> attachedAnnotations;
        if (_isFixedContent)
        {
            AnnotationService.SetSubTreeProcessorId(decorator, FixedPageProcessor.Id);
            DocumentPageView view = new() { DocumentPaginator = _originalPaginator, PageNumber = pageNumber };
            decorator.Child = view;
            Layout(decorator);
            attachedAnnotations = [.. _locatorManager.ProcessAnnotations(view)];
        }
        else if (page.Visual is RichTextBox { Document: { } } host)
        {
            Canvas canvas = new() { Width = page.Size.Width, Height = page.Size.Height };
            host.Width = host.RenderSize.Width;
            host.Height = host.RenderSize.Height;
            _ = canvas.Children.Add(host);
            decorator.Child = canvas;
            Layout(decorator);
            attachedAnnotations = FindFlowAnnotations(host);
        }
        else
        {
            return page;
        }

        AnnotationComponentManager manager = new(null);
        foreach (var attachedAnnotation in attachedAnnotations)
        {
            if (attachedAnnotation.AttachmentLevel is not (AttachmentLevel.Unresolved or AttachmentLevel.Incomplete))
            {
                manager.AddAttachedAnnotation(attachedAnnotation, false);
            }
        }

        Layout(decorator);
        return new AnnotatedDocumentPage(decorator, page.Size, page.BleedBox, page.ContentBox);
    }

    /// <summary>Finds the annotations of the flow document whose text is on a page.</summary>
    /// <param name="host">The text box that shows the page, which knows the part of the document it shows.</param>
    /// <returns>The attached annotations, whose parent is the text box.</returns>
    private List<IAttachedAnnotation> FindFlowAnnotations(RichTextBox host)
    {
        List<IAttachedAnnotation> attachedAnnotations = [];
        var document = (FlowDocument)_originalPaginator.Source;
        ContentLocatorPart idPart = new(new("DataId", AnnotationXml.BaseNamespace));
        idPart.NameValuePairs.Add("Value", AnnotationService.FlowDocumentDataId);
        ContentLocator prefix = new();
        prefix.Parts.Add(idPart);
        foreach (var annotation in _annotationStore.GetAnnotations(prefix))
        {
            foreach (var anchor in annotation.Anchors)
            {
                if (FindFlowAnchor(document, prefix, anchor, annotation, host) is { } attached)
                {
                    attachedAnnotations.Add(attached);
                }
            }
        }

        return attachedAnnotations;
    }

    /// <summary>Resolves the first locator of an anchor that resolves to text of a page.</summary>
    /// <param name="document">The flow document.</param>
    /// <param name="prefix">The locator of the document.</param>
    /// <param name="anchor">The anchor.</param>
    /// <param name="annotation">The annotation.</param>
    /// <param name="host">The text box that shows the page.</param>
    /// <returns>The attached annotation, or null.</returns>
    private AttachedAnnotation? FindFlowAnchor(FlowDocument document, ContentLocator prefix, AnnotationResource anchor, Annotation annotation, RichTextBox host)
    {
        var pageStart = -host.HighlightOffset;
        var pageEnd = pageStart + host.Document.PlainText.Length;
        foreach (var locator in anchor.ContentLocators)
        {
            var resolved = _locatorManager.FindAttachedAnchor(document, [prefix], locator, out var level);
            if (level is AttachmentLevel.Unresolved or AttachmentLevel.Incomplete || resolved is not TextAnchor textAnchor)
            {
                continue;
            }

            return FlowPageFilter.IsOnPage(annotation, textAnchor, pageStart, pageEnd) ? new(_locatorManager, annotation, anchor, resolved, level, host) : null;
        }

        return null;
    }

    /// <summary>A page with the annotations over it.</summary>
    /// <param name="visual">The visual of the page with the annotation components.</param>
    /// <param name="pageSize">The size of the page.</param>
    /// <param name="bleedBox">The bleed box of the original page.</param>
    /// <param name="contentBox">The content box of the original page.</param>
    private sealed class AnnotatedDocumentPage(Visual visual, Size pageSize, Rect bleedBox, Rect contentBox) : DocumentPage(visual, pageSize, bleedBox, contentBox);
}

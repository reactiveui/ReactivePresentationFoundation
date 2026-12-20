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
        else if (page.Visual is FrameworkElement content && FlowPageText.TryGetRange(content, out var pageStart, out var pageEnd))
        {
            Canvas canvas = new() { Width = page.Size.Width, Height = page.Size.Height };
            content.Width = content.RenderSize.Width;
            content.Height = content.RenderSize.Height;
            _ = canvas.Children.Add(content);
            decorator.Child = canvas;
            Layout(decorator);
            attachedAnnotations = FindFlowAnnotations(content, pageStart, pageEnd);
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
    /// <param name="content">The content of the page: the text box that shows it, or the element that holds the text box of each column.</param>
    /// <param name="pageStart">The offset of the first character of the page in the text container.</param>
    /// <param name="pageEnd">The offset after the last character of the page.</param>
    /// <returns>The attached annotations, whose parent is the content of the page.</returns>
    private List<IAttachedAnnotation> FindFlowAnnotations(FrameworkElement content, int pageStart, int pageEnd)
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
                if (FindFlowAnchor(new(document, prefix, content, pageStart, pageEnd), anchor, annotation) is { } attached)
                {
                    attachedAnnotations.Add(attached);
                }
            }
        }

        return attachedAnnotations;
    }

    /// <summary>Resolves the first locator of an anchor that resolves to text of a page.</summary>
    /// <param name="page">The page whose text is looked for.</param>
    /// <param name="anchor">The anchor.</param>
    /// <param name="annotation">The annotation.</param>
    /// <returns>The attached annotation, or null.</returns>
    private AttachedAnnotation? FindFlowAnchor(in FlowPageTarget page, AnnotationResource anchor, Annotation annotation)
    {
        foreach (var locator in anchor.ContentLocators)
        {
            // WPF resolves the locators of a page from its page view with the locators of the page as prefixes. A locator group is resolved without the
            // prefixes, from the page view, where the data id of the document is not found, so it stays unresolved and its annotation is not shown.
            if (locator is ContentLocatorGroup)
            {
                continue;
            }

            // The anchor is clamped to the text of the page.
            _locatorManager.SetFlowTargetRange(page.Start, page.End);
            object? resolved;
            AttachmentLevel level;
            try
            {
                resolved = _locatorManager.FindAttachedAnchor(page.Document, [page.Prefix], locator, out level);
            }
            finally
            {
                _locatorManager.ClearFlowTargetRange();
            }

            if (level is AttachmentLevel.Unresolved or AttachmentLevel.Incomplete || resolved is not TextAnchor)
            {
                continue;
            }

            AttachedAnnotation attached = new(_locatorManager, annotation, anchor, resolved, level, page.Content);
            ResolveFullAnchor(page, locator, attached);
            return attached;
        }

        return null;
    }

    /// <summary>Resolves the whole anchor of an attached annotation that was clamped to the text of its page.</summary>
    /// <param name="page">The page of the attached annotation.</param>
    /// <param name="locator">The locator that resolved.</param>
    /// <param name="attached">The attached annotation.</param>
    private void ResolveFullAnchor(in FlowPageTarget page, ContentLocatorBase locator, AttachedAnnotation attached)
    {
        if (attached.AttachmentLevel == AttachmentLevel.Full)
        {
            return;
        }

        _locatorManager.SetClamping(false);
        try
        {
            var full = _locatorManager.FindAttachedAnchor(page.Document, [page.Prefix], locator, out var fullLevel);
            if (fullLevel == AttachmentLevel.Full)
            {
                attached.SetFullyAttachedAnchor(full);
            }
        }
        finally
        {
            _locatorManager.SetClamping(true);
        }
    }

    /// <summary>A page of a flow document whose annotations are looked for.</summary>
    /// <param name="Document">The flow document.</param>
    /// <param name="Prefix">The locator of the document.</param>
    /// <param name="Content">The content of the page, the parent of its attached annotations.</param>
    /// <param name="Start">The offset of the first character of the page in the text container.</param>
    /// <param name="End">The offset after the last character of the page.</param>
    private readonly record struct FlowPageTarget(FlowDocument Document, ContentLocator Prefix, FrameworkElement Content, int Start, int End);

    /// <summary>A page with the annotations over it.</summary>
    /// <param name="visual">The visual of the page with the annotation components.</param>
    /// <param name="pageSize">The size of the page.</param>
    /// <param name="bleedBox">The bleed box of the original page.</param>
    /// <param name="contentBox">The content box of the original page.</param>
    private sealed class AnnotatedDocumentPage(Visual visual, Size pageSize, Rect bleedBox, Rect contentBox) : DocumentPage(visual, pageSize, bleedBox, contentBox);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Annotations/AnnotationHelper.cs.
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

/// <content>Highlights, the deletion of annotations over the selection and the command handlers.</content>
public static partial class AnnotationHelper
{
    /// <summary>The highest value of a byte, as a fraction of the opacity.</summary>
    private const double OpaqueOpacity = 1;

    /// <summary>Creates a highlight over the selection, or clears the highlights over it.</summary>
    /// <param name="service">The service.</param>
    /// <param name="author">The author, or null.</param>
    /// <param name="highlightBrush">The brush, or null.</param>
    /// <param name="create">True to create a highlight, false to clear.</param>
    /// <returns>The new highlight, or null when clearing.</returns>
    private static Annotation? Highlight(AnnotationService service, string? author, Brush? highlightBrush, bool create)
    {
        CheckInputs(service);
        var selection = GetNonEmptySelection(service);
        var color = GetHighlightColor(highlightBrush);
        var highlight = ProcessHighlights(service, selection, author, color, create);
        selection.Collapse();
        return highlight;
    }

    /// <summary>Gets the colour of a highlight brush, with its opacity applied to the alpha.</summary>
    /// <param name="highlightBrush">The brush, or null.</param>
    /// <returns>The colour, or null for the default colour.</returns>
    private static Color? GetHighlightColor(Brush? highlightBrush)
    {
        if (highlightBrush is null)
        {
            return null;
        }

        if (highlightBrush is not SolidColorBrush brush)
        {
            throw new ArgumentException("The highlight brush must be a solid colour brush.", nameof(highlightBrush));
        }

        return Color.FromArgb(GetAlpha(brush), brush.Color.R, brush.Color.G, brush.Color.B);
    }

    /// <summary>Gets the alpha of a brush colour with the opacity of the brush applied.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The alpha.</returns>
    private static byte GetAlpha(SolidColorBrush brush)
    {
        if (brush.Opacity <= 0)
        {
            return 0;
        }

        return brush.Opacity >= OpaqueOpacity ? brush.Color.A : (byte)(brush.Opacity * brush.Color.A);
    }

    /// <summary>Trims or deletes the highlights that overlap a range, and optionally creates a highlight over it.</summary>
    /// <param name="service">The service.</param>
    /// <param name="selection">The selection.</param>
    /// <param name="author">The author of the new highlight, or null.</param>
    /// <param name="color">The colour of the new highlight, or null.</param>
    /// <param name="create">Whether to create a highlight.</param>
    /// <returns>The new highlight, or null.</returns>
    private static Annotation? ProcessHighlights(AnnotationService service, IAnchorSelection selection, string? author, Color? color, bool create)
    {
        foreach (var attachedAnnotation in GetSpannedAnnotations(service, selection))
        {
            if (!AnnotationTypes.HighlightTypeName.Equals(attachedAnnotation.Annotation.AnnotationType))
            {
                continue;
            }

            var remaining = selection.Subtract((IAnchorRange)attachedAnnotation.FullyAttachedAnchor!);
            if (remaining?.IsEmpty != false)
            {
                _ = service.Store!.DeleteAnnotation(attachedAnnotation.Annotation.Id);
                continue;
            }

            SetAnchor(service, attachedAnnotation.Annotation, remaining);
        }

        if (!create)
        {
            return null;
        }

        var highlight = CreateHighlight(service, selection, author, color);
        service.Store!.AddAnnotation(highlight);
        return highlight;
    }

    /// <summary>Creates a highlight annotation over the selection.</summary>
    /// <param name="service">The service.</param>
    /// <param name="selection">The selection.</param>
    /// <param name="author">The author, or null.</param>
    /// <param name="color">The colour, or null.</param>
    /// <returns>The annotation.</returns>
    private static Annotation CreateHighlight(AnnotationService service, IAnchorSelection selection, string? author, Color? color)
    {
        var annotation = CreateAnnotationForSelection(service, selection.Anchor, AnnotationTypes.HighlightTypeName, author);
        if (color is null)
        {
            return annotation;
        }

        XmlDocument doc = new();
        var colorsElement = doc.CreateElement(AnnotationTypes.ColorsContentName, AnnotationXml.BaseNamespace);
        colorsElement.SetAttribute(AnnotationTypes.BackgroundAttributeName, new ColorConverter().ConvertToInvariantString(color.Value));
        AnnotationResource cargo = new(AnnotationTypes.HighlightResourceName);
        cargo.Contents.Add(colorsElement);
        annotation.Cargos.Add(cargo);
        return annotation;
    }

    /// <summary>Gets the attached annotations that overlap the selection.</summary>
    /// <param name="service">The service.</param>
    /// <param name="selection">The selection.</param>
    /// <returns>The attached annotations.</returns>
    private static List<IAttachedAnnotation> GetSpannedAnnotations(AnnotationService service, IAnchorSelection selection)
    {
        var attachedAnnotations = service.GetAttachedAnnotations();
        List<IAttachedAnnotation> result = [with(attachedAnnotations.Count)];
        foreach (var attachedAnnotation in attachedAnnotations)
        {
            if (attachedAnnotation.AttachedAnchor is IAnchorRange anchor && selection.IsOverlapping(anchor))
            {
                result.Add(attachedAnnotation);
            }
        }

        return result;
    }

    /// <summary>Deletes the annotations of a type that the selection covers or touches.</summary>
    /// <param name="service">The service.</param>
    /// <param name="annotationType">The type of the annotations.</param>
    private static void DeleteSpannedAnnotations(AnnotationService service, XmlQualifiedName annotationType)
    {
        CheckInputs(service);
        var selection = AnchorSelections.Get(service.Root) ?? throw new InvalidOperationException("The viewer has no text selection.");
        foreach (var attachedAnnot in GetSpannedAnnotations(service, selection))
        {
            if (annotationType.Equals(attachedAnnot.Annotation.AnnotationType) && attachedAnnot.AttachedAnchor is IAnchorRange anchor && selection.IsSelected(anchor))
            {
                _ = service.Store!.DeleteAnnotation(attachedAnnot.Annotation.Id);
            }
        }
    }

    /// <summary>Runs an action with the service of a viewer, when it has one.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="action">The action.</param>
    private static void WithService(object sender, Action<AnnotationService> action)
    {
        if (sender is not DependencyObject viewer || AnnotationService.GetServiceCore(viewer) is not { } service)
        {
            return;
        }

        action(service);
    }

    /// <summary>Runs the create highlight command.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">The command arguments, whose parameter is the brush.</param>
    private static void OnCreateHighlightCommand(object sender, ExecutedRoutedEventArgs e) =>
        WithService(sender, service => CreateHighlightForSelection(service, null!, (e.Parameter as Brush)!));

    /// <summary>Runs the create text sticky note command.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">The command arguments, whose parameter is the author.</param>
    private static void OnCreateTextStickyNoteCommand(object sender, ExecutedRoutedEventArgs e) =>
        WithService(sender, service => CreateTextStickyNoteForSelection(service, (e.Parameter as string)!));

    /// <summary>Runs the create ink sticky note command.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">The command arguments, whose parameter is the author.</param>
    private static void OnCreateInkStickyNoteCommand(object sender, ExecutedRoutedEventArgs e) =>
        WithService(sender, service => CreateInkStickyNoteForSelection(service, (e.Parameter as string)!));

    /// <summary>Runs the clear highlights command.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">The command arguments.</param>
    private static void OnClearHighlightsCommand(object sender, ExecutedRoutedEventArgs e) => WithService(sender, ClearHighlightsForSelection);

    /// <summary>Runs the delete sticky notes command.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">The command arguments.</param>
    private static void OnDeleteStickyNotesCommand(object sender, ExecutedRoutedEventArgs e) =>
        WithService(
            sender,
            static service =>
            {
                DeleteTextStickyNotesForSelection(service);
                DeleteInkStickyNotesForSelection(service);
            });

    /// <summary>Runs the delete annotations command.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">The command arguments.</param>
    private static void OnDeleteAnnotationsCommand(object sender, ExecutedRoutedEventArgs e)
    {
        var selection = AnchorSelections.Get(sender as FrameworkElement);
        if (selection is null)
        {
            return;
        }

        WithService(
            sender,
            service =>
            {
                DeleteTextStickyNotesForSelection(service);
                DeleteInkStickyNotesForSelection(service);
                if (selection.IsEmpty)
                {
                    return;
                }

                ClearHighlightsForSelection(service);
            });
    }
}

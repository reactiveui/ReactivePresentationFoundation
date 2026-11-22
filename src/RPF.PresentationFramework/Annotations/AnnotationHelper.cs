// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Annotations/AnnotationHelper.cs.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

/// <summary>Creates and removes annotations over the selection of the viewer an <see cref="AnnotationService"/> is enabled on.</summary>
public static partial class AnnotationHelper
{
    /// <summary>Creates a highlight over the selection, and trims or removes the highlights it covers.</summary>
    /// <param name="service">The enabled service.</param>
    /// <param name="author">The author of the highlight, or null.</param>
    /// <param name="highlightBrush">The brush of the highlight, which must be a solid colour brush, or null for the default colour.</param>
    /// <returns>The highlight annotation.</returns>
    /// <exception cref="InvalidOperationException">The selection is empty.</exception>
    public static Annotation CreateHighlightForSelection(AnnotationService service, string author, Brush highlightBrush) =>
        Highlight(service, author, highlightBrush, true)!;

    /// <summary>Creates a text sticky note over the selection.</summary>
    /// <param name="service">The enabled service.</param>
    /// <param name="author">The author of the note, or null.</param>
    /// <returns>The sticky note annotation.</returns>
    /// <exception cref="InvalidOperationException">The selection is empty.</exception>
    public static Annotation CreateTextStickyNoteForSelection(AnnotationService service, string author) =>
        CreateStickyNoteForSelection(service, StickyNoteControl.TextSchemaName, author);

    /// <summary>Creates an ink sticky note over the selection.</summary>
    /// <param name="service">The enabled service.</param>
    /// <param name="author">The author of the note, or null.</param>
    /// <returns>The sticky note annotation.</returns>
    /// <exception cref="InvalidOperationException">The selection is empty.</exception>
    public static Annotation CreateInkStickyNoteForSelection(AnnotationService service, string author) =>
        CreateStickyNoteForSelection(service, StickyNoteControl.InkSchemaName, author);

    /// <summary>Clears the highlights over the selection: highlights inside it are deleted and those that it partly covers are trimmed.</summary>
    /// <param name="service">The enabled service.</param>
    /// <exception cref="InvalidOperationException">The selection is empty.</exception>
    public static void ClearHighlightsForSelection(AnnotationService service) => _ = Highlight(service, null, null, false);

    /// <summary>Deletes the text sticky notes that the selection covers or touches.</summary>
    /// <param name="service">The enabled service.</param>
    public static void DeleteTextStickyNotesForSelection(AnnotationService service) =>
        DeleteSpannedAnnotations(service, StickyNoteControl.TextSchemaName);

    /// <summary>Deletes the ink sticky notes that the selection covers or touches.</summary>
    /// <param name="service">The enabled service.</param>
    public static void DeleteInkStickyNotesForSelection(AnnotationService service) =>
        DeleteSpannedAnnotations(service, StickyNoteControl.InkSchemaName);

    /// <summary>Gets the anchor information of an annotation.</summary>
    /// <param name="service">The enabled service.</param>
    /// <param name="annotation">The annotation.</param>
    /// <returns>The anchor information, or null when the first anchor of the annotation does not resolve.</returns>
    public static IAnchorInfo? GetAnchorInfo(AnnotationService service, Annotation annotation)
    {
        CheckInputs(service);
        ArgumentNullException.ThrowIfNull(annotation);
        var attachedAnnotations = ResolveAnnotations(service, [annotation]);
        return attachedAnnotations.Count > 0 ? attachedAnnotations[0] : null;
    }

    /// <summary>Registers the annotation commands on a viewer type.</summary>
    /// <param name="viewerType">The viewer type.</param>
    internal static void RegisterCommands(Type viewerType)
    {
        Register(viewerType, AnnotationService.CreateHighlightCommand, OnCreateHighlightCommand, true);
        Register(viewerType, AnnotationService.CreateTextStickyNoteCommand, OnCreateTextStickyNoteCommand, true);
        Register(viewerType, AnnotationService.CreateInkStickyNoteCommand, OnCreateInkStickyNoteCommand, true);
        Register(viewerType, AnnotationService.ClearHighlightsCommand, OnClearHighlightsCommand, true);
        Register(viewerType, AnnotationService.DeleteStickyNotesCommand, OnDeleteStickyNotesCommand, false);
        Register(viewerType, AnnotationService.DeleteAnnotationsCommand, OnDeleteAnnotationsCommand, false);
    }

    /// <summary>Gets the selection of the text that a viewer shows.</summary>
    /// <param name="viewer">The viewer: a flow document scroll viewer, page viewer or reader.</param>
    /// <returns>The selection, or null when the viewer has none.</returns>
    internal static TextSelection? GetTextSelection(DependencyObject? viewer) => viewer switch
    {
        FlowDocumentReader { ActiveViewer: { } active } => GetTextSelection(active),
        FlowDocumentScrollViewer scroll => scroll.Selection,
        FlowDocumentPageViewer { Document: not null } page => page.Selection,
        _ => null,
    };

    /// <summary>Checks that a service is supplied and enabled, and that its viewer has a document.</summary>
    /// <param name="service">The service.</param>
    internal static void CheckInputs(AnnotationService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        if (!service.IsEnabled)
        {
            throw new ArgumentException("The annotation service is not enabled.", nameof(service));
        }

        if (service.Root is not DocumentViewerBase { Document: null })
        {
            return;
        }

        throw new InvalidOperationException("Only flow and fixed documents are supported.");
    }

    /// <summary>Gets the selection of the viewer of a service, which must not be empty.</summary>
    /// <param name="service">The service.</param>
    /// <returns>The selection.</returns>
    private static TextSelection GetNonEmptySelection(AnnotationService service)
    {
        var selection = GetTextSelection(service.Root);
        return selection is { IsEmpty: false } ? selection : throw new InvalidOperationException("An empty selection is not supported.");
    }

    /// <summary>Creates a sticky note over the selection and adds it to the store.</summary>
    /// <param name="service">The service.</param>
    /// <param name="noteType">The type of the note.</param>
    /// <param name="author">The author, or null.</param>
    /// <returns>The annotation.</returns>
    private static Annotation CreateStickyNoteForSelection(AnnotationService service, XmlQualifiedName noteType, string? author)
    {
        CheckInputs(service);
        var selection = GetNonEmptySelection(service);
        var annotation = CreateAnnotationForSelection(service, selection, noteType, author);
        service.Store!.AddAnnotation(annotation);
        CollapseSelection(selection);
        return annotation;
    }

    /// <summary>Resolves the first anchor of annotations.</summary>
    /// <param name="service">The service.</param>
    /// <param name="annotations">The annotations.</param>
    /// <returns>The attached annotations of those that resolve.</returns>
    private static List<IAttachedAnnotation> ResolveAnnotations(AnnotationService service, IList<Annotation> annotations)
    {
        List<IAttachedAnnotation> attachedAnnotations = [with(annotations.Count)];
        foreach (var annot in annotations)
        {
            var anchor = service.LocatorManager.ResolveLocator(annot.Anchors[0].ContentLocators[0], 0, service.Root, out var level);
            if (level is not (AttachmentLevel.Incomplete or AttachmentLevel.Unresolved) && anchor is not null)
            {
                attachedAnnotations.Add(new MS.Internal.Annotations.Anchoring.AttachedAnnotation(service.LocatorManager, annot, annot.Anchors[0], anchor, level));
            }
        }

        return attachedAnnotations;
    }

    /// <summary>Creates an annotation that is anchored to a selection.</summary>
    /// <param name="service">The service.</param>
    /// <param name="textSelection">The selection.</param>
    /// <param name="annotationType">The type of the annotation.</param>
    /// <param name="author">The author, or null.</param>
    /// <returns>The annotation.</returns>
    private static Annotation CreateAnnotationForSelection(AnnotationService service, object textSelection, XmlQualifiedName annotationType, string? author)
    {
        Annotation annotation = new(annotationType);
        SetAnchor(service, annotation, textSelection);
        if (author is not null)
        {
            annotation.Authors.Add(author);
        }

        return annotation;
    }

    /// <summary>Gives an annotation the anchor of a selection, replacing its anchors.</summary>
    /// <param name="service">The service.</param>
    /// <param name="annot">The annotation.</param>
    /// <param name="selection">The selection.</param>
    private static void SetAnchor(AnnotationService service, Annotation annot, object selection)
    {
        var locators = service.LocatorManager.GenerateLocators(selection);
        AnnotationResource anchor = new();
        foreach (var locator in locators)
        {
            anchor.ContentLocators.Add(locator);
        }

        annot.Anchors.Clear();
        annot.Anchors.Add(anchor);
    }

    /// <summary>Collapses a selection to its end, as the caret that stays after an annotation was created.</summary>
    /// <param name="selection">The selection.</param>
    private static void CollapseSelection(TextSelection selection) => selection.Select(selection.End, selection.End);

    /// <summary>Registers one command on a viewer type.</summary>
    /// <param name="viewerType">The viewer type.</param>
    /// <param name="command">The command.</param>
    /// <param name="executed">The handler that runs the command.</param>
    /// <param name="checkForEmpty">Whether the command needs a selection that is not empty.</param>
    private static void Register(Type viewerType, RoutedUICommand command, ExecutedRoutedEventHandler executed, bool checkForEmpty) =>
        CommandManager.RegisterClassCommandBinding(
            viewerType,
            new(
                command,
                executed,
                (sender, e) =>
                {
                    e.CanExecute = IsCommandEnabled(sender, checkForEmpty);
                    e.Handled = true;
                }));

    /// <summary>Determines whether an annotation command can run on a viewer.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="checkForEmpty">Whether the selection must not be empty.</param>
    /// <returns>True when the viewer has the service and a selection.</returns>
    private static bool IsCommandEnabled(object sender, bool checkForEmpty)
    {
        if (sender is not FrameworkElement viewer)
        {
            return false;
        }

        var parent = viewer.Parent as FrameworkElement;
        var service = AnnotationService.GetServiceCore(viewer);
        if (service?.IsEnabled != true || (!ReferenceEquals(service.Root, viewer) && (parent is null || !ReferenceEquals(service.Root, parent.TemplatedParent))))
        {
            return false;
        }

        var selection = GetTextSelection(viewer);
        return selection is not null && (!checkForEmpty || !selection.IsEmpty);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Annotations;

/// <summary>Creates and removes annotations over the selection of the viewer an <see cref="AnnotationService"/> is enabled on.</summary>
/// <remarks>The document viewers have no text selection on this platform, so the selection is always empty.</remarks>
public static class AnnotationHelper
{
    /// <summary>Creates a highlight over the selection, which is not possible while the selection is empty.</summary>
    /// <param name="service">The enabled service.</param>
    /// <param name="author">The author of the highlight.</param>
    /// <param name="highlightBrush">The brush of the highlight.</param>
    /// <returns>The highlight annotation.</returns>
    /// <exception cref="InvalidOperationException">Thrown because the selection is empty.</exception>
    public static Annotation CreateHighlightForSelection(AnnotationService service, string author, Brush highlightBrush)
    {
        CheckInputs(service);
        throw EmptySelection();
    }

    /// <summary>Creates a text sticky note over the selection, which is not possible while the selection is empty.</summary>
    /// <param name="service">The enabled service.</param>
    /// <param name="author">The author of the note.</param>
    /// <returns>The sticky note annotation.</returns>
    /// <exception cref="InvalidOperationException">Thrown because the selection is empty.</exception>
    public static Annotation CreateTextStickyNoteForSelection(AnnotationService service, string author)
    {
        CheckInputs(service);
        throw EmptySelection();
    }

    /// <summary>Creates an ink sticky note over the selection, which is not possible while the selection is empty.</summary>
    /// <param name="service">The enabled service.</param>
    /// <param name="author">The author of the note.</param>
    /// <returns>The sticky note annotation.</returns>
    /// <exception cref="InvalidOperationException">Thrown because the selection is empty.</exception>
    public static Annotation CreateInkStickyNoteForSelection(AnnotationService service, string author) => CreateTextStickyNoteForSelection(service, author);

    /// <summary>Clears the highlights over the selection, which does nothing while the selection is empty.</summary>
    /// <param name="service">The enabled service.</param>
    public static void ClearHighlightsForSelection(AnnotationService service) => CheckInputs(service);

    /// <summary>Deletes the text sticky notes wholly inside the selection, which does nothing while the selection is empty.</summary>
    /// <param name="service">The enabled service.</param>
    public static void DeleteTextStickyNotesForSelection(AnnotationService service) => ClearHighlightsForSelection(service);

    /// <summary>Deletes the ink sticky notes wholly inside the selection, which does nothing while the selection is empty.</summary>
    /// <param name="service">The enabled service.</param>
    public static void DeleteInkStickyNotesForSelection(AnnotationService service) => DeleteTextStickyNotesForSelection(service);

    /// <summary>Gets the anchor information of an annotation.</summary>
    /// <param name="service">The enabled service.</param>
    /// <param name="annotation">The annotation.</param>
    /// <returns>Null, because anchors are not resolved to document content on this platform.</returns>
    public static IAnchorInfo? GetAnchorInfo(AnnotationService service, Annotation annotation)
    {
        CheckInputs(service);
        ArgumentNullException.ThrowIfNull(annotation);
        return null;
    }

    /// <summary>Registers the annotation commands on a viewer type.</summary>
    /// <param name="viewerType">The viewer type.</param>
    internal static void RegisterCommands(Type viewerType)
    {
        Register(viewerType, AnnotationService.CreateHighlightCommand, true);
        Register(viewerType, AnnotationService.CreateTextStickyNoteCommand, true);
        Register(viewerType, AnnotationService.CreateInkStickyNoteCommand, true);
        Register(viewerType, AnnotationService.ClearHighlightsCommand, true);
        Register(viewerType, AnnotationService.DeleteStickyNotesCommand, false);
        Register(viewerType, AnnotationService.DeleteAnnotationsCommand, false);
    }

    /// <summary>Checks that a service is supplied and enabled.</summary>
    /// <param name="service">The service.</param>
    private static void CheckInputs(AnnotationService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        if (service.IsEnabled)
        {
            return;
        }

        throw new ArgumentException("The annotation service is not enabled.", nameof(service));
    }

    /// <summary>Creates the exception that reports an empty selection.</summary>
    /// <returns>The exception.</returns>
    private static InvalidOperationException EmptySelection() => new("An empty selection is not supported.");

    /// <summary>Registers one command on a viewer type.</summary>
    /// <param name="viewerType">The viewer type.</param>
    /// <param name="command">The command.</param>
    /// <param name="needsSelection">Whether the command needs a selection, which never exists on this platform.</param>
    private static void Register(Type viewerType, RoutedUICommand command, bool needsSelection) =>
        CommandManager.RegisterClassCommandBinding(
            viewerType,
            new(
                command,
                static (_, _) =>
                {
                    // Nothing to apply: the viewers have no selection to annotate.
                },
                (sender, e) =>
                {
                    e.CanExecute = !needsSelection && sender is DependencyObject element && AnnotationService.GetServiceCore(element) is not null;
                    e.Handled = true;
                }));
}

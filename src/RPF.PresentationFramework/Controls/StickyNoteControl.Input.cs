// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/StickyNote.cs.
using System.Windows.Annotations;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using MS.Internal.Controls.StickyNote;

namespace System.Windows.Controls;

/// <content>The commands, the focus, the stacking order and the input of the note, and the copying of its data between the note and its annotation.</content>
public sealed partial class StickyNoteControl
{
    /// <summary>The cargo of the annotation of the note.</summary>
    private StickyNoteAnnotation? _noteAnnotation;

    /// <summary>Whether the note is being given the data of its annotation, in which case the changes that it causes are not copied back.</summary>
    private bool _isUpdatingControl;

    /// <summary>Whether the annotation is being given the data of the note, in which case the changes that it causes are not copied back.</summary>
    private bool _isUpdatingAnnotation;

    /// <summary>Whether the note was expanded when it was loaded, which is when it takes the focus if it is new.</summary>
    private bool _hasLoaded;

    /// <summary>Registers the handlers of the input events of all notes.</summary>
    private static void RegisterInputHandlers()
    {
        var owner = typeof(StickyNoteControl);
        EventManager.RegisterClassHandler(owner, Mouse.PreviewMouseDownEvent, new MouseButtonEventHandler(OnPreviewMouseDown));
        EventManager.RegisterClassHandler(owner, Stylus.PreviewStylusDownEvent, new StylusDownEventHandler(OnPreviewStylusDown));
        EventManager.RegisterClassHandler(owner, Mouse.MouseDownEvent, new MouseButtonEventHandler(static (_, args) => args.Handled = true));
        EventManager.RegisterClassHandler(owner, Stylus.StylusDownEvent, new StylusDownEventHandler(static (_, args) => args.Handled = true));
        EventManager.RegisterClassHandler(owner, ContextMenuOpeningEvent, new ContextMenuEventHandler(OnContextMenuOpening));
        EventManager.RegisterClassHandler(owner, LoadedEvent, new RoutedEventHandler(static (sender, _) => (sender as StickyNoteControl)?.OnLoaded()));
    }

    /// <summary>Brings the note to the front and gives it the focus when the mouse is pressed in it.</summary>
    /// <param name="sender">The note.</param>
    /// <param name="args">The event data.</param>
    private static void OnPreviewMouseDown(object sender, MouseButtonEventArgs args) =>
        (sender as StickyNoteControl)?.OnPreviewDeviceDown(args, Mouse.Captured);

    /// <summary>Brings the note to the front and gives it the focus when the stylus is put down in it.</summary>
    /// <param name="sender">The note.</param>
    /// <param name="args">The event data.</param>
    private static void OnPreviewStylusDown(object sender, StylusDownEventArgs args) =>
        (sender as StickyNoteControl)?.OnPreviewDeviceDown(args, args.StylusDevice?.Captured);

    /// <summary>Keeps the context menus of the inside of the note from leaving the note, except that of the scroll bars.</summary>
    /// <param name="sender">The note.</param>
    /// <param name="args">The event data.</param>
    private static void OnContextMenuOpening(object sender, ContextMenuEventArgs args) => args.Handled |= args.TargetElement is not ScrollBar;

    /// <summary>Deletes the annotation of a note, or sets the editing mode of its ink.</summary>
    /// <param name="sender">The note.</param>
    /// <param name="e">The command.</param>
    private static void OnCommandExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is not StickyNoteControl note)
        {
            return;
        }

        e.Handled = true;
        if (e.Command == DeleteNoteCommand)
        {
            note.DeleteStickyNote();
            return;
        }

        if (note._content is not { Type: StickyNoteType.Ink })
        {
            throw new InvalidOperationException("The ink command needs a note with ink.");
        }

        note.SetValue(InkEditingModeProperty, e.Parameter);
    }

    /// <summary>Determines whether a command of a note is enabled: deleting needs an annotation, the ink commands a note with ink.</summary>
    /// <param name="sender">The note.</param>
    /// <param name="e">The command.</param>
    private static void OnQueryCommandEnabled(object sender, CanExecuteRoutedEventArgs e)
    {
        if (sender is not StickyNoteControl note)
        {
            return;
        }

        e.CanExecute = e.Command == DeleteNoteCommand ? note._attachedAnnotation is not null : note._content is { Type: StickyNoteType.Ink };
        e.Handled = true;
    }

    /// <summary>Changes whether a note is expanded: the note gets the focus and goes to the front when it expands, and goes to the back when it collapses.</summary>
    /// <param name="d">The note.</param>
    /// <param name="e">The change.</param>
    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var note = (StickyNoteControl)d;
        CommandManager.InvalidateRequerySuggested();
        note.InvalidateTransform();
        note.UpdateAnnotationWithNote(XmlToken.IsExpanded);
        if (note.IsExpanded)
        {
            note.BringToFront();

            // The focus is taken from the dispatcher because the change may be made from an event handler that takes the focus itself.
            _ = note.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => note.Focus()));
            return;
        }

        note.GiveUpFocus();
        note.SendToBack();
    }

    /// <summary>Expands or collapses the note when its close button or its icon is clicked.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private void OnButtonClick(object sender, RoutedEventArgs e) => SetCurrentValue(IsExpandedProperty, !IsExpanded);

    /// <summary>Deletes the annotation of the note from its store, which makes the note disappear.</summary>
    private void DeleteStickyNote() => _attachedAnnotation?.Store?.DeleteAnnotation(_attachedAnnotation.Annotation.Id);

    /// <summary>Brings the note to the front and gives it the focus when a device is pressed in it.</summary>
    /// <param name="args">The event data.</param>
    /// <param name="captured">The element that has captured the device, which is none or the note when the device may act on the note.</param>
    private void OnPreviewDeviceDown(InputEventArgs args, IInputElement? captured)
    {
        // A context menu may capture the device: then the note stays where it is.
        if (!IsExpanded || (captured is not null && !ReferenceEquals(captured, this)))
        {
            return;
        }

        // The first press into the ink canvas of a note that has not the focus only activates the note.
        var eatEvent = !IsKeyboardFocusWithin && _content is { InnerControl: InkCanvas canvas } && args.OriginalSource is Visual source && source.IsDescendantOf(canvas);
        BringToFront();
        if (!IsActive || !IsKeyboardFocusWithin)
        {
            _ = Focus();
        }

        args.Handled |= eatEvent;
    }

    /// <summary>Gives the focus to the note that was just created, once it is loaded and has its place.</summary>
    private void OnLoaded()
    {
        if (_hasLoaded || !IsExpanded)
        {
            return;
        }

        _hasLoaded = true;

        // The sizes have to be right before the focus brings the note into view.
        UpdateNoteWithAnnotation(StickyNoteAnnotation.Sizes);
        if (_noteAnnotation?.IsNewAnnotation != true)
        {
            return;
        }

        _ = Focus();
    }

    /// <summary>Gives the focus to the first element above the annotated element that takes it, when the note has the focus.</summary>
    private void GiveUpFocus()
    {
        if (!IsKeyboardFocusWithin)
        {
            return;
        }

        var parent = _attachedAnnotation?.Parent;
        while (parent is not null)
        {
            if (parent is IInputElement element && element.Focus())
            {
                return;
            }

            parent = FrameworkElement.GetFrameworkParent(parent);
        }

        _ = Keyboard.Focus(null);
    }

    /// <summary>Puts the note at the front of its context.</summary>
    private void BringToFront() => _presentationContext?.BringToFront(this);

    /// <summary>Puts the note at the back of its context.</summary>
    private void SendToBack() => _presentationContext?.SendToBack(this);

    /// <summary>Shows the data of the annotation in the note, and does not copy it back.</summary>
    /// <param name="tokens">The data to copy.</param>
    private void UpdateNoteWithAnnotation(XmlToken tokens)
    {
        if (_noteAnnotation is null)
        {
            return;
        }

        var before = _isUpdatingControl;
        _isUpdatingControl = true;
        try
        {
            StickyNoteAnnotation.UpdateStickyNoteControl(tokens, this, _noteAnnotation);
        }
        finally
        {
            _isUpdatingControl = before;
        }
    }

    /// <summary>Copies data of the note to the annotation, and does not show it again.</summary>
    /// <param name="tokens">The data to copy.</param>
    private void UpdateAnnotationWithNote(XmlToken tokens)
    {
        if (_noteAnnotation is null || _isUpdatingControl)
        {
            return;
        }

        var before = _isUpdatingAnnotation;
        _isUpdatingAnnotation = true;
        try
        {
            StickyNoteAnnotation.UpdateAnnotation(tokens, this, _noteAnnotation);
        }
        finally
        {
            _isUpdatingAnnotation = before;
        }
    }

    /// <summary>Shows the data of the annotation again after its cargo changed, unless the note changed it.</summary>
    /// <param name="sender">The annotation.</param>
    /// <param name="args">The change.</param>
    private void OnAnnotationUpdated(object? sender, AnnotationResourceChangedEventArgs args)
    {
        if (_isUpdatingAnnotation)
        {
            return;
        }

        _noteAnnotation = new(args.Annotation);
        UpdateNoteWithAnnotation(StickyNoteAnnotation.AllValues);
    }
}

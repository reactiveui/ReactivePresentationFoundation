// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/StickyNote.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Ink;
using MS.Internal.Controls.StickyNote;

namespace System.Windows.Controls;

/// <content>The content of the note, its text or its ink, which is created from the parts of the template and kept in step with the annotation.</content>
public sealed partial class StickyNoteControl
{
    /// <summary>The name of the property that holds the editing mode of the ink of the note.</summary>
    private const string InkEditingModePropertyName = "InkEditingMode";

    /// <summary>Identifies the editing mode of the ink of the note, which the ink canvas has while the note has the focus.</summary>
    private static readonly DependencyProperty InkEditingModeProperty = DependencyProperty.Register(
        InkEditingModePropertyName,
        typeof(InkCanvasEditingMode),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(InkCanvasEditingMode.None, OnInkEditingModeChanged));

    /// <summary>The text or the ink of the note, or null while the template has not been applied or the note is not expanded.</summary>
    private IStickyNoteContent? _content;

    /// <summary>The close button of the expanded note.</summary>
    private Button? _closeButton;

    /// <summary>The button of the icon of the collapsed note.</summary>
    private Button? _iconButton;

    /// <summary>The thumb that moves the note.</summary>
    private Thumb? _titleThumb;

    /// <summary>The thumb that resizes the note.</summary>
    private Thumb? _resizeThumb;

    /// <summary>The ink canvas whose strokes the note listens to.</summary>
    private InkCanvas? _listenedCanvas;

    /// <summary>Whether the note is setting the editing mode of its ink canvas, so that the change is not copied back to the note.</summary>
    private bool _isSettingCanvasMode;

    /// <summary>Gets the text or the ink of the note, or null while the note has none.</summary>
    internal IStickyNoteContent? Content => _content;

    /// <summary>Gets the element that is annotated.</summary>
    internal UIElement? AnnotatedElement => _attachedAnnotation?.Parent as UIElement;

    /// <summary>Gets or sets the stacking order of the note, which is saved in the annotation.</summary>
    internal int StackOrder
    {
        get => _stackOrder;
        set
        {
            _stackOrder = value;
            UpdateAnnotationWithNote(XmlToken.ZOrder);
        }
    }

    /// <summary>Gets or sets the part of the note that is beyond the left or right edge of the page, as it was when the user last moved the note.</summary>
    internal double XOffset { get; set; }

    /// <summary>Gets or sets the part of the note that is beyond the top or bottom edge of the page, as it was when the user last moved the note.</summary>
    internal double YOffset { get; set; }

    /// <summary>Shows the authors of the annotation.</summary>
    internal void UpdateAuthor()
    {
        if (_attachedAnnotation is null)
        {
            return;
        }

        var separator = Language.GetSpecificCulture().TextInfo.ListSeparator;
        SetValue(AuthorPropertyKey, string.Join(separator, _attachedAnnotation.Annotation.Authors));
    }

    /// <summary>Keeps the moved selection of the ink at or below zero.</summary>
    /// <param name="sender">The ink canvas.</param>
    /// <param name="e">The selection.</param>
    private static void OnInkCanvasSelectionMoving(object sender, InkCanvasSelectionEditingEventArgs e)
    {
        var rectangle = e.NewRectangle;
        if (rectangle is { X: >= 0, Y: >= 0 })
        {
            return;
        }

        e.NewRectangle = new(Math.Max(0, rectangle.X), Math.Max(0, rectangle.Y), rectangle.Width, rectangle.Height);
    }

    /// <summary>Keeps the resized selection of the ink inside the area that scrolls, by cutting off what is above or left of the origin.</summary>
    /// <param name="sender">The ink canvas.</param>
    /// <param name="e">The selection.</param>
    private static void OnInkCanvasSelectionResizing(object sender, InkCanvasSelectionEditingEventArgs e)
    {
        var rectangle = e.NewRectangle;
        if (rectangle is { X: >= 0, Y: >= 0 })
        {
            return;
        }

        var width = rectangle.X < 0 ? rectangle.Width + rectangle.X : rectangle.Width;
        var height = rectangle.Y < 0 ? rectangle.Height + rectangle.Y : rectangle.Height;
        e.NewRectangle = new(Math.Max(0, rectangle.X), Math.Max(0, rectangle.Y), width, height);
    }

    /// <summary>Applies the font and the foreground of the note to its text box, and the foreground to the pen of its ink.</summary>
    /// <param name="d">The note.</param>
    /// <param name="e">The change.</param>
    private static void OnFontPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var note = (StickyNoteControl)d;
        if (e.Property == ForegroundProperty)
        {
            note.UpdateInkDrawingAttributes();
        }

        if (note._content is not { Type: not StickyNoteType.Ink, InnerControl: var inner })
        {
            return;
        }

        inner.SetValue(e.Property, e.NewValue);
    }

    /// <summary>Applies the width of the pen to the ink.</summary>
    /// <param name="d">The note.</param>
    /// <param name="e">The change.</param>
    private static void OnPenWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((StickyNoteControl)d).UpdateInkDrawingAttributes();

    /// <summary>Gives the ink canvas and the ink menu the new editing mode.</summary>
    /// <param name="d">The note.</param>
    /// <param name="e">The change.</param>
    private static void OnInkEditingModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var note = (StickyNoteControl)d;
        note.UpdateInkCanvasEditingMode();
        note.UpdateInkMenu();
    }

    /// <summary>Finds the parts of the template, creates the content and shows the data of the annotation, after the template was applied.</summary>
    private void ConnectTemplateParts()
    {
        if (IsExpanded)
        {
            EnsureStickyNoteType();
        }

        UpdateNoteWithAnnotation(StickyNoteAnnotation.AllValues);
        if (!IsExpanded)
        {
            _iconButton = GetTemplateChild(PresentationUIResources.IconButtonName) as Button;
            _iconButton?.Click += OnButtonClick;
            return;
        }

        _closeButton = GetTemplateChild(PresentationUIResources.CloseButtonName) as Button;
        _closeButton?.Click += OnButtonClick;
        _titleThumb = GetTemplateChild(PresentationUIResources.TitleThumbName) as Thumb;
        _titleThumb?.DragDelta += OnTitleDragDelta;
        _titleThumb?.DragCompleted += OnTitleDragCompleted;
        _resizeThumb = GetTemplateChild(PresentationUIResources.ResizeThumbName) as Thumb;
        _resizeThumb?.DragDelta += OnResizeDragDelta;
        _resizeThumb?.DragCompleted += OnResizeDragCompleted;
        SetupMenu();
    }

    /// <summary>Lets go of the parts of the template and of the content, after the template changed.</summary>
    private void ClearCachedControls()
    {
        if (_content is not null)
        {
            DisconnectContent();
        }

        _closeButton?.Click -= OnButtonClick;
        _iconButton?.Click -= OnButtonClick;
        _titleThumb?.DragDelta -= OnTitleDragDelta;
        _titleThumb?.DragCompleted -= OnTitleDragCompleted;
        _resizeThumb?.DragDelta -= OnResizeDragDelta;
        _resizeThumb?.DragCompleted -= OnResizeDragCompleted;
        _closeButton = null;
        _iconButton = null;
        _titleThumb = null;
        _resizeThumb = null;
    }

    /// <summary>Creates the content from the part of the template that holds it, when the note has none.</summary>
    private void EnsureStickyNoteType()
    {
        if (_content is not null)
        {
            return;
        }

        _content = StickyNoteContents.Create(StickyNoteType, GetTemplateChild(PresentationUIResources.NoteContentName) as UIElement);
        ConnectContent();
    }

    /// <summary>Stops listening to the content and gives up the properties that the note gave it.</summary>
    private void DisconnectContent()
    {
        StopListenToContentEvents();
        UnbindContentProperties();
        _content = null;
    }

    /// <summary>Gives the content the properties of the note and listens to it, when a content was created.</summary>
    private void ConnectContent()
    {
        if (_content?.InnerControl is InkCanvas)
        {
            SetValue(InkEditingModeProperty, InkCanvasEditingMode.Ink);
            UpdateInkDrawingAttributes();
        }

        StartListenToContentEvents();
        BindContentProperties();
    }

    /// <summary>Gives the text box the font and the foreground of the note, and the ink canvas the editing mode that the focus allows.</summary>
    private void BindContentProperties()
    {
        if (_content is not { } content)
        {
            return;
        }

        if (content.InnerControl is InkCanvas)
        {
            UpdateInkCanvasEditingMode();
            return;
        }

        var inner = content.InnerControl;
        inner.SetValue(FontFamilyProperty, GetValue(FontFamilyProperty));
        inner.SetValue(FontSizeProperty, GetValue(FontSizeProperty));
        inner.SetValue(FontStretchProperty, GetValue(FontStretchProperty));
        inner.SetValue(FontStyleProperty, GetValue(FontStyleProperty));
        inner.SetValue(FontWeightProperty, GetValue(FontWeightProperty));
        inner.SetValue(ForegroundProperty, GetValue(ForegroundProperty));
    }

    /// <summary>Clears the properties that the note gave the content.</summary>
    private void UnbindContentProperties()
    {
        if (_content is not { } content)
        {
            return;
        }

        var inner = content.InnerControl;
        if (inner is InkCanvas)
        {
            inner.ClearValue(InkCanvas.EditingModeProperty);
            return;
        }

        inner.ClearValue(FontFamilyProperty);
        inner.ClearValue(FontSizeProperty);
        inner.ClearValue(FontStretchProperty);
        inner.ClearValue(FontStyleProperty);
        inner.ClearValue(FontWeightProperty);
        inner.ClearValue(ForegroundProperty);
    }

    /// <summary>Listens to the changes of the text or of the ink of the content, which are copied to the annotation.</summary>
    private void StartListenToContentEvents()
    {
        var inner = _content?.InnerControl;
        if (inner is InkCanvas canvas)
        {
            canvas.StrokesReplaced += OnInkCanvasStrokesReplaced;
            canvas.EditingModeChanged += OnInkCanvasEditingModeChanged;
            canvas.SelectionMoving += OnInkCanvasSelectionMoving;
            canvas.SelectionResizing += OnInkCanvasSelectionResizing;
            _listenedCanvas = canvas;
            StartListenToStrokes(canvas.Strokes);
            return;
        }

        (inner as TextBoxBase)?.TextChanged += OnTextChanged;
    }

    /// <summary>Stops listening to the changes of the content.</summary>
    private void StopListenToContentEvents()
    {
        var inner = _content?.InnerControl;
        if (inner is InkCanvas canvas)
        {
            canvas.StrokesReplaced -= OnInkCanvasStrokesReplaced;
            canvas.EditingModeChanged -= OnInkCanvasEditingModeChanged;
            canvas.SelectionMoving -= OnInkCanvasSelectionMoving;
            canvas.SelectionResizing -= OnInkCanvasSelectionResizing;
            StopListenToStrokes(canvas.Strokes);
            _listenedCanvas = null;
            return;
        }

        (inner as TextBoxBase)?.TextChanged -= OnTextChanged;
    }

    /// <summary>Gives the ink canvas the editing mode of the note while the note has the focus, and no editing mode otherwise.</summary>
    private void UpdateInkCanvasEditingMode()
    {
        if (_content?.InnerControl is not InkCanvas canvas)
        {
            return;
        }

        _isSettingCanvasMode = true;
        try
        {
            canvas.EditingMode = IsKeyboardFocusWithin ? (InkCanvasEditingMode)GetValue(InkEditingModeProperty)! : InkCanvasEditingMode.None;
        }
        finally
        {
            _isSettingCanvasMode = false;
        }
    }

    /// <summary>Gives the ink canvas the pen: the foreground colour of the note, with the width of its pen.</summary>
    private void UpdateInkDrawingAttributes()
    {
        if (_content?.InnerControl is not InkCanvas canvas)
        {
            return;
        }

        var color = Foreground is SolidColorBrush foreground ? foreground.Color : Colors.Black;
        canvas.DefaultDrawingAttributes = new() { StylusTip = StylusTip.Ellipse, Width = PenWidth, Height = PenWidth, Color = color };
    }

    /// <summary>Checks the items of the ink menu against the editing mode of the ink, and has the copy and paste items work on the content.</summary>
    private void SetupMenu()
    {
        if (_content is null)
        {
            return;
        }

        if (GetTemplateChild(PresentationUIResources.CopyMenuItemName) is MenuItem copy)
        {
            copy.CommandTarget = _content.InnerControl;
        }

        if (GetTemplateChild(PresentationUIResources.PasteMenuItemName) is MenuItem paste)
        {
            paste.CommandTarget = _content.InnerControl;
        }

        UpdateInkMenu();
    }

    /// <summary>Checks the item of the ink menu that is the editing mode of the ink.</summary>
    private void UpdateInkMenu()
    {
        var mode = (InkCanvasEditingMode)GetValue(InkEditingModeProperty)!;
        CheckInkMenuItem(PresentationUIResources.InkMenuItemName, mode == InkCanvasEditingMode.Ink);
        CheckInkMenuItem(PresentationUIResources.SelectMenuItemName, mode == InkCanvasEditingMode.Select);
        CheckInkMenuItem(PresentationUIResources.EraseMenuItemName, mode == InkCanvasEditingMode.EraseByStroke);
    }

    /// <summary>Checks or unchecks an item of the ink menu.</summary>
    /// <param name="name">The name of the item in the template.</param>
    /// <param name="isChecked">True to check it.</param>
    private void CheckInkMenuItem(string name, bool isChecked)
    {
        (GetTemplateChild(name) as MenuItem)?.IsChecked = isChecked;
    }

    /// <summary>Starts to listen to a collection of strokes and to its strokes.</summary>
    /// <param name="strokes">The strokes.</param>
    private void StartListenToStrokes(StrokeCollection strokes)
    {
        strokes.StrokesChanged += OnInkStrokesChanged;
        strokes.PropertyDataChanged += OnPropertyDataChanged;
        StartListenToStroke(strokes);
    }

    /// <summary>Stops listening to a collection of strokes and to its strokes.</summary>
    /// <param name="strokes">The strokes.</param>
    private void StopListenToStrokes(StrokeCollection strokes)
    {
        strokes.StrokesChanged -= OnInkStrokesChanged;
        strokes.PropertyDataChanged -= OnPropertyDataChanged;
        StopListenToStroke(strokes);
    }

    /// <summary>Starts to listen to the changes of each stroke.</summary>
    /// <param name="strokes">The strokes.</param>
    private void StartListenToStroke(IEnumerable<Stroke> strokes)
    {
        foreach (var stroke in strokes)
        {
            stroke.DrawingAttributes.AttributeChanged += OnPropertyDataChanged;
            stroke.DrawingAttributesReplaced += OnDrawingAttributesReplaced;
            stroke.StylusPointsReplaced += OnStylusPointsReplaced;
            stroke.StylusPoints.Changed += OnStylusPointsChanged;
            stroke.PropertyDataChanged += OnPropertyDataChanged;
        }
    }

    /// <summary>Stops listening to the changes of each stroke.</summary>
    /// <param name="strokes">The strokes.</param>
    private void StopListenToStroke(IEnumerable<Stroke> strokes)
    {
        foreach (var stroke in strokes)
        {
            stroke.DrawingAttributes.AttributeChanged -= OnPropertyDataChanged;
            stroke.DrawingAttributesReplaced -= OnDrawingAttributesReplaced;
            stroke.StylusPointsReplaced -= OnStylusPointsReplaced;
            stroke.StylusPoints.Changed -= OnStylusPointsChanged;
            stroke.PropertyDataChanged -= OnPropertyDataChanged;
        }
    }

    /// <summary>Copies the ink to the annotation after the data of a stroke or of the strokes changed.</summary>
    /// <param name="sender">The strokes or the stroke.</param>
    /// <param name="e">The change of the data.</param>
    private void OnPropertyDataChanged(object sender, PropertyDataChangedEventArgs e) => OnInkDataChanged();

    /// <summary>Copies the ink to the annotation after the drawing attributes of a stroke were replaced.</summary>
    /// <param name="sender">The stroke.</param>
    /// <param name="e">The old and the new attributes.</param>
    private void OnDrawingAttributesReplaced(object sender, DrawingAttributesReplacedEventArgs e) => OnInkDataChanged();

    /// <summary>Copies the ink to the annotation after the points of a stroke were replaced.</summary>
    /// <param name="sender">The stroke.</param>
    /// <param name="e">The old and the new points.</param>
    private void OnStylusPointsReplaced(object sender, StylusPointsReplacedEventArgs e) => OnInkDataChanged();

    /// <summary>Copies the ink to the annotation after the points of a stroke changed.</summary>
    /// <param name="sender">The points of the stroke.</param>
    /// <param name="e">The event data.</param>
    private void OnStylusPointsChanged(object? sender, EventArgs e) => OnInkDataChanged();

    /// <summary>Copies the ink to the annotation.</summary>
    private void OnInkDataChanged() => UpdateAnnotationWithNote(XmlToken.Ink);

    /// <summary>Copies an editing mode that the ink canvas set itself, such as the eraser end of a stylus, back to the note: the other direction of the two way coupling.</summary>
    /// <param name="sender">The ink canvas.</param>
    /// <param name="e">The event data.</param>
    private void OnInkCanvasEditingModeChanged(object sender, RoutedEventArgs e)
    {
        if (_isSettingCanvasMode || sender is not InkCanvas canvas || (InkCanvasEditingMode)GetValue(InkEditingModeProperty)! == canvas.EditingMode)
        {
            return;
        }

        SetValue(InkEditingModeProperty, canvas.EditingMode);
    }

    /// <summary>Moves the listening to the new strokes when the strokes of the ink canvas were replaced.</summary>
    /// <param name="sender">The ink canvas.</param>
    /// <param name="e">The old and the new strokes.</param>
    private void OnInkCanvasStrokesReplaced(object sender, InkCanvasStrokesReplacedEventArgs e)
    {
        StopListenToStrokes(e.PreviousStrokes);
        StartListenToStrokes(e.NewStrokes);
    }

    /// <summary>Updates the annotation with the changed strokes, and has the scroll viewer measure the ink canvas again.</summary>
    /// <param name="sender">The strokes.</param>
    /// <param name="args">The change.</param>
    private void OnInkStrokesChanged(object sender, StrokeCollectionChangedEventArgs args)
    {
        StopListenToStroke(args.Removed);
        StartListenToStroke(args.Added);
        if (args.Removed.Count > 0 || args.Added.Count > 0)
        {
            // The scroll viewer around the canvas shows its scroll bars after the new measure.
            (_listenedCanvas?.ParentVisual as FrameworkElement)?.InvalidateMeasure();
        }

        OnInkDataChanged();
    }

    /// <summary>Copies the text to the annotation, unless the text changed because the annotation did.</summary>
    /// <param name="sender">The text box.</param>
    /// <param name="args">The change.</param>
    private void OnTextChanged(object sender, TextChangedEventArgs args)
    {
        if (_isUpdatingControl)
        {
            return;
        }

        UpdateAnnotationWithNote(XmlToken.Text);
    }
}

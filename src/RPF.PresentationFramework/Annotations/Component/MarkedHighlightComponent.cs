// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/MarkedHighlightComponent.cs.
using System.Windows.Annotations;
using System.Windows.Documents;
using System.Windows.Input;
using System.Xml;

namespace MS.Internal.Annotations.Component;

/// <summary>
/// The anchor of a sticky note: a highlight with a bracket at each end of the anchor. It is active while the selection of the viewer overlaps the anchor
/// or the note that it belongs to has the focus, and it tells the note when the mouse is over the anchor.
/// </summary>
internal sealed class MarkedHighlightComponent : FrameworkElement, IAnnotationComponent
{
    /// <summary>The thickness of the brackets of an inactive anchor.</summary>
    internal const double MarkerStrokeThickness = 1;

    /// <summary>The thickness of the brackets of an active anchor.</summary>
    internal const double ActiveMarkerStrokeThickness = 2;

    /// <summary>The space between the top of the line and the bracket.</summary>
    internal const double MarkerVerticalSpace = 2;

    /// <summary>The width of the tails of a bracket.</summary>
    private const double TailWidth = 3;

    /// <summary>The state bit that is set while the note has the focus.</summary>
    private const int FocusFlag = 1;

    /// <summary>The state bit that is set while the selection overlaps the anchor.</summary>
    private const int SelectedFlag = 2;

    /// <summary>The colour of the anchor of a note.</summary>
    private static readonly Color DefaultAnchorBackground = Color.FromArgb(0x33, 0x80, 0xFF, 0x80);

    /// <summary>The colour of the brackets.</summary>
    private static readonly Color DefaultMarkerColor = Color.FromRgb(0, 0x80, 0);

    /// <summary>The colour of the anchor of a note while it is active.</summary>
    private static readonly Color DefaultActiveAnchorBackground = Color.FromArgb(0x33, 0, 0xFF, 0);

    /// <summary>The element that holds the properties that describe the state of the anchor, a sticky note control.</summary>
    private readonly DependencyObject _host;

    /// <summary>The highlight of the anchor.</summary>
    private readonly HighlightComponent _highlightAnchor;

    /// <summary>The pen of the brackets.</summary>
    private Pen _markerPen = new(RPF.Presentation.FrozenBrushes.Create(DefaultMarkerColor), MarkerStrokeThickness);

    /// <summary>The state bits: the note has the focus, the anchor is selected.</summary>
    private int _state;

    /// <summary>The attached annotation that the component shows.</summary>
    private IAttachedAnnotation? _attachedAnnotation;

    /// <summary>Whether the content of the annotated element changed.</summary>
    private bool _isDirty;

    /// <summary>Whether a bracket is drawn at the start of the anchor, which is when the start of the anchor attached.</summary>
    private bool _hasLeftMarker;

    /// <summary>Whether a bracket is drawn at the end of the anchor, which is when the end of the anchor attached.</summary>
    private bool _hasRightMarker;

    /// <summary>The selection that the component follows.</summary>
    private TextSelection? _selection;

    /// <summary>The element that holds the focus of the viewer and the mouse events, which is the annotated element.</summary>
    private UIElement? _uiParent;

    /// <summary>Initializes a new instance of the <see cref="MarkedHighlightComponent"/> class.</summary>
    /// <param name="type">The annotation type that the component accepts.</param>
    /// <param name="host">The element that holds the state properties, or null to hold them on the component.</param>
    internal MarkedHighlightComponent(XmlQualifiedName type, DependencyObject? host)
    {
        ArgumentNullException.ThrowIfNull(type);
        _host = host ?? this;
        _highlightAnchor = new(1, true, type)
        {
            DefaultBackground = DefaultAnchorBackground,
            DefaultActiveBackground = DefaultActiveAnchorBackground,
        };
        _state = 0;
        SetState();
    }

    /// <summary>Gets a copy of the list of attached annotations of the component.</summary>
    public IList<IAttachedAnnotation> AttachedAnnotations => _attachedAnnotation is null ? [] : [_attachedAnnotation];

    /// <summary>Gets or sets the context the component is hosted in.</summary>
    public IPresentationContext? PresentationContext { get; set; }

    /// <summary>Gets or sets the z-order, which the anchor does not have.</summary>
    public int ZOrder { get => -1; set => _ = value; }

    /// <summary>Gets the element that the component is attached to.</summary>
    public UIElement? AnnotatedElement => _attachedAnnotation?.Parent as UIElement;

    /// <summary>Gets or sets a value indicating whether the content of the annotated element changed, which has the brackets placed again.</summary>
    public bool IsDirty { get => _isDirty; set => SetDirty(value); }

    /// <summary>Gets the highlight of the anchor.</summary>
    internal HighlightComponent HighlightAnchor => _highlightAnchor;

    /// <summary>The anchor has no transform of its own: the brackets are placed when the layout changes.</summary>
    /// <param name="transform">The transform to the annotated element.</param>
    /// <returns>The same transform.</returns>
    public GeneralTransform? GetDesiredTransform(GeneralTransform transform)
    {
        if (_attachedAnnotation is null)
        {
            throw new InvalidOperationException("The anchor has no attached annotation.");
        }

        UpdateGeometry();
        return transform;
    }

    /// <summary>Adds an attached annotation: highlights its text, draws the brackets and follows the selection and the mouse.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    public void AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);
        if (_attachedAnnotation is not null)
        {
            throw new ArgumentException("An anchor holds one attached annotation.", nameof(attachedAnnotation));
        }

        if (attachedAnnotation.AttachedAnchor is not TextAnchor { Start: not null })
        {
            throw new ArgumentException("The attached anchor is not a text anchor.", nameof(attachedAnnotation));
        }

        _attachedAnnotation = attachedAnnotation;
        _hasLeftMarker = (attachedAnnotation.AttachmentLevel & AttachmentLevel.StartPortion) != 0;
        _hasRightMarker = (attachedAnnotation.AttachmentLevel & AttachmentLevel.EndPortion) != 0;
        RegisterAnchor();
    }

    /// <summary>Removes the attached annotation: removes the highlight and the brackets and stops following the selection.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    public void RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);
        if (!ReferenceEquals(attachedAnnotation, _attachedAnnotation))
        {
            throw new ArgumentException("The attached annotation is not the one of the component.", nameof(attachedAnnotation));
        }

        CleanUpAnchor();
    }

    /// <summary>Is not supported: the component manager replaces the component of an attached annotation whose anchor changed.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <param name="previousAttachedAnchor">The previous anchor.</param>
    /// <param name="previousAttachmentLevel">The previous attachment level.</param>
    public void ModifyAttachedAnnotation(IAttachedAnnotation attachedAnnotation, object? previousAttachedAnchor, AttachmentLevel previousAttachmentLevel) =>
        throw new NotSupportedException("An anchor does not modify an attached annotation.");

    /// <summary>Tells the anchor whether the note that it belongs to has the focus, which activates it.</summary>
    /// <param name="focused">True when the note has the focus.</param>
    internal void SetFocused(bool focused) => ChangeState(FocusFlag, focused);

    /// <summary>Draws the brackets at the ends of the anchor.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (_attachedAnnotation is not { Parent: UIElement element, AttachedAnchor: TextAnchor { Start: { } start, End: { } end } })
        {
            return;
        }

        DrawBracket(drawingContext, _hasLeftMarker ? HighlightSurfaces.GetAnchorRectangle(element, start, false) : Rect.Empty, 1);
        DrawBracket(drawingContext, _hasRightMarker ? HighlightSurfaces.GetAnchorRectangle(element, end, true) : Rect.Empty, -1);
    }

    /// <summary>Draws a bracket: a line along the character with a tail at its top and at its bottom.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the character at the end of the anchor.</param>
    /// <param name="direction">1 to open the bracket to the right, -1 to open it to the left.</param>
    private void DrawBracket(DrawingContext drawingContext, Rect bounds, int direction)
    {
        if (bounds.IsEmpty)
        {
            return;
        }

        var top = bounds.Top + MarkerVerticalSpace;
        var bottom = bounds.Bottom;
        var x = direction > 0 ? bounds.Left : bounds.Right;
        var tail = TailWidth * direction;
        drawingContext.DrawLine(_markerPen, new(x, top), new(x, bottom));
        drawingContext.DrawLine(_markerPen, new(x, top), new(x + tail, top));
        drawingContext.DrawLine(_markerPen, new(x, bottom), new(x + tail, bottom));
    }

    /// <summary>Highlights the anchor, hosts the component and starts to follow the selection of the viewer.</summary>
    private void RegisterAnchor()
    {
        var attached = _attachedAnnotation!;
        _highlightAnchor.AddAttachedAnnotation(attached);
        var element = AnnotatedElement;
        if (element is null)
        {
            return;
        }

        UpdateGeometry();
        if (AdornerLayer.GetAdornerLayer(element) is not { } layer)
        {
            throw new InvalidOperationException("The annotated element has no adorner layer to host the anchor in.");
        }

        AdornerPresentationContext.HostComponent(layer, this, element, false);
        _selection = AnnotationHelper.GetTextSelection(AnnotationService.GetServiceCore(element)?.Root);
        _uiParent = element;
        element.MouseMove += OnMouseMove;
        element.MouseLeave += OnMouseLeave;
        if (_selection is null)
        {
            return;
        }

        _selection.Changed += OnSelectionChanged;
        element.GotKeyboardFocus += OnContainerGotFocus;
        element.LostKeyboardFocus += OnContainerLostFocus;
        SetSelected(element.IsKeyboardFocusWithin && _highlightAnchor.IsSelected(_selection));
    }

    /// <summary>Stops following the selection, removes the component from its host, and removes the highlight.</summary>
    private void CleanUpAnchor()
    {
        if (_uiParent is { } parent)
        {
            parent.MouseMove -= OnMouseMove;
            parent.MouseLeave -= OnMouseLeave;
            parent.GotKeyboardFocus -= OnContainerGotFocus;
            parent.LostKeyboardFocus -= OnContainerLostFocus;
            _uiParent = null;
        }

        if (_selection is not null)
        {
            _selection.Changed -= OnSelectionChanged;
            _selection = null;
        }

        PresentationContext?.RemoveFromHost(this, false);
        _highlightAnchor.RemoveAttachedAnnotation(_attachedAnnotation!);
        _hasLeftMarker = false;
        _hasRightMarker = false;
        _attachedAnnotation = null;
    }

    /// <summary>Remembers whether the content of the annotated element changed, and places the brackets again when it did.</summary>
    /// <param name="dirty">The new value.</param>
    private void SetDirty(bool dirty)
    {
        _isDirty = dirty;
        if (!dirty)
        {
            return;
        }

        UpdateGeometry();
    }

    /// <summary>Draws the brackets again.</summary>
    private void UpdateGeometry()
    {
        _highlightAnchor.IsDirty = true;
        _isDirty = false;
        InvalidateVisual();
    }

    /// <summary>Sets whether the selection overlaps the anchor, which activates it when the viewer has the focus.</summary>
    /// <param name="selected">True when the selection overlaps the anchor.</param>
    private void SetSelected(bool selected) => ChangeState(SelectedFlag, selected && _uiParent is { IsKeyboardFocusWithin: true });

    /// <summary>Sets or clears a bit of the state, and changes the colours when the anchor becomes active or inactive.</summary>
    /// <param name="flag">The bit.</param>
    /// <param name="set">True to set the bit, false to clear it.</param>
    private void ChangeState(int flag, bool set)
    {
        var oldState = _state;
        _state = set ? _state | flag : _state & ~flag;
        if ((_state == 0) == (oldState == 0))
        {
            return;
        }

        SetState();
    }

    /// <summary>Changes the colours and the state properties when the anchor becomes active or inactive.</summary>
    private void SetState()
    {
        var active = _state != 0;
        if (_attachedAnnotation is not null)
        {
            _highlightAnchor.Activate(active);
        }

        _markerPen = new(RPF.Presentation.FrozenBrushes.Create(DefaultMarkerColor), active ? ActiveMarkerStrokeThickness : MarkerStrokeThickness);
        _host.SetValue(StickyNoteControl.IsActiveProperty, active);
        InvalidateVisual();
    }

    /// <summary>Activates the anchor again when the viewer gets the focus while the selection overlaps it.</summary>
    /// <param name="sender">The annotated element.</param>
    /// <param name="args">The event data.</param>
    private void OnContainerGotFocus(object sender, KeyboardFocusChangedEventArgs args)
    {
        SetSelected(_selection is not null && _highlightAnchor.IsSelected(_selection));
    }

    /// <summary>Deactivates the anchor when the viewer loses the focus.</summary>
    /// <param name="sender">The annotated element.</param>
    /// <param name="args">The event data.</param>
    private void OnContainerLostFocus(object sender, KeyboardFocusChangedEventArgs args) => SetSelected(false);

    /// <summary>Activates or deactivates the anchor when the selection changes.</summary>
    /// <param name="sender">The selection.</param>
    /// <param name="args">The event data.</param>
    private void OnSelectionChanged(object? sender, EventArgs args)
    {
        SetSelected(_selection is not null && _highlightAnchor.IsSelected(_selection));
    }

    /// <summary>Tells the note whether the mouse is over the anchor.</summary>
    /// <param name="sender">The annotated element.</param>
    /// <param name="args">The event data.</param>
    private void OnMouseMove(object sender, MouseEventArgs args)
    {
        if (_uiParent is null || _attachedAnnotation?.AttachedAnchor is not TextAnchor { Start: { } start } anchor)
        {
            return;
        }

        var over = HighlightSurfaces.TryGetOffsetFromPoint(_uiParent, args.GetPosition(_uiParent), start.Container, out var offset) && anchor.ContainsOffset(offset);
        SetMouseOverAnchor(over);
    }

    /// <summary>Tells the note that the mouse left the anchor when the annotated element lost the mouse capture.</summary>
    /// <param name="sender">The annotated element.</param>
    /// <param name="args">The event data.</param>
    private void OnMouseLeave(object sender, MouseEventArgs args) => SetMouseOverAnchor(false);

    /// <summary>Sets the property of the note that tells whether the mouse is over the anchor.</summary>
    /// <param name="over">True when it is.</param>
    private void SetMouseOverAnchor(bool over)
    {
        (_host as StickyNoteControl)?.SetMouseOverAnchor(over);
    }
}

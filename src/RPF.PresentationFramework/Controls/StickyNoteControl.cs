// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Annotations;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using MS.Internal.Annotations.Component;

namespace System.Windows.Controls;

/// <summary>A control that displays and edits the text or ink of a sticky note annotation.</summary>
/// <remarks>
/// The annotation service creates one for each text or ink sticky note annotation and hosts it in the adorner layer of the viewer. It shows the text or the ink that the annotation
/// holds and saves what the user changes. The template and the style come from PresentationUI.
/// </remarks>
public sealed partial class StickyNoteControl : Control, IAnnotationComponent
{
    /// <summary>Identifies the <see cref="Author"/> dependency property.</summary>
    public static readonly DependencyProperty AuthorProperty;

    /// <summary>Identifies the <see cref="IsExpanded"/> dependency property.</summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded),
        typeof(bool),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(true, OnIsExpandedChanged));

    /// <summary>Identifies the IsActive attached dependency property.</summary>
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.RegisterAttached(
        nameof(IsActive),
        typeof(bool),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the <see cref="IsMouseOverAnchor"/> dependency property.</summary>
    public static readonly DependencyProperty IsMouseOverAnchorProperty;

    /// <summary>Identifies the <see cref="CaptionFontFamily"/> dependency property.</summary>
    public static readonly DependencyProperty CaptionFontFamilyProperty = DependencyProperty.Register(
        nameof(CaptionFontFamily),
        typeof(FontFamily),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontFamily, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the <see cref="CaptionFontSize"/> dependency property.</summary>
    public static readonly DependencyProperty CaptionFontSizeProperty = DependencyProperty.Register(
        nameof(CaptionFontSize),
        typeof(double),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontSize, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the <see cref="CaptionFontStretch"/> dependency property.</summary>
    public static readonly DependencyProperty CaptionFontStretchProperty = DependencyProperty.Register(
        nameof(CaptionFontStretch),
        typeof(FontStretch),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(FontStretches.Normal, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the <see cref="CaptionFontStyle"/> dependency property.</summary>
    public static readonly DependencyProperty CaptionFontStyleProperty = DependencyProperty.Register(
        nameof(CaptionFontStyle),
        typeof(FontStyle),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontStyle, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the <see cref="CaptionFontWeight"/> dependency property.</summary>
    public static readonly DependencyProperty CaptionFontWeightProperty = DependencyProperty.Register(
        nameof(CaptionFontWeight),
        typeof(FontWeight),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontWeight, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the <see cref="PenWidth"/> dependency property.</summary>
    public static readonly DependencyProperty PenWidthProperty = DependencyProperty.Register(
        nameof(PenWidth),
        typeof(double),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(
            new System.Windows.Ink.DrawingAttributes().Width,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
            OnPenWidthChanged));

    /// <summary>Identifies the <see cref="StickyNoteType"/> dependency property.</summary>
    public static readonly DependencyProperty StickyNoteTypeProperty;

    /// <summary>Gets the command that deletes the sticky note.</summary>
    public static readonly RoutedCommand DeleteNoteCommand = new("DeleteNote", typeof(StickyNoteControl));

    /// <summary>Gets the command that switches the sticky note to ink editing.</summary>
    public static readonly RoutedCommand InkCommand = new("Ink", typeof(StickyNoteControl));

    /// <summary>The qualified name of text sticky note annotations.</summary>
    public static readonly XmlQualifiedName TextSchemaName = new("TextStickyNote", AnnotationNamespace);

    /// <summary>The qualified name of ink sticky note annotations.</summary>
    public static readonly XmlQualifiedName InkSchemaName = new("InkStickyNote", AnnotationNamespace);

    /// <summary>The XML namespace of sticky note annotation types.</summary>
    private const string AnnotationNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/base";

    /// <summary>Identifies the read-only <see cref="Author"/> dependency property.</summary>
    private static readonly DependencyPropertyKey AuthorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Author),
        typeof(string),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Identifies the read-only <see cref="IsMouseOverAnchor"/> dependency property.</summary>
    private static readonly DependencyPropertyKey IsMouseOverAnchorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsMouseOverAnchor),
        typeof(bool),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the read-only <see cref="StickyNoteType"/> dependency property.</summary>
    private static readonly DependencyPropertyKey StickyNoteTypePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(StickyNoteType),
        typeof(StickyNoteType),
        typeof(StickyNoteControl),
        new FrameworkPropertyMetadata(StickyNoteType.Text));

    /// <summary>Initializes static members of the <see cref="StickyNoteControl"/> class.</summary>
    static StickyNoteControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(new ComponentResourceKey(typeof(PresentationUIStyleResources), "StickyNoteControlStyleKey")));
        AuthorProperty = AuthorPropertyKey.DependencyProperty;
        IsMouseOverAnchorProperty = IsMouseOverAnchorPropertyKey.DependencyProperty;
        StickyNoteTypeProperty = StickyNoteTypePropertyKey.DependencyProperty;
        CommandManager.RegisterClassCommandBinding(
            typeof(StickyNoteControl),
            new(DeleteNoteCommand, OnCommandExecuted, OnQueryCommandEnabled));
        CommandManager.RegisterClassCommandBinding(
            typeof(StickyNoteControl),
            new(InkCommand, OnCommandExecuted, OnQueryCommandEnabled));
        IsTabStopProperty.OverrideMetadata(typeof(StickyNoteControl), new FrameworkPropertyMetadata(false));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(StickyNoteControl), new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));
        ForegroundProperty.OverrideMetadata(typeof(StickyNoteControl), new FrameworkPropertyMetadata(OnFontPropertyChanged));
        FontFamilyProperty.OverrideMetadata(typeof(StickyNoteControl), new FrameworkPropertyMetadata(OnFontPropertyChanged));
        FontSizeProperty.OverrideMetadata(typeof(StickyNoteControl), new FrameworkPropertyMetadata(OnFontPropertyChanged));
        FontStretchProperty.OverrideMetadata(typeof(StickyNoteControl), new FrameworkPropertyMetadata(OnFontPropertyChanged));
        FontStyleProperty.OverrideMetadata(typeof(StickyNoteControl), new FrameworkPropertyMetadata(OnFontPropertyChanged));
        FontWeightProperty.OverrideMetadata(typeof(StickyNoteControl), new FrameworkPropertyMetadata(OnFontPropertyChanged));
        RegisterInputHandlers();
    }

    /// <summary>Initializes a new instance of the <see cref="StickyNoteControl"/> class.</summary>
    /// <param name="type">The kind of content the note holds.</param>
    internal StickyNoteControl(StickyNoteType type) => SetValue(StickyNoteTypePropertyKey, type);

    /// <summary>Initializes a new instance of the <see cref="StickyNoteControl"/> class.</summary>
    private StickyNoteControl()
        : this(StickyNoteType.Text)
    {
    }

    /// <summary>Gets the author of the note.</summary>
    public string Author => (string)GetValue(AuthorProperty)!;

    /// <summary>Gets or sets a value indicating whether the note is expanded.</summary>
    public bool IsExpanded { get => (bool)GetValue(IsExpandedProperty)!; set => SetValue(IsExpandedProperty, value); }

    /// <summary>Gets a value indicating whether the note, or an ancestor note, has the keyboard focus.</summary>
    public bool IsActive => (bool)GetValue(IsActiveProperty)!;

    /// <summary>Gets a value indicating whether the mouse is over the anchor of the note.</summary>
    public bool IsMouseOverAnchor => (bool)GetValue(IsMouseOverAnchorProperty)!;

    /// <summary>Gets or sets the font family of the caption.</summary>
    public FontFamily CaptionFontFamily { get => (FontFamily)GetValue(CaptionFontFamilyProperty)!; set => SetValue(CaptionFontFamilyProperty, value); }

    /// <summary>Gets or sets the font size of the caption.</summary>
    public double CaptionFontSize { get => (double)GetValue(CaptionFontSizeProperty)!; set => SetValue(CaptionFontSizeProperty, value); }

    /// <summary>Gets or sets the font stretch of the caption.</summary>
    public FontStretch CaptionFontStretch { get => (FontStretch)GetValue(CaptionFontStretchProperty)!; set => SetValue(CaptionFontStretchProperty, value); }

    /// <summary>Gets or sets the font style of the caption.</summary>
    public FontStyle CaptionFontStyle { get => (FontStyle)GetValue(CaptionFontStyleProperty)!; set => SetValue(CaptionFontStyleProperty, value); }

    /// <summary>Gets or sets the font weight of the caption.</summary>
    public FontWeight CaptionFontWeight { get => (FontWeight)GetValue(CaptionFontWeightProperty)!; set => SetValue(CaptionFontWeightProperty, value); }

    /// <summary>Gets or sets the width of the pen used for ink notes.</summary>
    public double PenWidth { get => (double)GetValue(PenWidthProperty)!; set => SetValue(PenWidthProperty, value); }

    /// <summary>Gets the kind of content the note holds.</summary>
    public StickyNoteType StickyNoteType => (StickyNoteType)GetValue(StickyNoteTypeProperty)!;

    /// <summary>Gets the anchor of the note, or <see langword="null"/> when the note is not attached to an annotation.</summary>
    public IAnchorInfo? AnchorInfo => _attachedAnnotation;

    /// <summary>Gets a value indicating whether the current template has been applied.</summary>
    internal bool TemplateApplied { get; private set; }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        TemplateApplied = true;
        ConnectTemplateParts();
    }

    /// <summary>Resets template related state when the template changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected override void OnTemplateChanged(ControlTemplate? oldTemplate, ControlTemplate? newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);
        TemplateApplied = false;
        ClearCachedControls();
    }

    /// <summary>Tells the anchor that the note has or has lost the focus, and gives the ink the editing mode that the focus allows.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);

        // The focus that moved to a context menu of the note is still the focus of the note.
        if (Keyboard.FocusedElement is ContextMenu { PlacementTarget: { } target } && target.IsDescendantOf(this))
        {
            return;
        }

        UpdateInkCanvasEditingMode();

        // An attached note is active while its anchor is, which the anchor tracks: the note has the focus or the selection overlaps the anchor.
        if (_anchor is null)
        {
            SetValue(IsActiveProperty, IsKeyboardFocusWithin);
            return;
        }

        _anchor.SetFocused(IsKeyboardFocusWithin);
    }

    /// <summary>Brings an expanded note to the front when it gets the focus, and moves the focus to its text or ink.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        _ = ApplyTemplate();
        if (!IsExpanded)
        {
            return;
        }

        BringToFront();
        if (!ReferenceEquals(e.NewFocus, this) || _content?.InnerControl is not { IsKeyboardFocused: false } inner)
        {
            return;
        }

        _ = inner.Focus();
    }
}

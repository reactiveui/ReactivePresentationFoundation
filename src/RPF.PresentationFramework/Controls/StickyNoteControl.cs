// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Annotations;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;

namespace System.Windows.Controls;

/// <summary>A control that displays and edits the text or ink of a sticky note annotation.</summary>
/// <remarks>
/// Annotations are not supported, so the control works standalone: <see cref="AnchorInfo"/> is <see langword="null"/>
/// and the delete command is never enabled. The template and the style come from PresentationUI.
/// </remarks>
public sealed class StickyNoteControl : Control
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
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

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
    public IAnchorInfo? AnchorInfo => AttachedAnchor;

    /// <summary>Gets or sets the anchor the note is attached to.</summary>
    internal IAnchorInfo? AttachedAnchor { get; set; }

    /// <summary>Gets a value indicating whether the current template has been applied.</summary>
    internal bool TemplateApplied { get; private set; }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        TemplateApplied = true;
    }

    /// <summary>Resets template related state when the template changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected override void OnTemplateChanged(ControlTemplate? oldTemplate, ControlTemplate? newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);
        TemplateApplied = false;
    }

    /// <summary>Tracks whether the note is active.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        SetValue(IsActiveProperty, IsKeyboardFocusWithin);
    }

    /// <summary>Ensures the template is applied when the note receives the focus.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        _ = ApplyTemplate();
    }

    /// <summary>Re-queries the commands when the note is expanded or collapsed.</summary>
    /// <param name="d">The note.</param>
    /// <param name="e">The change data.</param>
    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        CommandManager.InvalidateRequerySuggested();

    /// <summary>Handles a command; without annotation support there is nothing to execute.</summary>
    /// <param name="sender">The note.</param>
    /// <param name="e">The event data.</param>
    private static void OnCommandExecuted(object sender, ExecutedRoutedEventArgs e) => e.Handled = true;

    /// <summary>Determines whether a command is enabled.</summary>
    /// <param name="sender">The note.</param>
    /// <param name="e">The event data.</param>
    private static void OnQueryCommandEnabled(object sender, CanExecuteRoutedEventArgs e)
    {
        if (sender is not StickyNoteControl note)
        {
            return;
        }

        e.CanExecute = e.Command == DeleteNoteCommand
            ? note.AnchorInfo is not null
            : note.IsExpanded && note.StickyNoteType == StickyNoteType.Ink;
        e.Handled = true;
    }
}

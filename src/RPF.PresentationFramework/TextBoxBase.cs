// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Provides common editable-text control properties.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares this class abstract with only virtual members.")]
public abstract partial class TextBoxBase : Control
{
    /// <summary>Identifies the read-only state.</summary>
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(nameof(IsReadOnly), typeof(bool), typeof(TextBoxBase), new(false));

    /// <summary>Identifies whether tabs are accepted as text.</summary>
    public static readonly DependencyProperty AcceptsTabProperty = DependencyProperty.Register(nameof(AcceptsTab), typeof(bool), typeof(TextBoxBase), new(false));

    /// <summary>Identifies horizontal scrolling behavior.</summary>
    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty = DependencyProperty.Register(
        nameof(HorizontalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Hidden, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsValidScrollVisibility);

    /// <summary>Identifies vertical scrolling behavior.</summary>
    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty = DependencyProperty.Register(
        nameof(VerticalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Hidden, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsValidScrollVisibility);

    /// <summary>Identifies changes to editable text.</summary>
    public static readonly RoutedEvent TextChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(TextChanged),
        RoutingStrategy.Bubble,
        typeof(TextChangedEventHandler),
        typeof(TextBoxBase));

    /// <summary>Identifies changes to selection boundaries or formatting.</summary>
    public static readonly RoutedEvent SelectionChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(SelectionChanged),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(TextBoxBase));

    /// <summary>Gets or sets horizontal scrolling behavior.</summary>
    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty)!;
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    /// <summary>Gets or sets vertical scrolling behavior.</summary>
    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty)!;
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    /// <summary>Gets or sets whether user input can change text.</summary>
    public bool IsReadOnly { get => (bool?)GetValue(IsReadOnlyProperty) ?? false; set => SetValue(IsReadOnlyProperty, value); }

    /// <summary>Gets or sets whether the tab key inserts text.</summary>
    public bool AcceptsTab { get => (bool?)GetValue(AcceptsTabProperty) ?? false; set => SetValue(AcceptsTabProperty, value); }

    /// <summary>Publishes a selection change.</summary>
    /// <param name = "e">The selection change.</param>
    protected virtual void OnSelectionChanged(RoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (IsInChangeBlock)
        {
            _changeBlockSelectionChanged = true;
            return;
        }

        e.RoutedEvent = SelectionChangedEvent;
        e.Source = this;
        RaiseEvent(e);
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        PeekAutomationPeer()?.RaiseAutomationEvent(Automation.Peers.AutomationEvents.TextPatternOnTextSelectionChanged);
    }

    /// <summary>Publishes changes to the editable text.</summary>
    /// <param name = "e">The text change.</param>
    protected virtual void OnTextChanged(TextChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (IsInChangeBlock)
        {
            _changeBlockTextChanged ??= e;
            foreach (var change in e.Changes)
            {
                (_changeBlockChanges ??= new()).Add(change.Offset, change.RemovedLength, change.AddedLength);
            }

            return;
        }

        _spellSession?.NotifyTextChanged();
        e.RoutedEvent = TextChangedEvent;
        e.Source = this;
        RaiseEvent(e);
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        PeekAutomationPeer()?.RaiseAutomationEvent(Automation.Peers.AutomationEvents.TextPatternOnTextChanged);
    }

    /// <summary>Validates a scrolling visibility value.</summary>
    /// <param name="value">The candidate value.</param>
    /// <returns>Whether it is a declared scrolling behavior.</returns>
    private static bool IsValidScrollVisibility(object? value) => value is ScrollBarVisibility.Disabled or ScrollBarVisibility.Hidden or ScrollBarVisibility.Auto or ScrollBarVisibility.Visible;
}

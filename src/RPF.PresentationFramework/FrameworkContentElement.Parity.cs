// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace System.Windows;

#nullable disable

/// <summary>Provides cursor, loaded state, tool tip, storyboard and data transfer members of the WPF framework content element.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Identifies the binding group inherited by this element and its descendants.</summary>
    public static readonly DependencyProperty BindingGroupProperty = FrameworkElement.BindingGroupProperty.AddOwner(
        typeof(FrameworkContentElement),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the cursor shown when the mouse is over this element.</summary>
    public static readonly DependencyProperty CursorProperty = FrameworkElement.CursorProperty.AddOwner(
        typeof(FrameworkContentElement),
        new FrameworkPropertyMetadata(null, 0, CursorQuery.OnChanged));

    /// <summary>Identifies the property that forces the cursor on child elements.</summary>
    public static readonly DependencyProperty ForceCursorProperty = FrameworkElement.ForceCursorProperty.AddOwner(
        typeof(FrameworkContentElement),
        new FrameworkPropertyMetadata(false, 0, CursorQuery.OnChanged));

    /// <summary>Identifies the property that suppresses theme style selection.</summary>
    public static readonly DependencyProperty OverridesDefaultStyleProperty = FrameworkElement.OverridesDefaultStyleProperty.AddOwner(typeof(FrameworkContentElement));

    /// <summary>Identifies the loaded event.</summary>
    public static readonly RoutedEvent LoadedEvent = FrameworkElement.LoadedEvent.AddOwner(typeof(FrameworkContentElement));

    /// <summary>Identifies the unloaded event.</summary>
    public static readonly RoutedEvent UnloadedEvent = FrameworkElement.UnloadedEvent.AddOwner(typeof(FrameworkContentElement));

    /// <summary>Identifies the event raised when a tool tip opens.</summary>
    public static readonly RoutedEvent ToolTipOpeningEvent = Controls.ToolTipService.ToolTipOpeningEvent.AddOwner(typeof(FrameworkContentElement));

    /// <summary>Identifies the event raised when a tool tip closes.</summary>
    public static readonly RoutedEvent ToolTipClosingEvent = Controls.ToolTipService.ToolTipClosingEvent.AddOwner(typeof(FrameworkContentElement));

    /// <summary>Identifies the key used to look up the theme style.</summary>
    protected internal static readonly DependencyProperty DefaultStyleKeyProperty = FrameworkElement.DefaultStyleKeyProperty.AddOwner(typeof(FrameworkContentElement));

    /// <summary>Occurs when this element is laid out and ready for interaction.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Pinned WPF metadata requires the canonical delegate identity.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Pinned WPF metadata requires the canonical delegate identity.")]
    public event RoutedEventHandler Loaded
    {
        add => AddHandler(LoadedEvent, value);
        remove => RemoveHandler(LoadedEvent, value);
    }

    /// <summary>Occurs when this element is removed from a presentation tree.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Pinned WPF metadata requires the canonical delegate identity.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Pinned WPF metadata requires the canonical delegate identity.")]
    public event RoutedEventHandler Unloaded
    {
        add => AddHandler(UnloadedEvent, value);
        remove => RemoveHandler(UnloadedEvent, value);
    }

    /// <summary>Occurs when a value is transferred from the source of a binding with NotifyOnSourceUpdated.</summary>
    public event EventHandler<DataTransferEventArgs> SourceUpdated
    {
        add => AddHandler(Binding.SourceUpdatedEvent, value);
        remove => RemoveHandler(Binding.SourceUpdatedEvent, value);
    }

    /// <summary>Occurs when a value is transferred to the target of a binding with NotifyOnTargetUpdated.</summary>
    public event EventHandler<DataTransferEventArgs> TargetUpdated
    {
        add => AddHandler(Binding.TargetUpdatedEvent, value);
        remove => RemoveHandler(Binding.TargetUpdatedEvent, value);
    }

    /// <summary>Occurs when a tool tip is about to open on this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Pinned WPF metadata requires the canonical delegate identity.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Pinned WPF metadata requires the canonical delegate identity.")]
    public event ToolTipEventHandler ToolTipOpening
    {
        add => AddHandler(ToolTipOpeningEvent, value);
        remove => RemoveHandler(ToolTipOpeningEvent, value);
    }

    /// <summary>Occurs when a tool tip is about to close on this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Pinned WPF metadata requires the canonical delegate identity.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Pinned WPF metadata requires the canonical delegate identity.")]
    public event ToolTipEventHandler ToolTipClosing
    {
        add => AddHandler(ToolTipClosingEvent, value);
        remove => RemoveHandler(ToolTipClosingEvent, value);
    }

    /// <summary>Gets or sets the binding group used by bindings on this element.</summary>
    public BindingGroup BindingGroup
    {
        get => (BindingGroup)GetValue(BindingGroupProperty);
        set => SetValue(BindingGroupProperty, value);
    }

    /// <summary>Gets or sets the cursor shown when the mouse is over this element.</summary>
    public Cursor Cursor
    {
        get => (Cursor)GetValue(CursorProperty);
        set => SetValue(CursorProperty, value);
    }

    /// <summary>Gets or sets whether this element's cursor is also used by descendants.</summary>
    public bool ForceCursor
    {
        get => (bool)GetValue(ForceCursorProperty)!;
        set => SetValue(ForceCursorProperty, value);
    }

    /// <summary>Gets or sets whether theme style selection is suppressed.</summary>
    public bool OverridesDefaultStyle
    {
        get => (bool)GetValue(OverridesDefaultStyleProperty)!;
        set => SetValue(OverridesDefaultStyleProperty, value);
    }

    /// <summary>Gets whether the nearest framework ancestor has been loaded.</summary>
    public bool IsLoaded
    {
        get
        {
            var current = Parent;
            while (current is FrameworkContentElement content)
            {
                current = content.Parent;
            }

            return current is FrameworkElement element && element.IsLoaded;
        }
    }

    /// <summary>Gets the template parent, which is always null for content elements.</summary>
    public DependencyObject TemplatedParent => null;

    /// <summary>Gets or sets the key used to look up the theme style.</summary>
    protected internal object DefaultStyleKey
    {
        get => GetValue(DefaultStyleKeyProperty);
        set => SetValue(DefaultStyleKeyProperty, value);
    }

    /// <summary>Begins an animation storyboard with this element as the containing object.</summary>
    /// <param name="storyboard">The storyboard to begin.</param>
    public void BeginStoryboard(Storyboard storyboard) => BeginStoryboard(storyboard, HandoffBehavior.SnapshotAndReplace, false);

    /// <summary>Begins an animation storyboard with this element as the containing object.</summary>
    /// <param name="storyboard">The storyboard to begin.</param>
    /// <param name="handoffBehavior">How the new animations interact with existing ones.</param>
    public void BeginStoryboard(Storyboard storyboard, HandoffBehavior handoffBehavior) => BeginStoryboard(storyboard, handoffBehavior, false);

    /// <summary>Begins an animation storyboard with this element as the containing object.</summary>
    /// <param name="storyboard">The storyboard to begin.</param>
    /// <param name="handoffBehavior">How the new animations interact with existing ones.</param>
    /// <param name="isControllable">Whether the storyboard can be controlled after it begins.</param>
    public void BeginStoryboard(Storyboard storyboard, HandoffBehavior handoffBehavior, bool isControllable)
    {
        ArgumentNullException.ThrowIfNull(storyboard);
        storyboard.Begin(this, handoffBehavior, isControllable);
    }

    /// <summary>Requests that this element become visible within scrollable ancestors.</summary>
    public void BringIntoView()
    {
        VerifyAccess();
        if (KeyboardNavigation.GetContentRectangles(this, out var host) is { Count: > 0 } rectangles && host is FrameworkElement hostElement)
        {
            hostElement.BringIntoView(rectangles[0]);
            return;
        }

        RaiseEvent(new RequestBringIntoViewEventArgs(this, Rect.Empty) { RoutedEvent = FrameworkElement.RequestBringIntoViewEvent });
    }

    /// <summary>Re-evaluates the style selected for this element.</summary>
    public void UpdateDefaultStyle() => RefreshContentStyle();

    /// <summary>Raises the ToolTipOpening notification for this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnToolTipOpening(ToolTipEventArgs e)
    {
    }

    /// <summary>Raises the ToolTipClosing notification for this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnToolTipClosing(ToolTipEventArgs e)
    {
    }
}

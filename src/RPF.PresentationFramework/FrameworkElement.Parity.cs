// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace System.Windows;

#nullable disable

/// <summary>Provides cursor, tool tip, storyboard, trigger and data transfer members of the WPF framework element.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the cursor shown when the mouse is over this element.</summary>
    public static readonly DependencyProperty CursorProperty = DependencyProperty.Register(
        nameof(Cursor),
        typeof(Cursor),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(null, 0, CursorQuery.OnChanged));

    /// <summary>Identifies the property that forces the cursor on child elements.</summary>
    public static readonly DependencyProperty ForceCursorProperty = DependencyProperty.Register(
        nameof(ForceCursor),
        typeof(bool),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(false, 0, CursorQuery.OnChanged));

    /// <summary>Identifies the event raised when a tool tip opens.</summary>
    public static readonly RoutedEvent ToolTipOpeningEvent = Controls.ToolTipService.ToolTipOpeningEvent.AddOwner(typeof(FrameworkElement));

    /// <summary>Identifies the event raised when a tool tip closes.</summary>
    public static readonly RoutedEvent ToolTipClosingEvent = Controls.ToolTipService.ToolTipClosingEvent.AddOwner(typeof(FrameworkElement));

    /// <summary>Stores the lazily created trigger collection.</summary>
    private TriggerCollection _triggers;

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

    /// <summary>Gets the collection of event triggers declared directly on this element.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TriggerCollection Triggers => _triggers ??= new(this);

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

    /// <summary>Re-evaluates the style selected for this element.</summary>
    public void UpdateDefaultStyle()
    {
        _themeStyleInitialized = true;
        RefreshResources();
    }

    /// <summary>Reports whether Triggers participates in serialization.</summary>
    /// <returns>Whether any trigger has been declared.</returns>
    public bool ShouldSerializeTriggers() => _triggers is { Count: > 0 };

    /// <summary>Responds after an effective style and its setters change.</summary>
    /// <param name="oldStyle">The previous effective style.</param>
    /// <param name="newStyle">The newly effective style.</param>
    protected internal virtual void OnStyleChanged(Style oldStyle, Style newStyle)
    {
    }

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

    /// <summary>Responds when a child requests that this parent re-evaluate its layout.</summary>
    /// <param name="child">The child that invalidated its layout.</param>
    protected virtual void ParentLayoutInvalidated(UIElement child)
    {
    }

    /// <summary>Raises a lifetime event on every content element in the logical subtree of an element.</summary>
    /// <param name="element">The element whose logical content descendants are notified.</param>
    /// <param name="routedEvent">The loaded or unloaded event.</param>
    private static void RaiseOnContentDescendants(FrameworkElement element, RoutedEvent routedEvent)
    {
        var children = element.LogicalChildren;
        while (children?.MoveNext() == true)
        {
            if (children.Current is FrameworkContentElement content)
            {
                RaiseOnContentSubtree(content, routedEvent);
            }
        }
    }

    /// <summary>Raises a lifetime event on a content element and its content descendants.</summary>
    /// <param name="content">The content element.</param>
    /// <param name="routedEvent">The loaded or unloaded event.</param>
    private static void RaiseOnContentSubtree(FrameworkContentElement content, RoutedEvent routedEvent)
    {
        content.RaiseEvent(new(routedEvent) { Source = content });
        var children = content.LogicalChildren;
        while (children?.MoveNext() == true)
        {
            if (children.Current is FrameworkContentElement child)
            {
                RaiseOnContentSubtree(child, routedEvent);
            }
        }
    }
}

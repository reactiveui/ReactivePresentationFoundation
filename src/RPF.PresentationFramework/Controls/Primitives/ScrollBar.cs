// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <summary>Scrolls a range through line, page and thumb moves, and raises a scroll event for each move.</summary>
public class ScrollBar : RangeBase
{
    /// <summary>Identifies the Orientation dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(ScrollBar),
        new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the ViewportSize dependency property.</summary>
    public static readonly DependencyProperty ViewportSizeProperty = DependencyProperty.Register(
        nameof(ViewportSize),
        typeof(double),
        typeof(ScrollBar),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the Scroll routed event.</summary>
    public static readonly RoutedEvent ScrollEvent = EventManager.RegisterRoutedEvent(
        nameof(Scroll),
        RoutingStrategy.Bubble,
        typeof(ScrollEventHandler),
        typeof(ScrollBar));

    /// <summary>Identifies the command that defers a scroll to a horizontal offset.</summary>
    public static readonly RoutedCommand DeferScrollToHorizontalOffsetCommand = new("DeferScrollToHorizontalOffset", typeof(ScrollBar));

    /// <summary>Identifies the command that defers a scroll to a vertical offset.</summary>
    public static readonly RoutedCommand DeferScrollToVerticalOffsetCommand = new("DeferScrollToVerticalOffset", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one line down.</summary>
    public static readonly RoutedCommand LineDownCommand = new("LineDown", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one line left.</summary>
    public static readonly RoutedCommand LineLeftCommand = new("LineLeft", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one line right.</summary>
    public static readonly RoutedCommand LineRightCommand = new("LineRight", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one line up.</summary>
    public static readonly RoutedCommand LineUpCommand = new("LineUp", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one page down.</summary>
    public static readonly RoutedCommand PageDownCommand = new("PageDown", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one page left.</summary>
    public static readonly RoutedCommand PageLeftCommand = new("PageLeft", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one page right.</summary>
    public static readonly RoutedCommand PageRightCommand = new("PageRight", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one page up.</summary>
    public static readonly RoutedCommand PageUpCommand = new("PageUp", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the element that has focus.</summary>
    public static readonly RoutedCommand ScrollHereCommand = new("ScrollHere", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the bottom.</summary>
    public static readonly RoutedCommand ScrollToBottomCommand = new("ScrollToBottom", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the end.</summary>
    public static readonly RoutedCommand ScrollToEndCommand = new("ScrollToEnd", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the start.</summary>
    public static readonly RoutedCommand ScrollToHomeCommand = new("ScrollToHome", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to a horizontal offset.</summary>
    public static readonly RoutedCommand ScrollToHorizontalOffsetCommand = new("ScrollToHorizontalOffset", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the left end.</summary>
    public static readonly RoutedCommand ScrollToLeftEndCommand = new("ScrollToLeftEnd", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the right end.</summary>
    public static readonly RoutedCommand ScrollToRightEndCommand = new("ScrollToRightEnd", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the top.</summary>
    public static readonly RoutedCommand ScrollToTopCommand = new("ScrollToTop", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to a vertical offset.</summary>
    public static readonly RoutedCommand ScrollToVerticalOffsetCommand = new("ScrollToVerticalOffset", typeof(ScrollBar));

    /// <summary>Registers the class command bindings of every scroll command.</summary>
    static ScrollBar()
    {
        RegisterMove(LineUpCommand, ScrollEventType.SmallDecrement, static bar => bar.Value - bar.SmallChange);
        RegisterMove(LineLeftCommand, ScrollEventType.SmallDecrement, static bar => bar.Value - bar.SmallChange);
        RegisterMove(LineDownCommand, ScrollEventType.SmallIncrement, static bar => bar.Value + bar.SmallChange);
        RegisterMove(LineRightCommand, ScrollEventType.SmallIncrement, static bar => bar.Value + bar.SmallChange);
        RegisterMove(PageUpCommand, ScrollEventType.LargeDecrement, static bar => bar.Value - bar.LargeChange);
        RegisterMove(PageLeftCommand, ScrollEventType.LargeDecrement, static bar => bar.Value - bar.LargeChange);
        RegisterMove(PageDownCommand, ScrollEventType.LargeIncrement, static bar => bar.Value + bar.LargeChange);
        RegisterMove(PageRightCommand, ScrollEventType.LargeIncrement, static bar => bar.Value + bar.LargeChange);
        RegisterMove(ScrollToTopCommand, ScrollEventType.First, static bar => bar.Minimum);
        RegisterMove(ScrollToHomeCommand, ScrollEventType.First, static bar => bar.Minimum);
        RegisterMove(ScrollToLeftEndCommand, ScrollEventType.First, static bar => bar.Minimum);
        RegisterMove(ScrollToBottomCommand, ScrollEventType.Last, static bar => bar.Maximum);
        RegisterMove(ScrollToEndCommand, ScrollEventType.Last, static bar => bar.Maximum);
        RegisterMove(ScrollToRightEndCommand, ScrollEventType.Last, static bar => bar.Maximum);
        RegisterOffsetMove(ScrollToVerticalOffsetCommand, ScrollEventType.ThumbPosition);
        RegisterOffsetMove(ScrollToHorizontalOffsetCommand, ScrollEventType.ThumbPosition);
        RegisterOffsetMove(DeferScrollToVerticalOffsetCommand, ScrollEventType.ThumbTrack);
        RegisterOffsetMove(DeferScrollToHorizontalOffsetCommand, ScrollEventType.ThumbTrack);
    }

    /// <summary>Raised when the scroll bar scrolls.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 declares Scroll with the ScrollEventHandler delegate, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 declares Scroll with the ScrollEventHandler delegate, so the public contract keeps it.")]
    public event ScrollEventHandler Scroll
    {
        add => AddHandler(ScrollEvent, value);
        remove => RemoveHandler(ScrollEvent, value);
    }

    /// <summary>Gets or sets the orientation of the scroll bar.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty)!;
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets the track of the scroll bar, which the template supplies.</summary>
    public Track? Track { get; private set; }

    /// <summary>Gets or sets the size of the visible part of the content, in the range units.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double ViewportSize
    {
        get => (double)GetValue(ViewportSizeProperty)!;
        set => SetValue(ViewportSizeProperty, value);
    }

    /// <summary>Gets whether the scroll bar is enabled, which the base control determines.</summary>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ScrollBar, so the public surface must keep it.")]
    protected override bool IsEnabledCore => base.IsEnabledCore;

    /// <summary>Gets the track from the template.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        Track = GetTemplateChild("PART_Track") as Track;
    }

    /// <summary>Creates the automation peer of the scroll bar.</summary>
    /// <returns>The scroll bar automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new ScrollBarAutomationPeer(this);

    /// <summary>Handles a context menu opening with the base behaviour.</summary>
    /// <param name="e">The context menu event.</param>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ScrollBar, so the public surface must keep it.")]
    protected override void OnContextMenuOpening(ContextMenuEventArgs e) => base.OnContextMenuOpening(e);

    /// <summary>Handles a context menu closing with the base behaviour.</summary>
    /// <param name="e">The context menu event.</param>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ScrollBar, so the public surface must keep it.")]
    protected override void OnContextMenuClosing(ContextMenuEventArgs e) => base.OnContextMenuClosing(e);

    /// <summary>Handles a preview of a left button press with the base behaviour.</summary>
    /// <param name="e">The mouse event.</param>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ScrollBar, so the public surface must keep it.")]
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e) => base.OnPreviewMouseLeftButtonDown(e);

    /// <summary>Handles a preview of a right button release with the base behaviour.</summary>
    /// <param name="e">The mouse event.</param>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ScrollBar, so the public surface must keep it.")]
    protected override void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e) => base.OnPreviewMouseRightButtonUp(e);

    /// <summary>Registers a class command that moves to a value computed from the scroll bar.</summary>
    /// <param name="command">The command.</param>
    /// <param name="scrollEventType">The kind of move.</param>
    /// <param name="target">Computes the requested value from the scroll bar.</param>
    private static void RegisterMove(RoutedCommand command, ScrollEventType scrollEventType, Func<ScrollBar, double> target) =>
        CommandManager.RegisterClassCommandBinding(
            typeof(ScrollBar),
            new(command, (sender, _) => ((ScrollBar)sender).MoveTo(scrollEventType, target((ScrollBar)sender))));

    /// <summary>Registers a class command that moves to the offset in its parameter.</summary>
    /// <param name="command">The command.</param>
    /// <param name="scrollEventType">The kind of move.</param>
    private static void RegisterOffsetMove(RoutedCommand command, ScrollEventType scrollEventType) =>
        CommandManager.RegisterClassCommandBinding(
            typeof(ScrollBar),
            new(command, (sender, e) => MoveToOffset((ScrollBar)sender, scrollEventType, e.Parameter)));

    /// <summary>Moves a scroll bar to the offset in a command parameter, when the parameter is a number.</summary>
    /// <param name="scrollBar">The scroll bar.</param>
    /// <param name="scrollEventType">The kind of move.</param>
    /// <param name="parameter">The command parameter.</param>
    private static void MoveToOffset(ScrollBar scrollBar, ScrollEventType scrollEventType, object? parameter)
    {
        if (parameter is not double offset)
        {
            return;
        }

        scrollBar.MoveTo(scrollEventType, offset);
    }

    /// <summary>Sets the value, constrained to the range, and raises the scroll event with the new value.</summary>
    /// <param name="scrollEventType">The kind of move.</param>
    /// <param name="newValue">The requested value.</param>
    private void MoveTo(ScrollEventType scrollEventType, double newValue)
    {
        Value = newValue;
        RaiseEvent(new ScrollEventArgs(scrollEventType, Value) { RoutedEvent = ScrollEvent, Source = this });
    }
}

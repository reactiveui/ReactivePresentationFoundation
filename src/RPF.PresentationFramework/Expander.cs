// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Expander.cs.
namespace System.Windows.Controls;

/// <summary>Displays a header that expands or collapses its content.</summary>
public partial class Expander : HeaderedContentControl
{
    /// <summary>Identifies the expanded state.</summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded),
        typeof(bool),
        typeof(Expander),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal,
            OnIsExpandedChanged));

    /// <summary>Identifies the expansion direction.</summary>
    public static readonly DependencyProperty ExpandDirectionProperty = DependencyProperty.Register(
        nameof(ExpandDirection),
        typeof(ExpandDirection),
        typeof(Expander),
        new FrameworkPropertyMetadata(ExpandDirection.Down, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault),
        static value => value is ExpandDirection.Down or ExpandDirection.Up or ExpandDirection.Left or ExpandDirection.Right);

    /// <summary>Identifies the expanded routed event.</summary>
    public static readonly RoutedEvent ExpandedEvent = EventManager.RegisterRoutedEvent(
        nameof(Expanded),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(Expander));

    /// <summary>Identifies the collapsed routed event.</summary>
    public static readonly RoutedEvent CollapsedEvent = EventManager.RegisterRoutedEvent(
        nameof(Collapsed),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(Expander));

    /// <summary>The name of the toggle button of the template that shows the header and toggles the expanded state.</summary>
    private const string ExpanderToggleButtonTemplateName = "HeaderSite";

    /// <summary>Stores the toggle button of the applied template.</summary>
    private Primitives.ToggleButton? _expanderToggleButton;

    /// <summary>Initializes the default style key and removes the expander from the tab order, as its header button is the tab stop.</summary>
    static Expander()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Expander), new FrameworkPropertyMetadata(typeof(Expander)));
        IsTabStopProperty.OverrideMetadata(typeof(Expander), new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets whether the content is expanded.</summary>
    public bool IsExpanded { get => (bool)GetValue(IsExpandedProperty)!; set => SetValue(IsExpandedProperty, value); }

    /// <summary>Gets or sets the direction in which content opens.</summary>
    public ExpandDirection ExpandDirection { get => (ExpandDirection)GetValue(ExpandDirectionProperty)!; set => SetValue(ExpandDirectionProperty, value); }

    /// <summary>Gets whether the toggle button of the template has the keyboard focus.</summary>
    internal bool IsExpanderToggleButtonFocused => _expanderToggleButton?.IsKeyboardFocused ?? false;

    /// <summary>Gets the toggle button of the template.</summary>
    internal Primitives.ToggleButton? ExpanderToggleButton => _expanderToggleButton;

    /// <summary>Finds the toggle button of the template.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _expanderToggleButton = GetTemplateChild(ExpanderToggleButtonTemplateName) as Primitives.ToggleButton;
    }

    /// <summary>Raises the expanded routed event.</summary>
    protected virtual void OnExpanded() => RaiseEvent(new(ExpandedEvent) { Source = this });

    /// <summary>Raises the collapsed routed event.</summary>
    protected virtual void OnCollapsed() => RaiseEvent(new(CollapsedEvent) { Source = this });

    /// <summary>Creates the automation peer for this expander.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ExpanderAutomationPeer(this);

    /// <summary>Raises the automation event and the routed event of a change of the expanded state.</summary>
    /// <param name="d">The expander.</param>
    /// <param name="e">The change.</param>
    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var expander = (Expander)d;
        var newValue = (bool)e.NewValue!;
        (Automation.Peers.UIElementAutomationPeer.FromElement(expander) as Automation.Peers.ExpanderAutomationPeer)?.RaiseExpandCollapseAutomationEvent(!newValue, newValue);
        if (newValue)
        {
            expander.OnExpanded();
        }
        else
        {
            expander.OnCollapsed();
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays selectable content in a <see cref="ListBox"/>.</summary>
public partial class ListBoxItem : ContentControl
{
    /// <summary>Identifies whether this item is selected.</summary>
    public static readonly DependencyProperty IsSelectedProperty = Primitives.Selector.IsSelectedProperty.AddOwner(typeof(ListBoxItem));

    /// <summary>Identifies the item selection event.</summary>
    public static readonly RoutedEvent SelectedEvent = Primitives.Selector.SelectedEvent;

    /// <summary>Identifies the item deselection event.</summary>
    public static readonly RoutedEvent UnselectedEvent = Primitives.Selector.UnselectedEvent;

    /// <summary>Stores the default selection background.</summary>
    private static readonly Brush SelectionBackground = RPF.Presentation.FrozenBrushes.Create(Color.FromRgb(207, 226, 250));

    /// <summary>Initializes static members of the <see cref="ListBoxItem"/> class: the type is the default style key, as in WPF.</summary>
    static ListBoxItem() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ListBoxItem), new FrameworkPropertyMetadata(typeof(ListBoxItem)));

    /// <summary>Gets or sets whether this item is selected.</summary>
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty)!; set => SetValue(IsSelectedProperty, value); }

    /// <summary>Gets or sets the list that currently owns this container.</summary>
    internal ListBox? Owner { get; set; }

    /// <summary>Gets or sets the combo box that owns this container.</summary>
    internal ComboBox? ComboBoxOwner { get; set; }

    /// <summary>Publishes an item transition after the owning selection transaction.</summary>
    /// <param name="selected">Whether the item became selected.</param>
    internal void RaiseSelectionEvent(bool selected)
    {
        if (selected)
        {
            OnSelected(new(SelectedEvent) { Source = this });
        }
        else
        {
            OnUnselected(new(UnselectedEvent) { Source = this });
        }
    }

    /// <summary>Raises the item selection event.</summary>
    /// <param name="e">The selection event.</param>
    protected virtual void OnSelected(RoutedEventArgs e)
    {
        e.RoutedEvent = SelectedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the item deselection event.</summary>
    /// <param name="e">The deselection event.</param>
    protected virtual void OnUnselected(RoutedEventArgs e)
    {
        e.RoutedEvent = UnselectedEvent;
        RaiseEvent(e);
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ListBoxItemWrapperAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != IsSelectedProperty)
        {
            return;
        }

        Owner?.ContainerSelectionChanged(this);
        ComboBoxOwner?.ContainerSelectionChanged(this);
        var selected = (bool)e.NewValue!;
        if (Owner?.DeferContainerEvent(this, selected) == true || ComboBoxOwner?.DeferContainerEvent(this, selected) == true)
        {
            return;
        }

        RaiseSelectionEvent(selected);
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(Point position)
    {
        base.OnPointerPressed(position);
        Owner?.ActivateContainer(this, Input.Keyboard.Modifiers);
        ComboBoxOwner?.ActivateContainer(this);
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Template is null)
        {
            drawingContext.DrawRectangle(IsSelected ? SelectionBackground : Background, null, new(0, 0, RenderSize.Width, RenderSize.Height));
        }

        base.OnRender(drawingContext);
    }
}

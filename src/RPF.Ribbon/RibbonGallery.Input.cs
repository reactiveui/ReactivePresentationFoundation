// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGallery.cs.
using System.Windows.Input;
using MS.Internal;
using Microsoft.Windows.Controls;
using Microsoft.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the input handling, the commanding and the selection state of the gallery as part of a drop down.</content>
public partial class RibbonGallery
{
    /// <summary>Identifies the <see cref="Command"/> dependency property.</summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(RibbonGallery), new FrameworkPropertyMetadata(OnCommandChanged));

    /// <summary>Identifies the <see cref="CommandParameter"/> dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(RibbonGallery), new FrameworkPropertyMetadata(OnCommandParameterChanged));

    /// <summary>Identifies the <see cref="PreviewCommandParameter"/> dependency property.</summary>
    public static readonly DependencyProperty PreviewCommandParameterProperty =
        DependencyProperty.Register(nameof(PreviewCommandParameter), typeof(object), typeof(RibbonGallery), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="CommandTarget"/> dependency property.</summary>
    public static readonly DependencyProperty CommandTargetProperty =
        DependencyProperty.Register(nameof(CommandTarget), typeof(IInputElement), typeof(RibbonGallery), new FrameworkPropertyMetadata(null));

    /// <summary>
    /// Identifies the property that tells whether the gallery is the current selection of its parent: it is while the keyboard focus is
    /// within it or the mouse enters it. The prefix tells it from the selection of a menu item.
    /// </summary>
    internal static readonly DependencyProperty RibbonIsSelectedProperty =
        RibbonMenuItem.RibbonIsSelectedProperty.AddOwner(typeof(RibbonGallery), new FrameworkPropertyMetadata(false, OnRibbonIsSelectedChanged));

    /// <summary>The handler of the event that the command can run, or can no longer run.</summary>
    private EventHandler<EventArgs> _canExecuteChanged;

    /// <summary>
    /// The position of the mouse relative to the gallery, kept to tell the mouse that moves from elements that move under it, as
    /// they do when they scroll. It is kept by the mouse events that bubble from the items, which come before those of the gallery.
    /// </summary>
    private Point? _localMousePosition;

    /// <summary>Gets or sets the command that is run when an item is selected.</summary>
    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the parameter that is passed to the command when it is run.</summary>
    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Gets or sets the parameter that is passed to the command when it is previewed.</summary>
    public object PreviewCommandParameter
    {
        get => GetValue(PreviewCommandParameterProperty);
        set => SetValue(PreviewCommandParameterProperty, value);
    }

    /// <summary>Gets or sets the element the command is run on.</summary>
    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the gallery is the current selection of its parent.</summary>
    internal bool RibbonIsSelected
    {
        get => (bool)GetValue(RibbonIsSelectedProperty);
        set => SetValue(RibbonIsSelectedProperty, value);
    }

    /// <summary>Gets a value indicating whether the gallery takes input: it does while it is enabled and its command can run.</summary>
    protected override bool IsEnabledCore => base.IsEnabledCore && CanExecute;

    /// <summary>Gets or sets a value indicating whether the command can run.</summary>
    private bool CanExecute
    {
        get => _bits[(int)Bits.CanExecute];
        set
        {
            _bits[(int)Bits.CanExecute] = value;
            CoerceValue(IsEnabledProperty);
        }
    }

    /// <summary>Tells whether the mouse moved since the position was kept last, as opposed to elements that moved under it.</summary>
    /// <param name="e">The mouse event: a move or a leave.</param>
    /// <returns>True when the mouse is at another place.</returns>
    internal bool DidMouseMove(MouseEventArgs e) => e.GetPosition(this) != _localMousePosition;

    /// <summary>
    /// Handles the arrow keys and the page keys that the scroll viewer would take, so that they can move the focus out of the gallery,
    /// for example from the last item to the next menu item.
    /// </summary>
    /// <param name="e">The event data.</param>
    /// <param name="focusedElement">The element that has the keyboard focus.</param>
    internal void OnNavigationKeyDown(KeyEventArgs e, DependencyObject focusedElement)
    {
        if (e.Key is Key.Down or Key.Up)
        {
            NavigateVertically(e, focusedElement);
        }
        else if ((e.Key == Key.Left) == (FlowDirection == FlowDirection.LeftToRight))
        {
            NavigateLeft(e, focusedElement);
        }
        else if (e.Key is Key.PageDown or Key.PageUp)
        {
            NavigateByPage(e, focusedElement);
        }
    }

    /// <summary>Keeps the position of the mouse, and makes the gallery the current selection of its parent.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        _localMousePosition = e.GetPosition(this);

        // The gallery is selected when the mouse enters it, even if it has the focus.
        if (!RibbonIsSelected)
        {
            RibbonIsSelected = true;
        }

        base.OnMouseEnter(e);
    }

    /// <summary>Forgets the position of the mouse, and clears the selection of the gallery by its parent.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        _localMousePosition = null;
        if (RibbonIsSelected)
        {
            RibbonIsSelected = false;
        }

        base.OnMouseLeave(e);
    }

    /// <summary>Makes the gallery the current selection of its parent when the focus is within it.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);

        // An item got the focus, probably by code, so the gallery becomes selected.
        if (!IsKeyboardFocusWithin || RibbonIsSelected)
        {
            return;
        }

        RibbonIsSelected = true;
    }

    /// <summary>Lets the focus move out of the gallery with the arrow keys, which the scroll viewer of the gallery handles whether or not it can use them.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        OnNavigationKeyDown(e, Keyboard.FocusedElement as DependencyObject);
    }

    /// <summary>Keeps the position of the mouse that moves in the gallery or in one of its items.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="e">The event data.</param>
    private static void OnMouseMove(object sender, MouseEventArgs e)
    {
        var gallery = (RibbonGallery)sender;
        gallery._localMousePosition = e.GetPosition(gallery);
    }

    /// <summary>Forwards the dismiss popup event to the gallery it is for.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="e">The event data.</param>
    private static void OnDismissPopupThunk(object sender, RibbonDismissPopupEventArgs e) => ((RibbonGallery)sender).OnDismissPopup(e);

    /// <summary>Follows another command: the gallery follows whether it can run.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change of the command.</param>
    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gallery = (RibbonGallery)d;
        if (e.OldValue is ICommand oldCommand)
        {
            gallery.UnhookCommand(oldCommand);
        }

        if (e.NewValue is ICommand newCommand)
        {
            gallery.HookCommand(newCommand);
        }

        RibbonHelper.OnCommandChanged(d, e);
    }

    /// <summary>Asks the command again whether it can run with the new parameter.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change of the parameter.</param>
    private static void OnCommandParameterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonGallery)d).UpdateCanExecute();

    /// <summary>Tells the gallery that its parent changed which gallery is the current selection.</summary>
    /// <param name="d">The gallery.</param>
    /// <param name="e">The change.</param>
    private static void OnRibbonIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonGallery)d).RaiseEvent(new RoutedPropertyChangedEventArgs<bool>((bool)e.OldValue, (bool)e.NewValue, RibbonMenuButton.RibbonIsSelectedChangedEvent));

    /// <summary>Tells whether the focus would leave the gallery at its left side: the predicted element is none, is the focused one, or is to the right.</summary>
    /// <param name="focusedElement">The element that has the focus.</param>
    /// <param name="predictedFocus">The element that would get the focus when it moves to the left.</param>
    /// <returns>True when the gallery is at its left boundary.</returns>
    private bool IsAtLeftBoundary(DependencyObject focusedElement, UIElement predictedFocus)
    {
        if (predictedFocus is null || ReferenceEquals(predictedFocus, focusedElement))
        {
            return true;
        }

        var focusedOrigin = default(Point);
        if (RibbonHelper.GetContainingUIElement(focusedElement) is { } focusContainer)
        {
            focusedOrigin = focusContainer.PointToScreen(default);
        }

        var predictedFocusedOrigin = predictedFocus.PointToScreen(default);
        return FlowDirection == FlowDirection.LeftToRight
            ? DoubleUtil.GreaterThan(predictedFocusedOrigin.X, focusedOrigin.X)
            : DoubleUtil.LessThan(predictedFocusedOrigin.X, focusedOrigin.X);
    }

    /// <summary>Moves the focus out of the gallery when the predicted element is not in its scroll viewer.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="focusedElement">The element that has the keyboard focus.</param>
    private void NavigateVertically(KeyEventArgs e, DependencyObject focusedElement)
    {
        if (focusedElement is null || _scrollViewer is null)
        {
            return;
        }

        var direction = e.Key == Key.Down ? FocusNavigationDirection.Down : FocusNavigationDirection.Up;
        if (RibbonHelper.PredictFocus(focusedElement, direction) is not UIElement predictedFocus)
        {
            return;
        }

        // The scroll viewer handles the focus that stays in it.
        if (ReferenceEquals(TreeHelper.FindVisualAncestor<ScrollViewer>(predictedFocus), _scrollViewer))
        {
            return;
        }

        _ = RibbonHelper.Focus(predictedFocus);
        e.Handled = true;
    }

    /// <summary>Lets the menu item that holds the gallery close its submenu when the focus is at the left boundary of the gallery.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="focusedElement">The element that has the keyboard focus.</param>
    private void NavigateLeft(KeyEventArgs e, DependencyObject focusedElement)
    {
        if (focusedElement is null || TreeHelper.FindAncestor(this, static d => d is RibbonMenuItem) is not RibbonMenuItem menuItem)
        {
            return;
        }

        var direction = FlowDirection == FlowDirection.LeftToRight ? FocusNavigationDirection.Left : FocusNavigationDirection.Right;
        if (!IsAtLeftBoundary(focusedElement, RibbonHelper.PredictFocus(focusedElement, direction) as UIElement))
        {
            return;
        }

        e.Handled = menuItem.HandleLeftKeyDown(e.OriginalSource as DependencyObject);
    }

    /// <summary>Highlights the item that is a page away from the focused item.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="focusedElement">The element that has the keyboard focus.</param>
    private void NavigateByPage(KeyEventArgs e, DependencyObject focusedElement)
    {
        if (focusedElement is not RibbonGalleryItem focusedGalleryItem)
        {
            return;
        }

        var direction = e.Key == Key.PageDown ? FocusNavigationDirection.Down : FocusNavigationDirection.Up;
        e.Handled = RibbonHelper.NavigatePageAndHighlightRibbonGalleryItem(this, focusedGalleryItem, direction, out var highlightedGalleryItem);
        if (highlightedGalleryItem is null)
        {
            return;
        }

        _ = highlightedGalleryItem.Focus();
        highlightedGalleryItem.BringIntoView();
    }

    /// <summary>Stops the request to close the popups when it comes from the filter pane, which is not to close them.</summary>
    /// <param name="e">The event data.</param>
    private void OnDismissPopup(RibbonDismissPopupEventArgs e)
    {
        if (e.DismissMode != RibbonDismissPopupMode.Always || FilterContentPane is not { } filterPane || !RibbonHelper.IsAncestorOf(filterPane, e.OriginalSource as DependencyObject))
        {
            return;
        }

        e.Handled = true;
    }

    /// <summary>Starts to listen for the command to change whether it can run.</summary>
    /// <param name="command">The command.</param>
    private void HookCommand(ICommand command)
    {
        _canExecuteChanged = OnCanExecuteChanged;
        CanExecuteChangedEventManager.AddHandler(command, _canExecuteChanged);
        UpdateCanExecute();
    }

    /// <summary>Stops listening to a command.</summary>
    /// <param name="command">The command.</param>
    private void UnhookCommand(ICommand command)
    {
        if (_canExecuteChanged is not null)
        {
            CanExecuteChangedEventManager.RemoveHandler(command, _canExecuteChanged);
            _canExecuteChanged = null;
        }

        UpdateCanExecute();
    }

    /// <summary>Asks the command again whether it can run.</summary>
    /// <param name="sender">The command.</param>
    /// <param name="e">The event data.</param>
    private void OnCanExecuteChanged(object sender, EventArgs e) => UpdateCanExecute();

    /// <summary>Takes whether the command can run, and enables or disables the gallery accordingly.</summary>
    private void UpdateCanExecute() => CanExecute = Command is null || CommandHelpers.CanExecuteCommandSource(CommandParameter, this);
}

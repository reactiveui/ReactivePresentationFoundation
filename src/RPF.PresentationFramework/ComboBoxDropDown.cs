// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>
/// Composes native dropdown lifetime with retained selectable item containers. The drop-down is shown in the popup of the template of the
/// combo box (the <c>PART_Popup</c> part, with the items presenter inside it) while the template has one, and in a popup of its own otherwise.
/// </summary>
/// <param name="owner">The combo box owning the dropdown.</param>
internal sealed class ComboBoxDropDown(ComboBox owner)
{
    /// <summary>Stores the minimum dropdown width.</summary>
    private const double MinimumWidth = 48;

    /// <summary>Stores the owning combo box.</summary>
    private readonly ComboBox _owner = owner;

    /// <summary>Stores the currently open positioned popup: the popup of the template, or one the drop-down created.</summary>
    private Primitives.Popup? _popup;

    /// <summary>Stores the items presenter of the template that shows the item host, or null while the drop-down uses a popup of its own.</summary>
    private ItemsPresenter? _presenter;

    /// <summary>Stores the host the items presenter of the template showed before the drop-down opened.</summary>
    private Panel? _closedHost;

    /// <summary>Stores the current dropdown item host.</summary>
    private Panel? _panel;

    /// <summary>Stores the scroll viewer that shows a virtualizing item host, or null when the host is shown directly.</summary>
    private ScrollViewer? _scroller;

    /// <summary>Stores whether closing keeps the popup of the template open, while the drop-down changes its item host.</summary>
    private bool _keepsPopupOpen;

    /// <summary>Gets a value indicating whether the items presenter of the template shows the item host of the drop-down.</summary>
    internal bool HostsInTemplate => _presenter is not null;

    /// <summary>Opens the dropdown while the control is presented.</summary>
    internal void Open()
    {
        if (_popup is not null)
        {
            return;
        }

        _owner.PrepareDropDownItemsHost();
        if (_owner.TemplatePopup is { } part && _owner.TemplateItemsPresenter is { } presenter)
        {
            OpenInTemplate(part, presenter);
            return;
        }

        OpenOwnPopup();
    }

    /// <summary>Closes and releases the native dropdown.</summary>
    internal void Close()
    {
        var popup = _popup;
        var panel = _panel;
        _popup = null;
        _panel = null;
        if (popup is null)
        {
            return;
        }

        popup.Closed -= HandleClosed;
        RemovePanelHandlers(panel);
        try
        {
            if (!_keepsPopupOpen || _presenter is null)
            {
                popup.SetCurrentValue(Primitives.Popup.IsOpenProperty, false);
            }
        }
        finally
        {
            ReleaseHost(popup, panel);
            _owner.ReleaseDropDownItems();
            ReleaseScroller();
        }
    }

    /// <summary>Takes the item host out of the drop-down and shows the one that is current, keeping the popup of the template open.</summary>
    internal void Reopen()
    {
        _keepsPopupOpen = true;
        try
        {
            Close();
            Open();
        }
        finally
        {
            _keepsPopupOpen = false;
        }
    }

    /// <summary>Updates retained item containers after collection or presentation changes.</summary>
    internal void Refresh()
    {
        if (_panel is null)
        {
            return;
        }

        _owner.RealizeDropDownItems();
    }

    /// <summary>Scrolls the selected item into view in a virtualizing dropdown, which realizes its container.</summary>
    internal void RevealSelectedItem()
    {
        if ((_scroller is null && _presenter is null) || _panel is not VirtualizingPanel panel || _owner.SelectedIndex < 0 || _owner.SelectedIndex >= _owner.Items.Count)
        {
            return;
        }

        panel.BringIndexIntoViewPublic(_owner.SelectedIndex);
    }

    /// <summary>Builds the presenter of the dropdown scroll viewer, which shows its content and lets it scroll by the items the content shows.</summary>
    /// <param name="owner">The scroll viewer.</param>
    /// <returns>The presenter.</returns>
    private static ScrollContentPresenter CreatePresenter(Control owner)
    {
        var presenter = new ScrollContentPresenter();
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentProperty, new Binding { Source = owner, Path = new(ContentControl.ContentProperty) });
        _ = presenter.SetTemplateBinding(
            ScrollContentPresenter.CanContentScrollProperty,
            new Binding { Source = owner, Path = new(ScrollViewer.CanContentScrollProperty) });
        return presenter;
    }

    /// <summary>Shows the item host in the items presenter of the popup of the template and opens that popup.</summary>
    /// <param name="part">The popup of the template.</param>
    /// <param name="presenter">The items presenter in the popup.</param>
    private void OpenInTemplate(Primitives.Popup part, ItemsPresenter presenter)
    {
        var panel = _owner.DropDownItems;
        _closedHost = _owner.ItemsHostPanel;
        _panel = panel;
        _popup = part;
        _presenter = presenter;
        if (ReferenceEquals(_closedHost.ParentVisual, presenter))
        {
            presenter.DetachItemHost(_closedHost);
        }

        _owner.ItemsHostOverride = panel;
        presenter.AttachItemHost(panel);
        part.Closed += HandleClosed;
        panel.KeyDown += HandleKeyDown;
        panel.TextInput += HandleTextInput;
        try
        {
            Refresh();
            part.SetCurrentValue(Primitives.Popup.IsOpenProperty, true);
        }
        catch
        {
            Close();
            throw;
        }

        FocusSelectedItem();
    }

    /// <summary>Shows the item host in a popup of the drop-down, for a template without a popup.</summary>
    private void OpenOwnPopup()
    {
        _panel = _owner.DropDownItems;
        _panel.MinWidth = Math.Max(MinimumWidth, _owner.RenderSize.Width);

        // A virtualizing host is shown in a scroll viewer, which gives it the viewport it realizes its containers for.
        _scroller = _panel is VirtualizingStackPanel ? CreateScroller(_panel) : null;
        _panel.MaxHeight = _scroller is null ? _owner.MaxDropDownHeight : double.PositiveInfinity;

        // A panel of an items panel template keeps the background the template gave it.
        _panel.Background ??= Brushes.White;
        TextElement.SetFontSize(_panel, _owner.FontSize);
        TextElement.SetForeground(_panel, _owner.Foreground);
        _popup = new()
        {
            DataContext = _owner.DataContext,
            Child = (UIElement?)_scroller ?? _panel,
            Placement = Primitives.PlacementMode.Bottom,
            PlacementTarget = _owner,
            StaysOpen = false,
        };
        _popup.Closed += HandleClosed;
        _panel.KeyDown += HandleKeyDown;
        _panel.TextInput += HandleTextInput;
        try
        {
            Refresh();
            _popup.IsOpen = true;
        }
        catch
        {
            Close();
            throw;
        }

        FocusSelectedItem();
    }

    /// <summary>Takes the item host out of the popup, and gives the items presenter of the template the host it showed before.</summary>
    /// <param name="popup">The popup that showed the host.</param>
    /// <param name="panel">The item host.</param>
    private void ReleaseHost(Primitives.Popup popup, Panel? panel)
    {
        if (_presenter is not { } presenter)
        {
            popup.Child = null;
            return;
        }

        var closed = _closedHost;
        _presenter = null;
        _closedHost = null;
        _owner.ItemsHostOverride = null;
        if (panel is not null && ReferenceEquals(panel.ParentVisual, presenter))
        {
            presenter.DetachItemHost(panel);
        }

        if (closed is null || closed.ParentVisual is not null)
        {
            return;
        }

        presenter.AttachItemHost(closed);
    }

    /// <summary>Synchronizes the open state after native close or owner shutdown.</summary>
    /// <param name="sender">The closed dropdown popup.</param>
    /// <param name="args">The close event.</param>
    private void HandleClosed(object? sender, EventArgs args)
    {
        var popup = sender as Primitives.Popup ?? _popup;
        var panel = _panel;
        _popup = null;
        _panel = null;
        popup?.Closed -= HandleClosed;
        RemovePanelHandlers(panel);
        try
        {
            if (popup is not null)
            {
                ReleaseHost(popup, panel);
            }
        }
        finally
        {
            ReleaseScroller();
            _owner.ReleaseDropDownItems();
            _owner.SetCurrentValue(ComboBox.IsDropDownOpenProperty, false);
        }
    }

    /// <summary>Builds the scroll viewer that shows a virtualizing item host: a presenter that lets the host scroll by items.</summary>
    /// <param name="panel">The item host.</param>
    /// <returns>The scroll viewer.</returns>
    private ScrollViewer CreateScroller(Panel panel) => new()
    {
        CanContentScroll = true,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        MinWidth = panel.MinWidth,
        MaxHeight = _owner.MaxDropDownHeight,
        Template = new(typeof(ScrollViewer)) { Factory = CreatePresenter },
        Content = panel,
    };

    /// <summary>Gives the focus to the container of the selected item, or of the first item when nothing is selected.</summary>
    private void FocusSelectedItem()
    {
        if (_owner.Items.IsEmpty)
        {
            return;
        }

        var index = Math.Max(0, _owner.SelectedIndex);
        RevealSelectedItem();
        _ = (_owner.ItemContainerGenerator.ContainerFromIndex(index) as UIElement)?.Focus();
    }

    /// <summary>Takes the item host out of its scroll viewer.</summary>
    private void ReleaseScroller()
    {
        if (_scroller is not { } scroller)
        {
            return;
        }

        _scroller = null;
        scroller.Content = null;
    }

    /// <summary>Routes dropdown navigation through the owning combo box.</summary>
    /// <param name="sender">The dropdown item route.</param>
    /// <param name="args">The keyboard event.</param>
    private void HandleKeyDown(object sender, KeyEventArgs args) => _owner.HandleNavigation(args);

    /// <summary>Routes dropdown text search through the owning combo box.</summary>
    /// <param name="sender">The dropdown item route.</param>
    /// <param name="args">The text input event.</param>
    private void HandleTextInput(object sender, TextCompositionEventArgs args) => _owner.HandleTextSearch(args);

    /// <summary>Removes routed input handlers from the detached dropdown host.</summary>
    /// <param name="panel">The panel to detach.</param>
    private void RemovePanelHandlers(Panel? panel)
    {
        if (panel is null)
        {
            return;
        }

        panel.KeyDown -= HandleKeyDown;
        panel.TextInput -= HandleTextInput;
    }
}

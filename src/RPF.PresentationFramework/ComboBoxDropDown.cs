// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Composes native dropdown lifetime with retained selectable item containers.</summary>
/// <param name="owner">The combo box owning the dropdown.</param>
internal sealed class ComboBoxDropDown(ComboBox owner)
{
    /// <summary>Stores the minimum dropdown width.</summary>
    private const double MinimumWidth = 48;

    /// <summary>Stores the owning combo box.</summary>
    private readonly ComboBox _owner = owner;

    /// <summary>Stores the currently open positioned popup.</summary>
    private Primitives.Popup? _popup;

    /// <summary>Stores the current dropdown item host.</summary>
    private Panel? _panel;

    /// <summary>Opens an owned dropdown window when the control is presented.</summary>
    internal void Open()
    {
        if (_popup is not null)
        {
            return;
        }

        _owner.PrepareDropDownItemsHost();
        _panel = _owner.DropDownItems;
        _panel.MinWidth = Math.Max(MinimumWidth, _owner.RenderSize.Width);
        _panel.MaxHeight = _owner.MaxDropDownHeight;

        // A panel of an items panel template keeps the background the template gave it.
        _panel.Background ??= Brushes.White;
        _popup = new()
        {
            DataContext = _owner.DataContext,
            Child = _panel,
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

        if (_panel.Children.Count == 0)
        {
            return;
        }

        _ = _panel.Children[Math.Max(0, _owner.SelectedIndex)].Focus();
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
            popup.IsOpen = false;
        }
        finally
        {
            popup.Child = null;
            _owner.ReleaseDropDownItems();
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
            popup?.SetCurrentValue(Primitives.Popup.ChildProperty, null);
        }
        finally
        {
            _owner.ReleaseDropDownItems();
            _owner.SetCurrentValue(ComboBox.IsDropDownOpenProperty, false);
        }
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

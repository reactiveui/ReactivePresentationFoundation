// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Composes native dropdown lifetime with clickable item buttons.</summary>
/// <param name="owner">The combo box owning the dropdown.</param>
internal sealed class ComboBoxDropDown(ComboBox owner)
{
    /// <summary>Stores the minimum dropdown width.</summary>
    private const double MinimumWidth = 48;

    /// <summary>Stores the item height padding.</summary>
    private const double ItemHeightPadding = 12;

    /// <summary>Stores each item button's padding.</summary>
    private const double ItemPadding = 6;

    /// <summary>Stores the owning combo box.</summary>
    private readonly ComboBox _owner = owner;

    /// <summary>Stores the currently open dropdown window.</summary>
    private Window? _window;

    /// <summary>Stores the current dropdown item host.</summary>
    private StackPanel? _panel;

    /// <summary>Opens an owned dropdown window when the control is presented.</summary>
    internal void Open()
    {
        if (_window is not null)
        {
            return;
        }

        Window? parent = null;
        for (Visual? ancestor = _owner; ancestor is not null; ancestor = ancestor.VisualParent)
        {
            if (ancestor is Window candidate)
            {
                parent = candidate;
                break;
            }
        }

        if (parent is not { IsVisible: true })
        {
            return;
        }

        _panel = new();
        _window = new()
        {
            Owner = parent,
            Content = _panel,
            Title = string.Empty,
            Width = Math.Max(MinimumWidth, _owner.RenderSize.Width),
            Height = Math.Min(_owner.MaxDropDownHeight, Math.Max(1, _owner.Items.Count) * (_owner.FontSize + ItemHeightPadding)),
            Topmost = true,
        };
        _window.Closed += HandleClosed;
        _window.KeyDown += (_, e) => _owner.HandleNavigation(e);
        Refresh();
        _window.Show();
        if (_panel.Children.Count == 0)
        {
            return;
        }

        _ = _panel.Children[Math.Max(0, _owner.SelectedIndex)].Focus();
    }

    /// <summary>Closes and releases the native dropdown.</summary>
    internal void Close()
    {
        var window = _window;
        _window = null;
        _panel = null;
        if (window is null)
        {
            return;
        }

        window.Closed -= HandleClosed;
        window.Close();
    }

    /// <summary>Rebuilds clickable item buttons after collection changes.</summary>
    internal void Refresh()
    {
        if (_panel is null)
        {
            return;
        }

        _panel.Children.Clear();
        for (var index = 0; index < _owner.Items.Count; index++)
        {
            var selectedIndex = index;
            var item = _owner.Items[index];
            var content = _owner.ItemTemplate is null && _owner.DisplayMemberPath.Length > 0 ? Primitives.Selector.ReadMemberPath(item, _owner.DisplayMemberPath) : item;
            var button = new Button
            {
                Content = content,
                ContentTemplate = _owner.ItemTemplate,
                ContentTemplateSelector = _owner.ItemTemplateSelector,
                FontSize = _owner.FontSize,
                Foreground = _owner.Foreground,
                Padding = new(ItemPadding),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = _owner.HorizontalContentAlignment,
                VerticalContentAlignment = _owner.VerticalContentAlignment,
            };
            button.Click += (_, _) => SelectItem(selectedIndex);
            _ = _panel.Children.Add(button);
        }
    }

    /// <summary>Commits the clicked item and restores focus.</summary>
    /// <param name="index">The clicked item index.</param>
    private void SelectItem(int index)
    {
        _owner.SetCurrentValue(Primitives.Selector.SelectedIndexProperty, index);
        _owner.SetCurrentValue(ComboBox.IsDropDownOpenProperty, false);
        _ = _owner.Focus();
    }

    /// <summary>Synchronizes the open state after native close or owner shutdown.</summary>
    /// <param name="sender">The closed dropdown window.</param>
    /// <param name="args">The close event.</param>
    private void HandleClosed(object? sender, EventArgs args)
    {
        _window = null;
        _panel = null;
        _owner.SetCurrentValue(ComboBox.IsDropDownOpenProperty, false);
    }
}

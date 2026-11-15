// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Retains explicit menu ownership across independent popup visual trees.</summary>
/// <param name="owner">The retained item owner.</param>
internal sealed class MenuNavigation(ItemsControl owner)
{
    /// <summary>Stores the selected container.</summary>
    private MenuItem? _selected;

    /// <summary>Prevents callbacks from reopening branches during owner teardown.</summary>
    private bool _dismissing;

    /// <summary>Fences callbacks that replace selection.</summary>
    private ulong _version;

    /// <summary>Gets the owning control.</summary>
    internal ItemsControl Owner { get; } = owner;

    /// <summary>Gets whether owner teardown currently fences new presentations.</summary>
    internal bool IsDismissing => _dismissing;

    /// <summary>Gets the item of the menu that is selected.</summary>
    internal MenuItem? Selected => _selected;

    /// <summary>Gets the menu at the top of the hierarchy this navigation belongs to, or null when it is not a menu.</summary>
    internal MenuBase? RootMenu
    {
        get
        {
            var current = Owner;
            while (current is MenuItem { ParentMenu: { } parent })
            {
                current = parent.Owner;
            }

            return current as MenuBase;
        }
    }

    /// <summary>Prepares actual and generated containers.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The represented item.</param>
    internal void Prepare(DependencyObject element, object item)
    {
        if (element is not MenuItem menuItem)
        {
            return;
        }

        ValidateOwner(menuItem);
        menuItem.ParentMenu = this;
        if (ReferenceEquals(item, element))
        {
            return;
        }

        menuItem.HeaderTemplate = Owner.ItemTemplate;
        menuItem.Header = Owner.DisplayMemberPath.Length == 0 ? item : Primitives.Selector.ReadMemberPath(item, Owner.DisplayMemberPath);
    }

    /// <summary>Releases owner state before removing a retained occurrence.</summary>
    /// <param name="element">The old container.</param>
    /// <param name="item">The old data.</param>
    internal void Clear(DependencyObject element, object item)
    {
        if (element is not MenuItem menuItem)
        {
            return;
        }

        if (!ReferenceEquals(menuItem.ParentMenu, this))
        {
            return;
        }

        if (ReferenceEquals(_selected, menuItem))
        {
            _selected = null;
            _version++;
        }

        menuItem.ParentMenu = null;
        ExceptionDispatchInfo? failure = null;
        try
        {
            menuItem.CloseBranch();
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }

        ClearPresentation(menuItem, item, ref failure);
        failure?.Throw();
    }

    /// <summary>Chooses one enabled container and retires the previous branch.</summary>
    /// <param name="item">The new selection.</param>
    /// <param name="focus">Whether to transfer focus.</param>
    /// <param name="openSibling">Whether an open sibling transfers submenu mode.</param>
    internal void Select(MenuItem item, bool focus, bool openSibling = false)
    {
        Owner.VerifyAccess();
        if (!CanSelect(item))
        {
            return;
        }

        var version = ++_version;
        var previous = _selected;
        var transferOpen = openSibling && (previous is { IsSubmenuOpen: true } || Owner is MenuBase { IsMenuMode: true, OpenOnMouseEnter: true });
        var focusBeforeMenu = Keyboard.FocusedElement;
        _selected = item;
        if (!ReferenceEquals(previous, item))
        {
            RetireSelection(previous);
        }

        if (version != _version || !ReferenceEquals(item.ParentMenu, this))
        {
            return;
        }

        EnterMenuModeWhen(focus, focusBeforeMenu);
        FinishSelection(item, focus, transferOpen, version);
        EnterMenuModeWhen(item.IsSubmenuOpen, focusBeforeMenu);
    }

    /// <summary>Selects an item as the menu does when the item is highlighted, or clears the selection.</summary>
    /// <param name="item">The item, or null to clear the selection.</param>
    internal void SetCurrentSelection(MenuItem? item)
    {
        if (item is not null)
        {
            Select(item, false);
            return;
        }

        if (_selected is not { } selected)
        {
            return;
        }

        Unselect(selected);
    }

    /// <summary>Clears only the retiring selection without disturbing a replacement chosen by callbacks.</summary>
    /// <param name="item">The retiring header.</param>
    internal void Unselect(MenuItem item)
    {
        Owner.VerifyAccess();
        if (!ReferenceEquals(_selected, item))
        {
            return;
        }

        _selected = null;
        _version++;
        item.SetHighlight(false);
    }

    /// <summary>Moves through eligible containers, skipping separators, hidden and disabled entries.</summary>
    /// <param name="delta">The direction, or zero for the first entry.</param>
    internal void Move(int delta)
    {
        Owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var children = SnapshotEligible();
        if (children.Count == 0)
        {
            return;
        }

        RootMenu?.EnterMenuMode(false, Keyboard.FocusedElement);
        var current = children.IndexOf(_selected!);
        var index = delta == 0 ? 0 : (current + delta + children.Count) % children.Count;
        Select(children[index], true, true);
    }

    /// <summary>Closes a snapshot without retaining children after teardown.</summary>
    internal void Dismiss()
    {
        Owner.VerifyAccess();
        if (_dismissing)
        {
            return;
        }

        _dismissing = true;
        try
        {
            var selected = _selected;
            _selected = null;
            _version++;
            ExceptionDispatchInfo? failure = null;
            try
            {
                selected?.SetHighlight(false);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }

            foreach (var item in SnapshotItems())
            {
                try
                {
                    item.CloseBranch();
                }
                catch (Exception exception)
                {
                    failure ??= ExceptionDispatchInfo.Capture(exception);
                }
            }

            (Owner as ContextMenu)?.CloseFromNavigation();
            LeaveOwnerMenuMode();
            failure?.Throw();
        }
        finally
        {
            _dismissing = false;
        }
    }

    /// <summary>Retires the old surface even when a highlight callback fails.</summary>
    /// <param name="previous">The preceding selection.</param>
    [SuppressMessage("Safety", "SST2490", Justification = "Highlight notification and branch cleanup must both run before the first failure propagates.")]
    private static void RetireSelection(MenuItem? previous)
    {
        ExceptionDispatchInfo? failure = null;
        try
        {
            previous?.SetHighlight(false);
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            previous?.CloseBranch();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Clears retired presentation even when user transition callbacks fail.</summary>
    /// <param name="item">The retired container.</param>
    /// <param name="data">The old source occurrence.</param>
    /// <param name="failure">The first cleanup failure.</param>
    [SuppressMessage("Safety", "SST2490", Justification = "Each independent cleanup must run after earlier callback failures; combining the try blocks would retain retired header data.")]
    private static void ClearPresentation(MenuItem item, object data, ref ExceptionDispatchInfo? failure)
    {
        if (item.ParentMenu is not null)
        {
            return;
        }

        try
        {
            item.SetHighlight(false);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        if (ReferenceEquals(item, data))
        {
            return;
        }

        try
        {
            item.Header = null;
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            item.HeaderTemplate = null;
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Rejects logical submenu cycles before visual popup ancestry exists.</summary>
    /// <param name="item">The proposed child.</param>
    private void ValidateOwner(MenuItem item)
    {
        if (item.ParentMenu is not null && !ReferenceEquals(item.ParentMenu, this))
        {
            throw new InvalidOperationException("A menu item already belongs to another menu.");
        }

        for (ItemsControl? ancestor = Owner; ancestor is not null; ancestor = (ancestor as MenuItem)?.ParentMenu?.Owner)
        {
            if (ReferenceEquals(ancestor, item))
            {
                throw new InvalidOperationException("A menu item cannot own itself or one of its ancestors.");
            }
        }
    }

    /// <summary>Checks explicit ownership before selection.</summary>
    /// <param name="item">The candidate.</param>
    /// <returns>Whether the owner admits selection.</returns>
    private bool CanSelect(MenuItem item) => !_dismissing && item.CanActivate && ReferenceEquals(item.ParentMenu, this);

    /// <summary>Checks ownership again after focus and presentation callbacks.</summary>
    /// <param name="item">The candidate.</param>
    /// <returns>Whether the selected item remains eligible.</returns>
    private bool CanFocusSelection(MenuItem item) => ReferenceEquals(_selected, item) && CanSelect(item);

    /// <summary>Publishes selection and optionally transfers open submenu mode.</summary>
    /// <param name="item">The current candidate.</param>
    /// <param name="focus">Whether keyboard focus should move.</param>
    /// <param name="transferOpen">Whether a sibling was open.</param>
    /// <param name="version">The callback fence.</param>
    private void FinishSelection(MenuItem item, bool focus, bool transferOpen, ulong version)
    {
        item.SetHighlight(true);
        if (transferOpen && version == _version && !item.Items.IsEmpty)
        {
            item.SetCurrentValue(MenuItem.IsSubmenuOpenProperty, true);
        }

        if (!focus || !CanFocusSelection(item))
        {
            return;
        }

        _ = item.Focus();
    }

    /// <summary>Copies all containers before callbacks can modify the retained host.</summary>
    /// <returns>The container snapshot.</returns>
    private List<MenuItem> SnapshotItems()
    {
        var items = new List<MenuItem>();
        foreach (var child in Owner.ItemsHostPanel.Children)
        {
            if (child is MenuItem item)
            {
                items.Add(item);
            }
        }

        return items;
    }

    /// <summary>Copies eligible containers before focus callbacks can change the collection.</summary>
    /// <returns>The eligible snapshot.</returns>
    private List<MenuItem> SnapshotEligible()
    {
        var items = SnapshotItems();
        _ = items.RemoveAll(static item => !item.CanActivate);
        return items;
    }

    /// <summary>Leaves menu mode when the owner is a menu that is in it.</summary>
    private void LeaveOwnerMenuMode()
    {
        if (Owner is not MenuBase { IsMenuMode: true } menu)
        {
            return;
        }

        menu.IsMenuMode = false;
    }

    /// <summary>Enters menu mode of the menu at the top of the hierarchy when a condition holds.</summary>
    /// <param name="condition">Whether the menu is entered.</param>
    /// <param name="focusBeforeMenu">The element that had the keyboard focus.</param>
    private void EnterMenuModeWhen(bool condition, IInputElement? focusBeforeMenu)
    {
        if (!condition)
        {
            return;
        }

        RootMenu?.EnterMenuMode(true, focusBeforeMenu);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Input;

#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Icon, gesture text, role, template keys and pressed state of <see cref="MenuItem"/>.</summary>
public partial class MenuItem
{
    /// <summary>Identifies the property that reports the role of the item.</summary>
    public static readonly DependencyProperty RoleProperty;

    /// <summary>Identifies the property that holds text shown for the keyboard gesture of the item.</summary>
    public static readonly DependencyProperty InputGestureTextProperty = DependencyProperty.Register(
        nameof(InputGestureText),
        typeof(string),
        typeof(MenuItem),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.None, propertyChangedCallback: null, static (owner, value) => CoerceInputGestureText((MenuItem)owner, value)));

    /// <summary>Identifies the property that holds the icon of the item.</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(MenuItem),
        new FrameworkPropertyMetadata((object)null));

    /// <summary>Identifies the property that selects container templates by item.</summary>
    public static readonly DependencyProperty ItemContainerTemplateSelectorProperty = Primitives.MenuBase.ItemContainerTemplateSelectorProperty.AddOwner(typeof(MenuItem));

    /// <summary>Identifies the property that enables container templates for items.</summary>
    public static readonly DependencyProperty UsesItemContainerTemplateProperty = Primitives.MenuBase.UsesItemContainerTemplateProperty.AddOwner(typeof(MenuItem));

    /// <summary>Identifies the read-only property that reports a pressed item.</summary>
    public static readonly DependencyProperty IsPressedProperty;

    /// <summary>Identifies the read-only property that reports suspended popup animation.</summary>
    public static readonly DependencyProperty IsSuspendingPopupAnimationProperty = DependencyProperty.RegisterReadOnly(
        nameof(IsSuspendingPopupAnimation),
        typeof(bool),
        typeof(MenuItem),
        new FrameworkPropertyMetadata(false)).DependencyProperty;

    /// <summary>Stores the key that writes <see cref="RoleProperty"/>.</summary>
    private static readonly DependencyPropertyKey _roleKey = DependencyProperty.RegisterReadOnly(
        nameof(Role),
        typeof(MenuItemRole),
        typeof(MenuItem),
        new FrameworkPropertyMetadata(MenuItemRole.TopLevelItem));

    /// <summary>Stores the key that writes <see cref="IsPressedProperty"/>.</summary>
    private static readonly DependencyPropertyKey _isPressedKey = DependencyProperty.RegisterReadOnly(
        nameof(IsPressed),
        typeof(bool),
        typeof(MenuItem),
        new FrameworkPropertyMetadata(false));

    /// <summary>Gets the key of the template for top-level items.</summary>
    public static ResourceKey TopLevelItemTemplateKey => new ComponentResourceKey(typeof(MenuItem), nameof(TopLevelItemTemplateKey));

    /// <summary>Gets the key of the template for top-level headers.</summary>
    public static ResourceKey TopLevelHeaderTemplateKey => new ComponentResourceKey(typeof(MenuItem), nameof(TopLevelHeaderTemplateKey));

    /// <summary>Gets the key of the template for submenu items.</summary>
    public static ResourceKey SubmenuItemTemplateKey => new ComponentResourceKey(typeof(MenuItem), nameof(SubmenuItemTemplateKey));

    /// <summary>Gets the key of the template for submenu headers.</summary>
    public static ResourceKey SubmenuHeaderTemplateKey => new ComponentResourceKey(typeof(MenuItem), nameof(SubmenuHeaderTemplateKey));

    /// <summary>Gets the key of the style for separators.</summary>
    public static ResourceKey SeparatorStyleKey => new ComponentResourceKey(typeof(MenuItem), nameof(SeparatorStyleKey));

    /// <summary>Gets the role of the item.</summary>
    public MenuItemRole Role => (MenuItemRole)GetValue(RoleProperty);

    /// <summary>Gets or sets the text shown for the keyboard gesture of the item.</summary>
    public string InputGestureText
    {
        get => (string)GetValue(InputGestureTextProperty);
        set => SetValue(InputGestureTextProperty, value);
    }

    /// <summary>Gets or sets the icon of the item.</summary>
    public object Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Gets or sets the selector that chooses container templates.</summary>
    public ItemContainerTemplateSelector ItemContainerTemplateSelector
    {
        get => (ItemContainerTemplateSelector)GetValue(ItemContainerTemplateSelectorProperty);
        set => SetValue(ItemContainerTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets whether container templates are used for items.</summary>
    public bool UsesItemContainerTemplate
    {
        get => (bool)GetValue(UsesItemContainerTemplateProperty);
        set => SetValue(UsesItemContainerTemplateProperty, value);
    }

    /// <summary>Gets whether the item is pressed.</summary>
    public bool IsPressed { get => (bool)GetValue(IsPressedProperty); protected set => SetValue(_isPressedKey, value); }

    /// <summary>Gets whether popup animation is suspended.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsSuspendingPopupAnimation => (bool)GetValue(IsSuspendingPopupAnimationProperty);

    /// <summary>Takes the text of the first key gesture of a routed command as the gesture text while none was set, as WPF does.</summary>
    /// <param name="menuItem">The item.</param>
    /// <param name="value">The value that was set.</param>
    /// <returns>The gesture text.</returns>
    private static object CoerceInputGestureText(MenuItem menuItem, object value)
    {
        if (value is not (null or "") || menuItem.Command is not RoutedCommand command)
        {
            return value;
        }

        if (DependencyPropertyHelper.GetValueSource(menuItem, InputGestureTextProperty).BaseValueSource != BaseValueSource.Default)
        {
            return value;
        }

        var gestures = command.InputGestures;
        for (var index = 0; index < gestures.Count; index++)
        {
            if (gestures[index] is KeyGesture gesture)
            {
                return gesture.GetDisplayStringForCulture(Globalization.CultureInfo.CurrentCulture);
            }
        }

        return value;
    }

    /// <summary>
    /// Derives the role from where the item is and what it holds, as WPF does: an item of a menu is a top-level one, any other a
    /// submenu one, and an item that has items and is not checkable is a header.
    /// </summary>
    private void UpdateRole()
    {
        var topLevel = ItemsControlFromItemContainer(this) is Menu || ParentMenu?.Owner is Menu;
        var header = !IsCheckable && HasItems;
        SetValue(_roleKey, (topLevel, header) switch
        {
            (true, true) => MenuItemRole.TopLevelHeader,
            (true, false) => MenuItemRole.TopLevelItem,
            (false, true) => MenuItemRole.SubmenuHeader,
            _ => MenuItemRole.SubmenuItem,
        });
    }

    /// <summary>Tells the automation peer of the item about a change of the expanded or the checked state.</summary>
    /// <param name="e">The change of the property.</param>
    private void RaiseAutomationPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property != IsSubmenuOpenProperty && e.Property != IsCheckedProperty)
        {
            return;
        }

        if (Automation.Peers.UIElementAutomationPeer.FromElement(this) is not Automation.Peers.MenuItemAutomationPeer peer)
        {
            return;
        }

        if (e.Property == IsSubmenuOpenProperty)
        {
            peer.RaiseExpandCollapseAutomationEvent((bool)e.OldValue!, (bool)e.NewValue!);
            return;
        }

        peer.RaiseToggleStatePropertyChangedEvent((bool)e.OldValue!, (bool)e.NewValue!);
    }

    /// <summary>Updates the pressed state.</summary>
    /// <param name="pressed">Whether the item is pressed.</param>
    private void SetPressed(bool pressed) => SetValue(_isPressedKey, pressed);
}

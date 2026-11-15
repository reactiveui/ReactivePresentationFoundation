// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonFilterMenuButton.cs.
using System.Windows.Data;
using System.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The filter menu button of a gallery. It has a default style of its own, with a much different template than a menu button, so that the style the gallery
/// supplies for it is merged with that default instead of replacing it.
/// </summary>
[TemplatePart(Name = CurrentFilterItemTemplatePartName, Type = typeof(ContentPresenter))]
public partial class RibbonFilterMenuButton : RibbonMenuButton
{
    /// <summary>The name of the template part that shows the current filter.</summary>
    private const string CurrentFilterItemTemplatePartName = "PART_CurrentFilterItem";

    /// <summary>The menu item of the toggle button that shows the current filter the way the filters themselves show.</summary>
    private RibbonMenuItem _currentFilterItem;

    /// <summary>Whether the focus returns to the button when the drop down is dismissed, which is the case when the keyboard opened it.</summary>
    private bool _retainFocusOnDismiss;

    /// <summary>Initializes static members of the <see cref="RibbonFilterMenuButton"/> class.</summary>
    static RibbonFilterMenuButton()
    {
        var ownerType = typeof(RibbonFilterMenuButton);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets the menu item of the toggle button that shows the current filter, which is found once the toggle button is loaded.</summary>
    internal RibbonMenuItem CurrentFilterItem => _currentFilterItem;

    /// <summary>Waits for the toggle button to load, which is when the item that shows the current filter exists.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (Template?.FindName(ToggleButtonTemplatePartName, this) is not RibbonToggleButton filterToggleButton)
        {
            return;
        }

        filterToggleButton.Loaded += OnFilterToggleButtonLoaded;
    }

    /// <summary>Remembers whether the keyboard opened the drop down, because then the focus returns to the button when it is dismissed.</summary>
    /// <param name="e">The event data.</param>
    internal override void OnIsDropDownOpenChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsDropDownOpenChanged(e);
        if (!IsDropDownOpen)
        {
            return;
        }

        _retainFocusOnDismiss = RibbonHelper.IsKeyboardMostRecentInputDevice();
    }

    /// <summary>Does not return the focus to the button when the mouse was used.</summary>
    /// <param name="e">The event data.</param>
    internal override void OnAnyMouseDown(MouseButtonEventArgs e)
    {
        base.OnAnyMouseDown(e);
        _retainFocusOnDismiss = false;
    }

    /// <summary>Does not dismiss the popup of the gallery when the drop down is dismissed, and returns the focus to the button when the keyboard opened it.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnDismissPopup(RibbonDismissPopupEventArgs e)
    {
        base.OnDismissPopup(e);
        if (e.DismissMode != RibbonDismissPopupMode.Always)
        {
            return;
        }

        // The popup the gallery is in stays open, and the focus stays on the button if that is what the user is working with.
        if (_retainFocusOnDismiss)
        {
            _ = Focus();
            _retainFocusOnDismiss = false;
        }

        e.Handled = true;
    }

    /// <summary>Places the key tip of the button at its middle.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
    }

    /// <summary>
    /// Binds the item that shows the current filter, which is a menu item in a toggle button, so that it shows the same way as the filters themselves,
    /// which are menu items.
    /// </summary>
    /// <param name="sender">The toggle button.</param>
    /// <param name="e">The event data.</param>
    private void OnFilterToggleButtonLoaded(object sender, RoutedEventArgs e)
    {
        var filterToggleButton = (RibbonToggleButton)sender;
        _currentFilterItem = filterToggleButton.GetTemplateChild(CurrentFilterItemTemplatePartName) as RibbonMenuItem;

        // The toggle button can load before its template is applied. It loads again after that, so the handler stays until the template is there.
        if (_currentFilterItem is null)
        {
            return;
        }

        filterToggleButton.Loaded -= OnFilterToggleButtonLoaded;
        if (TemplatedParent is not RibbonGallery parentGallery)
        {
            return;
        }

        var currentFilterBinding = new Binding { Source = parentGallery, Path = new(RibbonGallery.CurrentFilterProperty) };
        _ = filterToggleButton.SetBinding(ContentControl.ContentProperty, currentFilterBinding);
        _ = _currentFilterItem.SetBinding(DataContextProperty, currentFilterBinding);
        _ = _currentFilterItem.SetBinding(StyleProperty, new Binding { Source = parentGallery, Path = new(RibbonGallery.CurrentFilterStyleProperty) });
        parentGallery.SetHeaderBindingForCurrentFilterItem();
        parentGallery.SetTemplateBindingForCurrentFilterItem();
    }
}

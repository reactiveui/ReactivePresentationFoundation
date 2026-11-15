// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
using System.Collections;
using System.ComponentModel;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Markup.Primitives;
using RPF;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Copies a control, for the clone event of the quick access toolbar.</content>
internal static partial class RibbonHelper
{
    /// <summary>Converts the expression of a dynamic resource back to its markup extension.</summary>
    private static readonly ResourceReferenceExpressionConverter ResourceReferenceConverter = new();

    /// <summary>The elements of this thread that are being copied, which are not copied again while they are.</summary>
    [ThreadStatic]
    private static HashSet<FrameworkElement> _elementsBeingCloned;

    /// <summary>Creates the copy of a value: a copy of an element, with the properties it was given, or of a freezable that cannot be frozen; anything else is shared.</summary>
    /// <param name="original">The value.</param>
    /// <param name="allowTransformations">Whether a menu item may turn into the button that matches it, and a gallery into a menu button that holds it.</param>
    /// <returns>The copy, or the value itself.</returns>
    internal static object CreateClone(object original, bool allowTransformations)
    {
        if (original is FrameworkElement originalElement)
        {
            return CreateElementClone(originalElement, allowTransformations);
        }

        if (original is UIElement or ContentElement)
        {
            var clone = FrameworkElementFactoryTypeRegistry.Create(original.GetType());
            TransferMarkupProperties(original, clone);
            return clone;
        }

        return original is Freezable { CanFreeze: false } freezable ? freezable.Clone() : original;
    }

    /// <summary>Determines whether a control with the identifier of an element is in the quick access toolbar of the ribbon of the element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the toolbar has a control with the identifier.</returns>
    internal static bool ExistsInQAT(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var ribbon = (Ribbon)element.GetValue(RibbonControlService.RibbonProperty);
        var qatId = RibbonControlService.GetQuickAccessToolBarId(element);
        return ribbon?.QuickAccessToolBar is { } toolBar && qatId is not null && toolBar.ContainsId(qatId);
    }

    /// <summary>Creates the copy of a value without transformations.</summary>
    /// <param name="original">The value.</param>
    /// <returns>The copy, or the value itself.</returns>
    private static object CreateClone(object original) => CreateClone(original, false);

    /// <summary>Creates the copy of an element, with the properties of the element or, for a part of a template, of the control it is a part of.</summary>
    /// <param name="original">The element.</param>
    /// <param name="allowTransformations">Whether the copy may be a different control.</param>
    /// <returns>The copy.</returns>
    private static FrameworkElement CreateElementClone(FrameworkElement original, bool allowTransformations)
    {
        // An element that is being copied has no copy of itself in its properties: a property that leads back to it, such as the data context of its container, is left out.
        _elementsBeingCloned ??= [with(ReferenceEqualityComparer.Instance)];
        if (!_elementsBeingCloned.Add(original))
        {
            return null;
        }

        try
        {
            return CreateElementCloneCore(original, allowTransformations);
        }
        finally
        {
            _ = _elementsBeingCloned.Remove(original);
        }
    }

    /// <summary>Creates the copy of an element that is not being copied yet.</summary>
    /// <param name="original">The element.</param>
    /// <param name="allowTransformations">Whether the copy may be a different control.</param>
    /// <returns>The copy.</returns>
    private static FrameworkElement CreateElementCloneCore(FrameworkElement original, bool allowTransformations)
    {
        var clone = CreateInstance(original, allowTransformations);
        if (original.TemplatedParent is null or ContentPresenter)
        {
            TransferProperties(original, clone, false);
        }
        else
        {
            TransferProperties(original.TemplatedParent as FrameworkElement, clone, true);
        }

        var wrapper = WrapClone(clone, allowTransformations);
        if (!ReferenceEquals(wrapper, clone))
        {
            TransferProperties(clone, wrapper, false);
        }

        return wrapper;
    }

    /// <summary>Creates the control that is the copy of an element: one of the same type, or with transformations the control that matches a menu item.</summary>
    /// <param name="original">The element.</param>
    /// <param name="allowTransformations">Whether the copy may be a different control.</param>
    /// <returns>The new control.</returns>
    private static FrameworkElement CreateInstance(FrameworkElement original, bool allowTransformations)
    {
        if (allowTransformations && original is RibbonMenuItem menuItem)
        {
            // The control the wrapper is depends on the items and on whether the item is checkable.
            return original is RibbonSplitMenuItem ? CreateSplitMenuItemInstance(menuItem) : CreateMenuItemInstance(menuItem);
        }

        return (FrameworkElement)FrameworkElementFactoryTypeRegistry.Create(original.GetType());
    }

    /// <summary>Creates the control that matches a menu item: a check box, a button, or a menu button for a menu item with items.</summary>
    /// <param name="menuItem">The menu item.</param>
    /// <returns>The new control.</returns>
    private static FrameworkElement CreateMenuItemInstance(RibbonMenuItem menuItem)
    {
        if (menuItem.IsCheckable)
        {
            return new RibbonCheckBox();
        }

        return menuItem.Items.IsEmpty ? new RibbonButton() : new RibbonMenuButton();
    }

    /// <summary>Creates the control that matches a split menu item: a toggle button or a button, or a split button for an item with items.</summary>
    /// <param name="menuItem">The split menu item.</param>
    /// <returns>The new control.</returns>
    private static FrameworkElement CreateSplitMenuItemInstance(RibbonMenuItem menuItem)
    {
        if (menuItem.Items.IsEmpty)
        {
            return menuItem.IsCheckable ? new RibbonToggleButton() : new RibbonButton();
        }

        return new RibbonSplitButton();
    }

    /// <summary>
    /// Puts a gallery into a menu button. A gallery cannot be added to the quick access toolbar directly, so the toolbar shows a menu button that holds a copy of it.
    /// </summary>
    /// <param name="clone">The copy.</param>
    /// <param name="allowTransformations">Whether the copy may be wrapped.</param>
    /// <returns>The menu button that holds the gallery, or the copy itself.</returns>
    private static FrameworkElement WrapClone(FrameworkElement clone, bool allowTransformations)
    {
        if (!allowTransformations || clone is not RibbonGallery)
        {
            return clone;
        }

        var wrapperButton = new RibbonMenuButton();
        _ = wrapperButton.Items.Add(clone);
        return wrapperButton;
    }

    /// <summary>Copies the properties of an element that have a value other than the default, to the copy.</summary>
    /// <param name="original">The element, or the control it is a part of.</param>
    /// <param name="clone">The copy.</param>
    /// <param name="cloningForTemplatePart">Whether the original is the control a copied part of a template belongs to.</param>
    private static void TransferProperties(FrameworkElement original, FrameworkElement clone, bool cloningForTemplatePart)
    {
        if (clone.GetType().IsInstanceOfType(original))
        {
            TransferPropertiesOfSameType(original, clone);
        }
        else
        {
            TransferPropertiesOfOtherType(original, clone, cloningForTemplatePart);
        }
    }

    /// <summary>Copies a list of properties.</summary>
    /// <param name="original">The element.</param>
    /// <param name="clone">The copy.</param>
    /// <param name="properties">The properties.</param>
    private static void TransferProperties(FrameworkElement original, FrameworkElement clone, IReadOnlyList<DependencyProperty> properties)
    {
        foreach (var property in properties)
        {
            TransferProperty(original, clone, property, property);
        }
    }

    /// <summary>Copies the properties of a control to a copy of the same type.</summary>
    /// <param name="original">The control.</param>
    /// <param name="clone">The copy.</param>
    private static void TransferPropertiesOfSameType(FrameworkElement original, FrameworkElement clone)
    {
        TransferProperties(original, clone, RibbonCloneProperties.PeerProperties);
        TransferProperties(original, clone, RibbonCloneProperties.FrameworkElementProperties);
        TransferProperty(original, clone, FrameworkElement.StyleProperty, FrameworkElement.StyleProperty);
        if (original is Control)
        {
            TransferControlProperties(original, clone);
        }

        TransferMarkupProperties(original, clone);
    }

    /// <summary>Copies the properties of a control, then those of its kind.</summary>
    /// <param name="original">The control.</param>
    /// <param name="clone">The copy.</param>
    private static void TransferControlProperties(FrameworkElement original, FrameworkElement clone)
    {
        TransferProperties(original, clone, RibbonCloneProperties.ControlProperties);
        TransferProperties(original, clone, RibbonCloneProperties.RibbonControlProperties);
        TransferProperties(original, clone, RibbonCloneProperties.RibbonBrushProperties);
        if (original is ContentControl)
        {
            TransferContentControlProperties(original, clone);
        }
        else if (original is ItemsControl)
        {
            TransferItemsControlProperties(original, clone);
        }
        else if (original is TextBox)
        {
            TransferProperties(original, clone, RibbonCloneProperties.TextBoxProperties);
        }
    }

    /// <summary>Copies the properties of a content control, a button or a gallery item.</summary>
    /// <param name="original">The control.</param>
    /// <param name="clone">The copy.</param>
    private static void TransferContentControlProperties(FrameworkElement original, FrameworkElement clone)
    {
        TransferProperties(original, clone, RibbonCloneProperties.ContentControlProperties);
        if (original is ButtonBase)
        {
            TransferProperties(original, clone, RibbonCloneProperties.ButtonProperties);
            if (original is ToggleButton)
            {
                TransferProperties(original, clone, RibbonCloneProperties.ToggleButtonProperties);
            }
        }
        else if (original is RibbonGalleryItem)
        {
            TransferProperties(original, clone, RibbonCloneProperties.RibbonGalleryItemProperties);
        }
    }

    /// <summary>Copies the properties of an items control, its items, and the properties of its kind.</summary>
    /// <param name="original">The control.</param>
    /// <param name="clone">The copy.</param>
    private static void TransferItemsControlProperties(FrameworkElement original, FrameworkElement clone)
    {
        TransferProperties(original, clone, RibbonCloneProperties.ItemsControlProperties);
        TransferProperties(original, clone, RibbonCloneProperties.ScrollProperties);
        TransferItems((ItemsControl)original, (ItemsControl)clone);
        if (original is HeaderedItemsControl)
        {
            TransferHeaderedItemsControlProperties(original, clone);
        }
        else if (original is RibbonMenuButton)
        {
            TransferRibbonMenuButtonProperties(original, clone);
        }
        else if (original is RibbonGallery)
        {
            TransferProperties(original, clone, RibbonCloneProperties.RibbonGalleryProperties);
        }
    }

    /// <summary>Copies the properties of an items control with a header: a menu item, a gallery category or a group.</summary>
    /// <param name="original">The control.</param>
    /// <param name="clone">The copy.</param>
    private static void TransferHeaderedItemsControlProperties(FrameworkElement original, FrameworkElement clone)
    {
        TransferProperties(original, clone, RibbonCloneProperties.HeaderedItemsControlProperties);
        if (original is RibbonMenuItem)
        {
            TransferProperties(original, clone, RibbonCloneProperties.RibbonMenuItemProperties);
            if (original is RibbonSplitMenuItem)
            {
                TransferProperties(original, clone, RibbonCloneProperties.RibbonSplitMenuItemProperties);
            }
        }
        else if (original is RibbonGalleryCategory)
        {
            TransferProperties(original, clone, RibbonCloneProperties.RibbonGalleryCategoryProperties);
        }
        else if (original is RibbonGroup)
        {
            TransferProperties(original, clone, RibbonCloneProperties.RibbonGroupProperties);
        }
    }

    /// <summary>Copies the properties of a menu button and of the split button and combo box that derive from it.</summary>
    /// <param name="original">The control.</param>
    /// <param name="clone">The copy.</param>
    private static void TransferRibbonMenuButtonProperties(FrameworkElement original, FrameworkElement clone)
    {
        TransferProperties(original, clone, RibbonCloneProperties.RibbonMenuButtonProperties);
        if (original is RibbonSplitButton)
        {
            TransferProperties(original, clone, RibbonCloneProperties.RibbonSplitButtonProperties);
        }
        else if (original is RibbonComboBox)
        {
            TransferProperties(original, clone, RibbonCloneProperties.RibbonComboBoxProperties);
        }
    }

    /// <summary>
    /// Copies the properties of a control to a copy that is a different control: the header of a split button, a menu item that became a button or
    /// a menu button, or a gallery in a menu button.
    /// </summary>
    /// <param name="original">The control.</param>
    /// <param name="clone">The copy.</param>
    /// <param name="cloningForTemplatePart">Whether a part of the template of the control is copied.</param>
    private static void TransferPropertiesOfOtherType(FrameworkElement original, FrameworkElement clone, bool cloningForTemplatePart)
    {
        TransferProperties(original, clone, RibbonCloneProperties.PeerProperties);
        TransferProperties(original, clone, RibbonCloneProperties.FrameworkElementProperties);
        TransferProperties(original, clone, RibbonCloneProperties.ControlProperties);
        if (original is RibbonSplitButton)
        {
            TransferSplitButtonHeaderProperties(original, clone);
        }
        else if (original is RibbonMenuItem)
        {
            TransferMenuItemProperties(original, clone, cloningForTemplatePart);
        }
        else if (original is RibbonGallery)
        {
            // A gallery is shown in a menu button, which takes the properties all ribbon controls have.
            TransferProperties(original, clone, RibbonCloneProperties.RibbonControlProperties);
            TransferProperties(original, clone, RibbonCloneProperties.RibbonBrushProperties);
        }
    }

    /// <summary>Copies the properties of a split button to the button that is added for its header.</summary>
    /// <param name="original">The split button.</param>
    /// <param name="clone">The button.</param>
    private static void TransferSplitButtonHeaderProperties(FrameworkElement original, FrameworkElement clone)
    {
        TransferProperties(original, clone, RibbonCloneProperties.RibbonControlProperties);
        TransferProperties(original, clone, RibbonCloneProperties.RibbonBrushProperties);
        TransferProperty(original, clone, RibbonSplitButton.IsCheckedProperty, ToggleButton.IsCheckedProperty);
        TransferProperty(original, clone, RibbonSplitButton.HeaderQuickAccessToolBarIdProperty, RibbonControlService.QuickAccessToolBarIdProperty);
        TransferProperty(original, clone, RibbonSplitButton.CommandProperty, ButtonBase.CommandProperty);
        TransferProperty(original, clone, RibbonSplitButton.CommandParameterProperty, ButtonBase.CommandParameterProperty);
        TransferProperty(original, clone, RibbonSplitButton.CommandTargetProperty, ButtonBase.CommandTargetProperty);
    }

    /// <summary>Copies the properties of a menu item to the control that is added to the toolbar for it.</summary>
    /// <param name="original">The menu item.</param>
    /// <param name="clone">The control.</param>
    /// <param name="cloningForTemplatePart">Whether a part of the template of the control is copied.</param>
    private static void TransferMenuItemProperties(FrameworkElement original, FrameworkElement clone, bool cloningForTemplatePart)
    {
        TransferProperties(original, clone, RibbonCloneProperties.RibbonBrushProperties);
        if (original.GetValue(HeaderedItemsControl.HeaderProperty) is string)
        {
            TransferProperty(original, clone, HeaderedItemsControl.HeaderProperty, RibbonControlService.LabelProperty);
        }

        TransferProperty(original, clone, RibbonMenuItem.QuickAccessToolBarImageSourceProperty, RibbonControlService.SmallImageSourceProperty);
        TransferProperty(original, clone, RibbonControlService.ToolTipTitleProperty, RibbonControlService.ToolTipTitleProperty);
        TransferProperty(original, clone, RibbonControlService.ToolTipDescriptionProperty, RibbonControlService.ToolTipDescriptionProperty);
        TransferProperty(original, clone, RibbonControlService.ToolTipImageSourceProperty, RibbonControlService.ToolTipImageSourceProperty);
        TransferProperty(original, clone, RibbonControlService.ToolTipFooterTitleProperty, RibbonControlService.ToolTipFooterTitleProperty);
        TransferProperty(original, clone, RibbonControlService.ToolTipFooterDescriptionProperty, RibbonControlService.ToolTipFooterDescriptionProperty);
        TransferProperty(original, clone, RibbonControlService.ToolTipFooterImageSourceProperty, RibbonControlService.ToolTipFooterImageSourceProperty);
        TransferProperty(original, clone, RibbonControlService.QuickAccessToolBarIdProperty, RibbonControlService.QuickAccessToolBarIdProperty);
        if (clone is ButtonBase)
        {
            TransferMenuItemCommandProperties(original, clone);
            if (original is RibbonSplitMenuItem && cloningForTemplatePart)
            {
                TransferProperty(original, clone, RibbonSplitMenuItem.HeaderQuickAccessToolBarIdProperty, RibbonControlService.QuickAccessToolBarIdProperty);
            }
        }
        else if (clone is RibbonMenuButton)
        {
            TransferMenuItemToMenuButton(original, clone);
        }
    }

    /// <summary>Copies the check state and the command of a menu item to the button that is added for it.</summary>
    /// <param name="original">The menu item.</param>
    /// <param name="clone">The button.</param>
    private static void TransferMenuItemCommandProperties(FrameworkElement original, FrameworkElement clone)
    {
        TransferProperty(original, clone, RibbonMenuItem.IsCheckedProperty, ToggleButton.IsCheckedProperty);
        TransferProperty(original, clone, RibbonMenuItem.CommandProperty, ButtonBase.CommandProperty);
        TransferProperty(original, clone, RibbonMenuItem.CommandParameterProperty, ButtonBase.CommandParameterProperty);
        TransferProperty(original, clone, RibbonMenuItem.CommandTargetProperty, ButtonBase.CommandTargetProperty);
    }

    /// <summary>Copies a menu item with items to the menu button, or for a split menu item the split button, that is added for it.</summary>
    /// <param name="original">The menu item.</param>
    /// <param name="clone">The menu button.</param>
    private static void TransferMenuItemToMenuButton(FrameworkElement original, FrameworkElement clone)
    {
        // The items of a split menu item are copied for a menu button and a split button, and the items of a menu item for a menu button.
        TransferProperties(original, clone, RibbonCloneProperties.ItemsControlProperties);
        TransferItems((ItemsControl)original, (ItemsControl)clone);
        TransferProperties(original, clone, RibbonCloneProperties.RibbonMenuButtonProperties);
        if (original is not RibbonSplitMenuItem || clone is not RibbonSplitButton)
        {
            return;
        }

        TransferSplitMenuItemToSplitButton(original, clone);
    }

    /// <summary>Copies the properties of a split menu item to the split button that is added for it.</summary>
    /// <param name="original">The split menu item.</param>
    /// <param name="clone">The split button.</param>
    private static void TransferSplitMenuItemToSplitButton(FrameworkElement original, FrameworkElement clone)
    {
        TransferProperty(original, clone, RibbonMenuItem.IsCheckableProperty, RibbonSplitButton.IsCheckableProperty);
        TransferProperty(original, clone, RibbonMenuItem.IsCheckedProperty, RibbonSplitButton.IsCheckedProperty);
        TransferProperty(original, clone, RibbonMenuItem.CommandProperty, RibbonSplitButton.CommandProperty);
        TransferProperty(original, clone, RibbonMenuItem.CommandParameterProperty, RibbonSplitButton.CommandParameterProperty);
        TransferProperty(original, clone, RibbonMenuItem.CommandTargetProperty, RibbonSplitButton.CommandTargetProperty);
        TransferProperty(original, clone, RibbonSplitMenuItem.DropDownToolTipTitleProperty, RibbonSplitButton.DropDownToolTipTitleProperty);
        TransferProperty(original, clone, RibbonSplitMenuItem.DropDownToolTipDescriptionProperty, RibbonSplitButton.DropDownToolTipDescriptionProperty);
        TransferProperty(original, clone, RibbonSplitMenuItem.DropDownToolTipImageSourceProperty, RibbonSplitButton.DropDownToolTipImageSourceProperty);
        TransferProperty(original, clone, RibbonSplitMenuItem.DropDownToolTipFooterTitleProperty, RibbonSplitButton.DropDownToolTipFooterTitleProperty);
        TransferProperty(original, clone, RibbonSplitMenuItem.DropDownToolTipFooterDescriptionProperty, RibbonSplitButton.DropDownToolTipFooterDescriptionProperty);
        TransferProperty(original, clone, RibbonSplitMenuItem.DropDownToolTipFooterImageSourceProperty, RibbonSplitButton.DropDownToolTipFooterImageSourceProperty);
    }

    /// <summary>
    /// Copies a property that has a value other than its default: a binding is bound again, a dynamic resource is referenced again, and any other value
    /// is copied, an element or a freezable that cannot be frozen as a copy.
    /// </summary>
    /// <param name="original">The element.</param>
    /// <param name="clone">The copy.</param>
    /// <param name="originalProperty">The property to read.</param>
    /// <param name="cloneProperty">The property to write.</param>
    private static void TransferProperty(DependencyObject original, DependencyObject clone, DependencyProperty originalProperty, DependencyProperty cloneProperty)
    {
        if (DependencyPropertyHelper.GetValueSource(original, originalProperty).BaseValueSource <= BaseValueSource.Default)
        {
            return;
        }

        var binding = BindingOperations.GetBindingBase(original, originalProperty);
        if (binding is not null)
        {
            _ = BindingOperations.SetBinding(clone, cloneProperty, binding);
        }
        else if (original.ReadLocalValue(originalProperty) is Expression expression)
        {
            TransferDynamicResource(expression, clone, cloneProperty);
        }
        else
        {
            TransferValue(original, clone, originalProperty, cloneProperty);
        }
    }

    /// <summary>
    /// Copies the value of a property. A value that is the element itself is not copied: the data context of a control that a content presenter shows is the control, which
    /// would have it copy itself without end.
    /// </summary>
    /// <param name="original">The element.</param>
    /// <param name="clone">The copy.</param>
    /// <param name="originalProperty">The property to read.</param>
    /// <param name="cloneProperty">The property to write.</param>
    private static void TransferValue(DependencyObject original, DependencyObject clone, DependencyProperty originalProperty, DependencyProperty cloneProperty)
    {
        var value = original.GetValue(originalProperty);
        if (ReferenceEquals(value, original))
        {
            return;
        }

        clone.SetValue(cloneProperty, CreateClone(value));
    }

    /// <summary>References the resource of a dynamic resource expression again.</summary>
    /// <param name="expression">The expression.</param>
    /// <param name="clone">The copy.</param>
    /// <param name="cloneProperty">The property to write.</param>
    private static void TransferDynamicResource(Expression expression, DependencyObject clone, DependencyProperty cloneProperty)
    {
        if (ResourceReferenceConverter.ConvertTo(expression, typeof(MarkupExtension)) is not DynamicResourceExtension dynamicResource)
        {
            return;
        }

        clone.SetValue(cloneProperty, dynamicResource.ProvideValue(null));
    }

    /// <summary>Copies the properties of the markup of an element, which are the ones set on it, to the copy, unless they were copied before.</summary>
    /// <param name="original">The element.</param>
    /// <param name="clone">The copy.</param>
    private static void TransferMarkupProperties(object original, object clone)
    {
        foreach (var markupProperty in MarkupWriter.GetMarkupObjectFor(original).Properties)
        {
            if (markupProperty.DependencyProperty is not null)
            {
                TransferMarkupDependencyProperty(markupProperty, (DependencyObject)clone);
            }
            else if (markupProperty.PropertyDescriptor is not null)
            {
                TransferMarkupClrProperty(markupProperty, clone);
            }
        }
    }

    /// <summary>Copies a dependency property of the markup, unless the copy has a value for it from a template or a higher source, or it is a property that is not copied.</summary>
    /// <param name="markupProperty">The property.</param>
    /// <param name="clone">The copy.</param>
    private static void TransferMarkupDependencyProperty(MarkupProperty markupProperty, DependencyObject clone)
    {
        var property = markupProperty.DependencyProperty;

        // A property that was copied before is omitted now.
        if (DependencyPropertyHelper.GetValueSource(clone, property).BaseValueSource >= BaseValueSource.ParentTemplate || IsOmittedFromClone(property))
        {
            return;
        }

        if (markupProperty.Value is BindingBase binding)
        {
            _ = BindingOperations.SetBinding(clone, property, binding);
        }
        else if (markupProperty.Value is MarkupExtension markupExtension)
        {
            clone.SetValue(property, markupExtension.ProvideValue(null));
        }
        else
        {
            clone.SetValue(property, CreateClone(markupProperty.Value));
        }
    }

    /// <summary>Determines whether a property is left out of a copy: the key tips of the controls in the toolbar are generated separately, and a copy starts closed.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether the property is not copied.</returns>
    private static bool IsOmittedFromClone(DependencyProperty property) =>
        property == KeyTipService.KeyTipProperty
        || property == RibbonSplitButton.HeaderKeyTipProperty
        || property == RibbonMenuButton.IsDropDownOpenProperty
        || property == RibbonGroup.IsDropDownOpenProperty
        || property == MenuItem.IsSubmenuOpenProperty
        || IsItemForItemContainer(property);

    /// <summary>
    /// Determines whether a property is the one the generator of the containers of an items control sets on a container to tell its item, which WPF does not
    /// list in the markup of an element. A container that is its own item has itself as the value, so copying it would never end.
    /// </summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether the property tells the item of a container.</returns>
    private static bool IsItemForItemContainer(DependencyProperty property) =>
        property.OwnerType == typeof(ItemContainerGenerator) && string.Equals(property.Name, "ItemForItemContainer", StringComparison.Ordinal);

    /// <summary>Copies a property of the markup that is no dependency property: the items of a list, or a value.</summary>
    /// <param name="markupProperty">The property.</param>
    /// <param name="clone">The copy.</param>
    private static void TransferMarkupClrProperty(MarkupProperty markupProperty, object clone)
    {
        var descriptor = markupProperty.PropertyDescriptor;
        if (descriptor.SerializationVisibility != DesignerSerializationVisibility.Content)
        {
            descriptor.SetValue(clone, CreateClone(markupProperty.Value));
            return;
        }

        // The items of an items control are copied with the properties of the control.
        if (markupProperty.Name == nameof(ItemsControl.Items) && descriptor.ComponentType == typeof(ItemsControl))
        {
            return;
        }

        if (descriptor.GetValue(clone) is IList items)
        {
            foreach (var subObject in markupProperty.Items)
            {
                _ = items.Add(CreateClone(subObject.Instance));
            }
        }
        else
        {
            descriptor.SetValue(clone, CreateClone(markupProperty.Value));
        }
    }

    /// <summary>Copies the items of an items control, unless its items come from a source, which is copied with the other properties.</summary>
    /// <param name="originalItemsControl">The items control.</param>
    /// <param name="cloneItemsControl">The copy.</param>
    private static void TransferItems(ItemsControl originalItemsControl, ItemsControl cloneItemsControl)
    {
        if (originalItemsControl.ItemsSource is not null)
        {
            return;
        }

        for (var i = 0; i < originalItemsControl.Items.Count; i++)
        {
            _ = cloneItemsControl.Items.Add(CreateClone(originalItemsControl.Items[i]));
        }
    }
}

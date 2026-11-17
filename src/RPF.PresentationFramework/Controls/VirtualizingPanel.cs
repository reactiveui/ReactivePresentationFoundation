// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Provides a framework for panels that virtualize their child data collection.</summary>
/// <remarks>
/// A <see cref="VirtualizingStackPanel"/> that hosts the items of an items control realizes their containers itself through
/// <see cref="ItemContainerGenerator"/>; other derived panels get every container from the items control, as non-virtualizing panels do.
/// </remarks>
[SuppressMessage("Design", "SST1496", Justification = "WPF declares VirtualizingPanel abstract without abstract members; derived panels supply the layout.")]
public abstract class VirtualizingPanel : Panel
{
    /// <summary>Identifies the IsVirtualizing attached property.</summary>
    public static readonly DependencyProperty IsVirtualizingProperty = DependencyProperty.RegisterAttached(
        "IsVirtualizing",
        typeof(bool),
        typeof(VirtualizingPanel),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure, OnVirtualizationPropertyChanged));

    /// <summary>Identifies the VirtualizationMode attached property.</summary>
    public static readonly DependencyProperty VirtualizationModeProperty = DependencyProperty.RegisterAttached(
        nameof(VirtualizationMode),
        typeof(VirtualizationMode),
        typeof(VirtualizingPanel),
        new FrameworkPropertyMetadata(VirtualizationMode.Standard, FrameworkPropertyMetadataOptions.AffectsMeasure, OnVirtualizationPropertyChanged));

    /// <summary>Identifies the IsVirtualizingWhenGrouping attached property.</summary>
    public static readonly DependencyProperty IsVirtualizingWhenGroupingProperty = DependencyProperty.RegisterAttached(
        "IsVirtualizingWhenGrouping",
        typeof(bool),
        typeof(VirtualizingPanel),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure, OnVirtualizationPropertyChanged, CoerceIsVirtualizingWhenGrouping));

    /// <summary>Identifies the ScrollUnit attached property.</summary>
    public static readonly DependencyProperty ScrollUnitProperty = DependencyProperty.RegisterAttached(
        nameof(ScrollUnit),
        typeof(ScrollUnit),
        typeof(VirtualizingPanel),
        new FrameworkPropertyMetadata(ScrollUnit.Item, FrameworkPropertyMetadataOptions.AffectsMeasure, OnVirtualizationPropertyChanged));

    /// <summary>Identifies the CacheLength attached property.</summary>
    public static readonly DependencyProperty CacheLengthProperty = DependencyProperty.RegisterAttached(
        "CacheLength",
        typeof(VirtualizationCacheLength),
        typeof(VirtualizingPanel),
        new FrameworkPropertyMetadata(new VirtualizationCacheLength(1), FrameworkPropertyMetadataOptions.AffectsMeasure, OnVirtualizationPropertyChanged),
        static value => IsValidCacheLength((VirtualizationCacheLength)value));

    /// <summary>Identifies the CacheLengthUnit attached property.</summary>
    public static readonly DependencyProperty CacheLengthUnitProperty = DependencyProperty.RegisterAttached(
        "CacheLengthUnit",
        typeof(VirtualizationCacheLengthUnit),
        typeof(VirtualizingPanel),
        new FrameworkPropertyMetadata(VirtualizationCacheLengthUnit.Page, FrameworkPropertyMetadataOptions.AffectsMeasure, OnVirtualizationPropertyChanged));

    /// <summary>Identifies the IsContainerVirtualizable attached property.</summary>
    public static readonly DependencyProperty IsContainerVirtualizableProperty = DependencyProperty.RegisterAttached(
        "IsContainerVirtualizable",
        typeof(bool),
        typeof(VirtualizingPanel),
        new FrameworkPropertyMetadata(true));

    /// <summary>The generator whose change notifications are forwarded, or null before one is connected.</summary>
    private ItemContainerGenerator? _connectedGenerator;

    /// <summary>Initializes a new instance of the <see cref="VirtualizingPanel"/> class.</summary>
    protected VirtualizingPanel()
    {
    }

    /// <summary>Gets whether the panel can virtualize and scroll hierarchical content.</summary>
    public bool CanHierarchicallyScrollAndVirtualize => CanHierarchicallyScrollAndVirtualizeCore;

    /// <summary>Gets the generator of the items control that hosts this panel, or null when the panel is not an items host.</summary>
    public IItemContainerGenerator ItemContainerGenerator
    {
        get
        {
            var generator = ItemsControl.GetItemsOwner(this)?.ItemContainerGenerator;
            if (!ReferenceEquals(generator, _connectedGenerator))
            {
                Reconnect(generator);
            }

            return generator!;
        }
    }

    /// <summary>Gets a value indicating whether the panel realizes the containers of the items it hosts itself, through the generator.</summary>
    internal virtual bool GeneratesContainersOnDemand => false;

    /// <summary>Gets whether the panel can virtualize and scroll hierarchical content.</summary>
    protected virtual bool CanHierarchicallyScrollAndVirtualizeCore => false;

    /// <summary>Gets whether virtualization is enabled.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>True when virtualization is enabled.</returns>
    public static bool GetIsVirtualizing(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsVirtualizingProperty)!;
    }

    /// <summary>Sets whether virtualization is enabled.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">True to enable virtualization.</param>
    public static void SetIsVirtualizing(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsVirtualizingProperty, value);
    }

    /// <summary>Gets the virtualization mode.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The virtualization mode.</returns>
    public static VirtualizationMode GetVirtualizationMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (VirtualizationMode)element.GetValue(VirtualizationModeProperty)!;
    }

    /// <summary>Sets the virtualization mode.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The virtualization mode.</param>
    public static void SetVirtualizationMode(DependencyObject element, VirtualizationMode value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(VirtualizationModeProperty, value);
    }

    /// <summary>Gets whether virtualization stays enabled while items are grouped.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>True when virtualization applies to grouped items.</returns>
    public static bool GetIsVirtualizingWhenGrouping(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsVirtualizingWhenGroupingProperty)!;
    }

    /// <summary>Sets whether virtualization stays enabled while items are grouped.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">True to virtualize grouped items.</param>
    public static void SetIsVirtualizingWhenGrouping(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsVirtualizingWhenGroupingProperty, value);
    }

    /// <summary>Gets the unit used for scrolling.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The scroll unit.</returns>
    public static ScrollUnit GetScrollUnit(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ScrollUnit)element.GetValue(ScrollUnitProperty)!;
    }

    /// <summary>Sets the unit used for scrolling.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The scroll unit.</param>
    public static void SetScrollUnit(DependencyObject element, ScrollUnit value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ScrollUnitProperty, value);
    }

    /// <summary>Gets the size of the cache before and after the viewport.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The cache length.</returns>
    public static VirtualizationCacheLength GetCacheLength(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (VirtualizationCacheLength)element.GetValue(CacheLengthProperty)!;
    }

    /// <summary>Sets the size of the cache before and after the viewport.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The cache length.</param>
    public static void SetCacheLength(DependencyObject element, VirtualizationCacheLength value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CacheLengthProperty, value);
    }

    /// <summary>Gets the unit of the cache length.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The cache length unit.</returns>
    public static VirtualizationCacheLengthUnit GetCacheLengthUnit(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (VirtualizationCacheLengthUnit)element.GetValue(CacheLengthUnitProperty)!;
    }

    /// <summary>Sets the unit of the cache length.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The cache length unit.</param>
    public static void SetCacheLengthUnit(DependencyObject element, VirtualizationCacheLengthUnit value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CacheLengthUnitProperty, value);
    }

    /// <summary>Gets whether a container may be virtualized.</summary>
    /// <param name="element">The container to query.</param>
    /// <returns>True when the container may be virtualized.</returns>
    public static bool GetIsContainerVirtualizable(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsContainerVirtualizableProperty)!;
    }

    /// <summary>Sets whether a container may be virtualized.</summary>
    /// <param name="element">The container to change.</param>
    /// <param name="value">True to allow virtualization.</param>
    public static void SetIsContainerVirtualizable(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsContainerVirtualizableProperty, value);
    }

    /// <summary>Gets the logical offset of a child from the top of the panel.</summary>
    /// <param name="child">The child to locate.</param>
    /// <returns>The offset in logical units.</returns>
    public double GetItemOffset(UIElement child) => GetItemOffsetCore(child);

    /// <summary>Gets whether a change to the items collection affects layout.</summary>
    /// <param name="areItemChangesLocal">Whether the change is a direct change to this panel's children.</param>
    /// <param name="args">The change description.</param>
    /// <returns>True when layout is affected.</returns>
    public bool ShouldItemsChangeAffectLayout(bool areItemChangesLocal, ItemsChangedEventArgs args) => ShouldItemsChangeAffectLayoutCore(areItemChangesLocal, args);

    /// <summary>Generates the item at an index and brings it into view.</summary>
    /// <param name="index">The index of the item to reveal.</param>
    public void BringIndexIntoViewPublic(int index) => BringIndexIntoView(index);

    /// <summary>Invalidates the hosting items control's layout when a virtualization property changes.</summary>
    /// <param name="target">The element whose property changed.</param>
    /// <param name="args">The change description.</param>
    internal static void OnVirtualizationPropertyChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not ItemsControl { ItemsHostPanel: { } host } owner)
        {
            return;
        }

        if (args.Property == IsVirtualizingProperty && owner is TreeView or TreeViewItem)
        {
            owner.OnIsVirtualizingChanged();
            host = owner.ItemsHostPanel;
        }

        host.InvalidateMeasure();
        if (owner is not TreeView tree || !IsPropagatedProperty(args.Property))
        {
            return;
        }

        tree.PropagateVirtualization(host);
    }

    /// <summary>Brings the item at an index into view.</summary>
    /// <param name="index">The index of the item to reveal.</param>
    protected internal virtual void BringIndexIntoView(int index)
    {
    }

    /// <summary>Gets the logical offset of a child from the top of the panel.</summary>
    /// <param name="child">The child to locate.</param>
    /// <returns>The offset in logical units.</returns>
    protected virtual double GetItemOffsetCore(UIElement child) => 0;

    /// <summary>Adds a generated child without the validation of the public collection.</summary>
    /// <param name="child">The child to add.</param>
    protected void AddInternalChild(UIElement child) => _ = InternalChildren.AddInternal(child);

    /// <summary>Inserts a generated child without the validation of the public collection.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="child">The child to insert.</param>
    protected void InsertInternalChild(int index, UIElement child) => InternalChildren.InsertInternal(index, child);

    /// <summary>Removes virtualized children without the validation of the public collection.</summary>
    /// <param name="index">The index of the first child to remove.</param>
    /// <param name="range">The number of children to remove.</param>
    protected void RemoveInternalChildRange(int index, int range) => InternalChildren.RemoveRangeInternal(index, range);

    /// <summary>Responds to changes in the items collection of the hosting items control.</summary>
    /// <param name="sender">The generator that raised the change.</param>
    /// <param name="args">The change description.</param>
    protected virtual void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
    }

    /// <summary>Gets whether a change to the items collection affects layout.</summary>
    /// <param name="areItemChangesLocal">Whether the change is a direct change to this panel's children.</param>
    /// <param name="args">The change description.</param>
    /// <returns>True when layout is affected.</returns>
    protected virtual bool ShouldItemsChangeAffectLayoutCore(bool areItemChangesLocal, ItemsChangedEventArgs args) => true;

    /// <summary>Responds to the base panel clearing its children.</summary>
    protected virtual void OnClearChildren()
    {
    }

    /// <summary>Checks whether a property is one a tree view passes on to its item containers.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether the property is propagated.</returns>
    private static bool IsPropagatedProperty(DependencyProperty property) =>
        property == IsVirtualizingProperty || property == IsVirtualizingWhenGroupingProperty || property == VirtualizationModeProperty || property == ScrollUnitProperty;

    /// <summary>Limits the grouping flag to elements that virtualize.</summary>
    /// <param name="target">The element being coerced.</param>
    /// <param name="baseValue">The requested value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceIsVirtualizingWhenGrouping(DependencyObject target, object baseValue) => GetIsVirtualizing(target) && (bool)baseValue;

    /// <summary>Checks that a cache length has nonnegative sizes.</summary>
    /// <param name="cacheLength">The cache length.</param>
    /// <returns>True when both sizes are nonnegative.</returns>
    private static bool IsValidCacheLength(VirtualizationCacheLength cacheLength) => cacheLength.CacheBeforeViewport >= 0 && cacheLength.CacheAfterViewport >= 0;

    /// <summary>Moves the change subscription to the current generator.</summary>
    /// <param name="generator">The generator now in use.</param>
    private void Reconnect(ItemContainerGenerator? generator)
    {
        if (_connectedGenerator is not null)
        {
            _connectedGenerator.ItemsChanged -= OnGeneratorItemsChanged;
        }

        _connectedGenerator = generator;
        if (generator is null)
        {
            return;
        }

        generator.ItemsChanged += OnGeneratorItemsChanged;
    }

    /// <summary>Forwards generator changes to the panel hook.</summary>
    /// <param name="sender">The generator.</param>
    /// <param name="args">The change description.</param>
    private void OnGeneratorItemsChanged(object sender, ItemsChangedEventArgs args) => OnItemsChanged(sender, args);
}

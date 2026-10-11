// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonMenuItemsPanel.cs.
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Stacks the items of a ribbon menu and shares the space left over among the galleries registered for star layout.</summary>
public class RibbonMenuItemsPanel : VirtualizingStackPanel, ISupportStarLayout
{
    /// <summary>The providers, galleries in practice, that take a share of the space the other items leave.</summary>
    private readonly WeakHashSet<IProvideStarLayoutInfoBase> _registeredStarLayoutProviders = new();

    /// <summary>The ribbon menu this panel hosts the items of, kept so the panel can withdraw when it stops being the host.</summary>
    private ItemsControl _owner;

    /// <summary>Initializes static members of the <see cref="RibbonMenuItemsPanel"/> class.</summary>
    static RibbonMenuItemsPanel() =>
        OrientationProperty.OverrideMetadata(typeof(RibbonMenuItemsPanel), new FrameworkPropertyMetadata(Orientation.Vertical));

    /// <summary>Gets a value indicating whether the panel is measuring the star layout providers with their share of the left over space.</summary>
    public bool IsStarLayoutPass { get; private set; }

    /// <summary>Gets the size the items need when the width is not limited, below which the menu cannot be resized.</summary>
    internal Size CachedAutoSize { get; private set; }

    /// <summary>Gets a value indicating that the ribbon menu keeps a container for every item: its star layout measures them all.</summary>
    internal override bool GeneratesContainersOnDemand => false;

    /// <summary>Registers a provider that takes a share of the space the other items leave.</summary>
    /// <param name="starLayoutInfoProvider">The provider.</param>
    public void RegisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider)
    {
        ArgumentNullException.ThrowIfNull(starLayoutInfoProvider);
        if (!_registeredStarLayoutProviders.Add(starLayoutInfoProvider))
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <summary>Removes a provider registered for star layout.</summary>
    /// <param name="starLayoutInfoProvider">The provider.</param>
    public void UnregisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider)
    {
        ArgumentNullException.ThrowIfNull(starLayoutInfoProvider);
        if (!_registeredStarLayoutProviders.Remove(starLayoutInfoProvider))
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <summary>Scrolls the item at an index into view.</summary>
    /// <param name="index">The index of the item.</param>
    internal void BringIndexIntoViewInternal(int index) => BringIndexIntoView(index);

    /// <summary>Tells the ribbon menu that owns the items which panel hosts them.</summary>
    /// <param name="oldIsItemsHost">Whether the panel was the host.</param>
    /// <param name="newIsItemsHost">Whether the panel is the host.</param>
    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);
        if (newIsItemsHost)
        {
            _owner = ItemsControl.GetItemsOwner(this);
            SetHost(_owner, this);
            return;
        }

        if (ReferenceEquals(GetHost(_owner), this))
        {
            SetHost(_owner, null);
        }

        _owner = null;
    }

    /// <summary>Measures the items, then measures the star layout providers again with their share of the space left over.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the panel needs.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        InitializeLayoutOnStars();
        var baseDesiredSize = base.MeasureOverride(availableSize);
        if (_registeredStarLayoutProviders.Count == 0)
        {
            return baseDesiredSize;
        }

        // The first pass sized every child to its content. A gallery then asks only for its minimum columns and one row.
        var maxChildWidth = 0.0;
        var totalChildHeight = 0.0;
        foreach (UIElement child in InternalChildren)
        {
            maxChildWidth = Math.Max(maxChildWidth, child.DesiredSize.Width);
            totalChildHeight += child.DesiredSize.Height;
        }

        var desiredSize = new Size(maxChildWidth, totalChildHeight);
        if (double.IsInfinity(availableSize.Width))
        {
            CachedAutoSize = desiredSize;
        }
        else
        {
            maxChildWidth = Math.Max(availableSize.Width, maxChildWidth);
        }

        IsStarLayoutPass = true;
        try
        {
            InitializeLayoutOnStars();

            // The pass runs even without space left over, so the galleries, measured without a limit before, can enable their scroll bars.
            var surplusHeight = Math.Max(availableSize.Height - totalChildHeight, 0.0) / _registeredStarLayoutProviders.Count;
            return MeasureStarLayoutProviders(desiredSize, maxChildWidth, surplusHeight);
        }
        finally
        {
            IsStarLayoutPass = false;
        }
    }

    /// <summary>Arranges the items in a column and gives the star layout providers their share of the space left over.</summary>
    /// <param name="finalSize">The space assigned to the panel.</param>
    /// <returns>The size the panel uses.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_registeredStarLayoutProviders.Count == 0)
        {
            return base.ArrangeOverride(finalSize);
        }

        var children = InternalChildren;
        var totalDesiredHeight = 0.0;
        for (var index = 0; index < children.Count; index++)
        {
            totalDesiredHeight += children[index].DesiredSize.Height;
        }

        var remainingHeight = finalSize.Height - totalDesiredHeight;
        var starLayoutTargets = GetStarLayoutProviderTargets();
        var surplusHeight = DoubleUtil.GreaterThan(remainingHeight, 0.0) && starLayoutTargets.Count > 0 ? remainingHeight / starLayoutTargets.Count : 0.0;
        var startY = 0.0;
        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            var height = child.DesiredSize.Height + (starLayoutTargets.Contains(child) ? surplusHeight : 0.0);
            child.Arrange(new(0.0, startY, finalSize.Width, height));
            startY += height;
        }

        return finalSize;
    }

    /// <summary>Gets the panel a ribbon menu records as the host of its items.</summary>
    /// <param name="owner">The ribbon menu, or null.</param>
    /// <returns>The recorded panel, or null.</returns>
    private static RibbonMenuItemsPanel GetHost(ItemsControl owner) => owner switch
    {
        RibbonMenuButton menuButton => menuButton.InternalItemsHost,
        RibbonMenuItem menuItem => menuItem.InternalItemsHost,
        _ => null,
    };

    /// <summary>Records in a ribbon menu the panel that hosts its items.</summary>
    /// <param name="owner">The ribbon menu, or null.</param>
    /// <param name="host">The panel, or null.</param>
    private static void SetHost(ItemsControl owner, RibbonMenuItemsPanel host)
    {
        if (owner is RibbonMenuButton menuButton)
        {
            menuButton.InternalItemsHost = host;
        }
        else if (owner is RibbonMenuItem menuItem)
        {
            menuItem.InternalItemsHost = host;
        }
    }

    /// <summary>Measures each star layout provider that is still a child with the height it asked for plus its share of the space left over.</summary>
    /// <param name="desiredSize">The size the children need after the first pass.</param>
    /// <param name="width">The width the providers are measured with.</param>
    /// <param name="surplusHeight">The share of the space left over each provider gets.</param>
    /// <returns>The size the panel needs.</returns>
    private Size MeasureStarLayoutProviders(Size desiredSize, double width, double surplusHeight)
    {
        List<IProvideStarLayoutInfoBase> removed = null;
        foreach (var provider in _registeredStarLayoutProviders)
        {
            var target = provider.TargetElement;
            if (target is null || !InternalChildren.Contains(target))
            {
                (removed ??= []).Add(provider);
                continue;
            }

            var heightBefore = target.DesiredSize.Height;
            target.Measure(new(width, heightBefore + surplusHeight));
            desiredSize = new(Math.Max(target.DesiredSize.Width, desiredSize.Width), desiredSize.Height - heightBefore + target.DesiredSize.Height);
        }

        // A provider whose element left the panel no longer takes part.
        if (removed is not null)
        {
            foreach (var provider in removed)
            {
                UnregisterStarLayoutProvider(provider);
            }
        }

        return desiredSize;
    }

    /// <summary>Lets each star layout provider prepare for a layout pass.</summary>
    private void InitializeLayoutOnStars()
    {
        foreach (var provider in _registeredStarLayoutProviders)
        {
            provider.OnInitializeLayout();
        }
    }

    /// <summary>Collects the elements of the star layout providers.</summary>
    /// <returns>The elements.</returns>
    private HashSet<UIElement> GetStarLayoutProviderTargets()
    {
        HashSet<UIElement> targets = [];
        foreach (var provider in _registeredStarLayoutProviders)
        {
            if (provider.TargetElement is { } target)
            {
                _ = targets.Add(target);
            }
        }

        return targets;
    }
}

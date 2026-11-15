// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonTabHeadersPanel.cs.
using System.Runtime.InteropServices;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>
/// Lays out the headers of the tabs of the ribbon next to each other, regular tabs first and the tabs of each contextual tab group after them. When they
/// do not fit it takes the padding out of the headers, then clips them to a common width, and it scrolls what still does not fit.
/// </summary>
public partial class RibbonTabHeadersPanel : Panel, IScrollInfo
{
    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonTabHeadersPanel));

    /// <summary>The narrowest a header is clipped to.</summary>
    private const double TabHeaderMinWidth = 30.0;

    /// <summary>The difference between the desired width and the available width below which they are the same, which keeps the scroll buttons from flickering.</summary>
    private const double DesiredWidthEpsilon = 1e-10;

    /// <summary>The share of the padding that is taken out on each side of a header.</summary>
    private const double PaddingShare = 0.5;

    /// <summary>The share of the reduced padding that is the opacity of the separators.</summary>
    private const double SeparatorOpacityShare = 0.2;

    /// <summary>The opacity of the separators between the headers while the padding is taken out.</summary>
    private double _separatorOpacity;

    /// <summary>The pen that draws the separators between the headers.</summary>
    private Pen _separatorPen;

    /// <summary>Gets the ribbon the headers belong to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets how much width of the panel is not taken by the headers.</summary>
    internal double SpaceAvailable { get; set; }

    /// <summary>Gets the tab header items control the panel hosts the headers of.</summary>
    private RibbonTabHeaderItemsControl ParentTabHeaderItemsControl => ItemsControl.GetItemsOwner(this) as RibbonTabHeaderItemsControl;

    /// <summary>Gets the pen that draws the separators between the headers; null while the ribbon has no border brush.</summary>
    private Pen SeparatorPen
    {
        get
        {
            if (_separatorPen is null && Ribbon is { BorderBrush: { } borderBrush })
            {
                _separatorPen = new(borderBrush.Clone(), 1.0);
            }

            return _separatorPen;
        }
    }

    /// <summary>Forgets the pen of the separators, as the border brush of the ribbon changed.</summary>
    internal void OnNotifyRibbonBorderBrushChanged()
    {
        _separatorPen = null;
        InvalidateVisual();
    }

    /// <summary>Measures the headers, reducing their padding and clipping them when they do not fit.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the headers need.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        // The headers of the contextual tab groups that are not visible are expected to be invisible themselves.
        _separatorOpacity = 0.0;
        if (InternalChildren.Count == 0)
        {
            return default;
        }

        Size childConstraint = new(double.PositiveInfinity, availableSize.Height);
        var initial = InitialMeasure(childConstraint);
        var desiredSize = initial.DesiredSize;
        var countContextualTabs = initial.CountVisibleTabs - initial.CountRegularTabs;
        SpaceAvailable = 0.0;
        var overflowWidth = desiredSize.Width - availableSize.Width;
        var showRegularTabHeaderToolTips = false;
        var showContextualTabHeaderToolTips = false;
        desiredSize = DoubleUtil.GreaterThan(overflowWidth, 0)
            ? MeasureOverflowing(childConstraint, initial, overflowWidth, out showRegularTabHeaderToolTips, out showContextualTabHeaderToolTips)
            : ApplyPaddingWithoutOverflow(availableSize, childConstraint, desiredSize, countContextualTabs > 0);

        // If the difference between the desired width and the constraint is that small, both are the same, which avoids unnecessary
        // inequalities in the extent and the viewport.
        if (Math.Abs(desiredSize.Width - availableSize.Width) < DesiredWidthEpsilon)
        {
            desiredSize.Width = availableSize.Width;
        }

        SpaceAvailable = availableSize.Width - desiredSize.Width;
        NotifyDesiredWidthChanged(false);
        UpdateToolTips(showRegularTabHeaderToolTips, showContextualTabHeaderToolTips);
        VerifyScrollData(availableSize.Width, desiredSize.Width);
        Ribbon?.ContextualTabGroupItemsControl?.InternalItemsHost?.InvalidateMeasure();
        return desiredSize;
    }

    /// <summary>Arranges the regular headers, then the headers of each contextual tab group in the order of the groups.</summary>
    /// <param name="finalSize">The space the panel has.</param>
    /// <returns>The size the panel takes.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        // The headers of the contextual tab groups that are not visible are expected to be invisible themselves.
        var childX = 0.0;
        Dictionary<object, List<RibbonTabHeaderAndIndex>> contextualTabHeaders = [];
        var ribbon = Ribbon;
        if (ribbon is not null)
        {
            ribbon.TabDisplayIndexToIndexMap.Clear();
            ribbon.TabIndexToDisplayIndexMap.Clear();
        }

        var displayIndex = 0;
        ArrangeRegularTabHeaders(finalSize, ribbon, contextualTabHeaders, ref displayIndex, ref childX);
        ArrangeContextualTabHeaders(finalSize, ribbon, contextualTabHeaders, ref displayIndex, ref childX);

        // This arrange happens after the arrange of the title panel, so the contextual tab groups have to be placed again whenever headers move.
        if (ribbon is not null)
        {
            if (ribbon.RibbonTitlePanel is { } titlePanel)
            {
                titlePanel.InvalidateMeasure();
                titlePanel.InvalidateArrange();
            }

            ribbon.ContextualTabGroupItemsControl?.InternalItemsHost?.InvalidateArrange();
        }

        InvalidateVisual();
        return finalSize;
    }

    /// <summary>Draws the separators between the headers while their padding is reduced.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (SystemParameters.HighContrast || !DoubleUtil.GreaterThan(_separatorOpacity, 0) || Ribbon is not { } ribbon || SeparatorPen is not { } separatorPen)
        {
            return;
        }

        DrawSeparators(drawingContext, ribbon, separatorPen);
    }

    /// <summary>Records in the tab header items control that this panel hosts its headers.</summary>
    /// <param name="oldIsItemsHost">Whether the panel was the host.</param>
    /// <param name="newIsItemsHost">Whether the panel is the host.</param>
    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);
        var tabHeaderItemsControl = ParentTabHeaderItemsControl;
        if (tabHeaderItemsControl is null)
        {
            return;
        }

        if (newIsItemsHost)
        {
            tabHeaderItemsControl.InternalItemsHost = this;
        }
        else if (ReferenceEquals(tabHeaderItemsControl.InternalItemsHost, this))
        {
            tabHeaderItemsControl.InternalItemsHost = null;
        }
    }

    /// <summary>Gets the width of the padding of a header.</summary>
    /// <param name="padding">The padding.</param>
    /// <returns>The sum of the left and the right padding.</returns>
    private static double HorizontalPadding(Thickness padding) => padding.Left + padding.Right;

    /// <summary>Gets the width a child had with the default padding, which differs from the width it has while the padding of the header is another.</summary>
    /// <param name="child">The child, measured without a limit of the width.</param>
    /// <returns>The width.</returns>
    private static double WidthAtDefaultPadding(UIElement child) =>
        child is RibbonTabHeader header ? child.DesiredSize.Width - (HorizontalPadding(header.Padding) - HorizontalPadding(header.DefaultPadding)) : child.DesiredSize.Width;

    /// <summary>Gets the width of a header, as it is or as it would be with the default padding.</summary>
    /// <param name="header">The header.</param>
    /// <param name="atDefaultPadding">Whether the width is that with the default padding.</param>
    /// <returns>The width.</returns>
    private static double GetWidth(RibbonTabHeader header, bool atDefaultPadding) => atDefaultPadding ? WidthAtDefaultPadding(header) : header.DesiredSize.Width;

    /// <summary>Draws a line after each visible header, in the order the headers are displayed.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="ribbon">The ribbon, which knows the order the headers are displayed in.</param>
    /// <param name="separatorPen">The pen.</param>
    private void DrawSeparators(DrawingContext drawingContext, Ribbon ribbon, Pen separatorPen)
    {
        var children = InternalChildren;
        var offsetX = -HorizontalOffset;
        separatorPen.Brush?.Opacity = _separatorOpacity;
        for (var i = 0; i < ribbon.TabDisplayIndexToIndexMap.Count; i++)
        {
            if (!ribbon.TabDisplayIndexToIndexMap.TryGetValue(i, out var index) || index < 0 || index >= children.Count || !children[index].IsVisible)
            {
                continue;
            }

            offsetX += children[index].DesiredSize.Width;
            drawingContext.DrawLine(separatorPen, new(offsetX, 0), new(offsetX, ActualHeight));
        }
    }

    /// <summary>Measures a header with the padding it started with, and adds up what the overflow computation needs.</summary>
    /// <param name="constraint">The size every child is measured with.</param>
    /// <returns>The sizes and counts.</returns>
    private InitialMeasureResult InitialMeasure(Size constraint)
    {
        var result = new InitialMeasureResult();
        var children = InternalChildren;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                continue;
            }

            if (child is RibbonTabHeader ribbonTabHeader)
            {
                // WPF measures with the default padding, which it assigns first. Assigning it here and the padding of the final layout later would change the
                // padding twice in every pass, and a change of the padding while the panel measures asks for another pass, which never ends. So the header
                // is measured with the padding it has, and the width it has with the default padding follows from the difference, as the padding adds to it.
                var tabHeaderPadding = HorizontalPadding(ribbonTabHeader.DefaultPadding);
                result.TotalDefaultPaddingAllTabHeaders += tabHeaderPadding;
                ribbonTabHeader.Measure(constraint);
                if (!ribbonTabHeader.IsContextualTab)
                {
                    result.TotalDefaultPaddingRegularTabHeaders += tabHeaderPadding;
                    result.TotalDesiredWidthRegularTabHeaders += WidthAtDefaultPadding(ribbonTabHeader);
                    result.CountRegularTabs++;
                }
            }
            else
            {
                child.Measure(constraint);
                result.TotalDesiredWidthRegularTabHeaders += child.DesiredSize.Width;
                result.CountRegularTabs++;
            }

            result.DesiredSize = new(result.DesiredSize.Width + WidthAtDefaultPadding(child), Math.Max(result.DesiredSize.Height, child.DesiredSize.Height));
            result.CountVisibleTabs++;
        }

        return result;
    }

    /// <summary>Measures the headers again, with less padding and clipped, as they do not fit.</summary>
    /// <param name="constraint">The size every child is measured with.</param>
    /// <param name="initial">The result of the first measure.</param>
    /// <param name="overflowWidth">How much wider than the space the headers are.</param>
    /// <param name="showRegularTabHeaderToolTips">Whether the regular headers are clipped, so they show their content as a tooltip.</param>
    /// <param name="showContextualTabHeaderToolTips">Whether the contextual headers are clipped, so they show their content as a tooltip.</param>
    /// <returns>The size the headers need.</returns>
    private Size MeasureOverflowing(
        Size constraint,
        InitialMeasureResult initial,
        double overflowWidth,
        out bool showRegularTabHeaderToolTips,
        out bool showContextualTabHeaderToolTips)
    {
        // Clipping is necessary when the padding of all headers is not enough, and the regular headers are clipped first.
        showRegularTabHeaderToolTips = false;
        showContextualTabHeaderToolTips = false;
        var totalClipWidthRegularTabHeaders = 0.0;
        var totalClipWidthContextualTabHeaders = 0.0;
        if (DoubleUtil.GreaterThan(overflowWidth, initial.TotalDefaultPaddingAllTabHeaders))
        {
            showRegularTabHeaderToolTips = true;
            totalClipWidthRegularTabHeaders = overflowWidth - initial.TotalDefaultPaddingAllTabHeaders;
        }

        var maxRegularTabHeaderWidth = CalculateMaxTabHeaderWidth(totalClipWidthRegularTabHeaders, false);

        // The regular headers are clipped to the least width, so the contextual headers have to be clipped too.
        if (DoubleUtil.AreClose(maxRegularTabHeaderWidth, TabHeaderMinWidth))
        {
            showContextualTabHeaderToolTips = true;
            var totalClipAmount = overflowWidth - initial.TotalDefaultPaddingAllTabHeaders;
            var usedClipAmount = initial.TotalDesiredWidthRegularTabHeaders - initial.TotalDefaultPaddingRegularTabHeaders - (TabHeaderMinWidth * initial.CountRegularTabs);
            totalClipWidthContextualTabHeaders = totalClipAmount - usedClipAmount;
        }

        var maxContextualTabHeaderWidth = CalculateMaxTabHeaderWidth(totalClipWidthContextualTabHeaders, true);
        double reducePaddingRegularTabHeader;
        var reducePaddingContextualTabHeader = 0.0;
        if (DoubleUtil.GreaterThanOrClose(initial.TotalDefaultPaddingRegularTabHeaders, overflowWidth))
        {
            reducePaddingRegularTabHeader = PaddingShare * overflowWidth / initial.CountRegularTabs;
            _separatorOpacity = Math.Max(0.0, reducePaddingRegularTabHeader * SeparatorOpacityShare);
        }
        else
        {
            _separatorOpacity = 1.0;
            reducePaddingRegularTabHeader = double.PositiveInfinity;

            // Without contextual tabs this becomes infinity.
            reducePaddingContextualTabHeader = PaddingShare * (overflowWidth - initial.TotalDefaultPaddingRegularTabHeaders) / (initial.CountVisibleTabs - initial.CountRegularTabs);
        }

        return FinalMeasure(constraint, reducePaddingContextualTabHeader, reducePaddingRegularTabHeader, maxContextualTabHeaderWidth, maxRegularTabHeaderWidth);
    }

    /// <summary>
    /// Gives the headers their default padding, and the headers of contextual tabs the extra padding their group wants, as there is space left over. A
    /// header gets its padding only when it differs from the one it has.
    /// </summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="childConstraint">The size every child is measured with.</param>
    /// <param name="desiredSize">The size the headers need with their default padding.</param>
    /// <param name="hasContextualTabs">Whether a header belongs to a contextual tab group.</param>
    /// <returns>The size the headers need with the padding they get.</returns>
    private Size ApplyPaddingWithoutOverflow(Size availableSize, Size childConstraint, Size desiredSize, bool hasContextualTabs)
    {
        // After assigning the default padding, there is extra space left. If contextual tabs need that extra space, they get more padding.
        var availableExtraWidthPerTab = 0.0;
        if (hasContextualTabs)
        {
            NotifyDesiredWidthChanged(true);
            availableExtraWidthPerTab = CalculateMaxPadding(availableSize.Width - desiredSize.Width);
        }

        foreach (UIElement child in InternalChildren)
        {
            if (child is not RibbonTabHeader { IsVisible: true } ribbonTabHeader)
            {
                continue;
            }

            var widthAtDefault = WidthAtDefaultPadding(ribbonTabHeader);
            var padding = ribbonTabHeader.DefaultPadding;
            if (ribbonTabHeader is { IsContextualTab: true, ContextualTabGroup: { } group } && DoubleUtil.GreaterThan(group.DesiredExtraPaddingPerTab, 0.0))
            {
                var availableExtraWidth = Math.Min(group.DesiredExtraPaddingPerTab, availableExtraWidthPerTab);
                padding.Left += availableExtraWidth * PaddingShare;
                padding.Right += availableExtraWidth * PaddingShare;
            }

            if (!ribbonTabHeader.Padding.Equals(padding))
            {
                ribbonTabHeader.Padding = padding;
                ribbonTabHeader.Measure(new(double.MaxValue, childConstraint.Height));
            }

            desiredSize.Width += ribbonTabHeader.DesiredSize.Width - widthAtDefault;
        }

        return desiredSize;
    }

    /// <summary>Measures all the children with the final constraints.</summary>
    /// <param name="constraint">The size the children are measured with, of which the width is replaced.</param>
    /// <param name="reducePaddingContextualTabHeader">The padding taken from each side of a contextual header.</param>
    /// <param name="reducePaddingRegularTabHeader">The padding taken from each side of a regular header.</param>
    /// <param name="maxContextualTabHeaderWidth">The width a contextual header is clipped to.</param>
    /// <param name="maxRegularTabHeaderWidth">The width a regular header is clipped to.</param>
    /// <returns>The size the headers need.</returns>
    private Size FinalMeasure(
        Size constraint,
        double reducePaddingContextualTabHeader,
        double reducePaddingRegularTabHeader,
        double maxContextualTabHeaderWidth,
        double maxRegularTabHeaderWidth)
    {
        var desiredSize = default(Size);
        var children = InternalChildren;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                continue;
            }

            if (child is RibbonTabHeader ribbonTabHeader)
            {
                var isContextualTab = ribbonTabHeader.IsContextualTab;
                var reduce = isContextualTab ? reducePaddingContextualTabHeader : reducePaddingRegularTabHeader;
                var leftPadding = Math.Max(0, ribbonTabHeader.DefaultPadding.Left - reduce);
                var rightPadding = Math.Max(0, ribbonTabHeader.DefaultPadding.Right - reduce);
                ribbonTabHeader.Padding = new(leftPadding, ribbonTabHeader.DefaultPadding.Top, rightPadding, ribbonTabHeader.DefaultPadding.Bottom);
                ribbonTabHeader.Measure(new(isContextualTab ? maxContextualTabHeaderWidth : maxRegularTabHeaderWidth, constraint.Height));
            }
            else
            {
                child.Measure(new(maxRegularTabHeaderWidth, constraint.Height));
            }

            desiredSize = new(desiredSize.Width + child.DesiredSize.Width, Math.Max(desiredSize.Height, child.DesiredSize.Height));
        }

        return desiredSize;
    }

    /// <summary>
    /// Computes the width the headers are clipped to: the widest header, less the width to clip, where headers narrower than that give their
    /// room to the others.
    /// </summary>
    /// <param name="clipWidth">How much has to be removed from the headers.</param>
    /// <param name="forContextualTabs">Whether the contextual headers are measured, otherwise the regular ones.</param>
    /// <returns>The width, not less than the least width; the largest number when nothing is clipped.</returns>
    private double CalculateMaxTabHeaderWidth(double clipWidth, bool forContextualTabs)
    {
        // If clipping is not necessary, there is no limit.
        if (DoubleUtil.LessThanOrClose(clipWidth, 0))
        {
            return double.MaxValue;
        }

        // Sort the sizes of the elements without the padding.
        List<double> elementSizes = [];
        foreach (UIElement element in InternalChildren)
        {
            if (!element.IsVisible)
            {
                continue;
            }

            var elementSize = element.DesiredSize.Width;
            if (element is RibbonTabHeader tabHeader)
            {
                if (tabHeader.IsContextualTab != forContextualTabs)
                {
                    continue;
                }

                elementSize -= HorizontalPadding(tabHeader.Padding);
            }

            elementSizes.Add(elementSize);
        }

        var sizeCount = elementSizes.Count;
        if (sizeCount == 0)
        {
            return TabHeaderMinWidth;
        }

        elementSizes.Sort();

        // Clip the widest element, and while an element is wider than the result, include it and compute the new average.
        var maxTabHeaderWidth = elementSizes[sizeCount - 1] - clipWidth;
        for (var i = 1; i < sizeCount; i++)
        {
            var currentWidth = elementSizes[sizeCount - 1 - i];
            if (DoubleUtil.GreaterThanOrClose(maxTabHeaderWidth, currentWidth))
            {
                break;
            }

            maxTabHeaderWidth = ((maxTabHeaderWidth * i) + currentWidth) / (i + 1);
        }

        return Math.Max(TabHeaderMinWidth, maxTabHeaderWidth);
    }

    /// <summary>Computes the extra padding a contextual header can get, which is shared by the groups that want more.</summary>
    /// <param name="spaceAvailable">The width left over.</param>
    /// <returns>The padding.</returns>
    private double CalculateMaxPadding(double spaceAvailable)
    {
        // Sort the paddings the groups want.
        List<double> desiredPaddings = [];
        var totalDesiredPadding = 0.0;
        foreach (UIElement element in InternalChildren)
        {
            if (element.IsVisible
                && element is RibbonTabHeader { IsContextualTab: true } tabHeader
                && tabHeader.ContextualTabGroup is { } tabGroup
                && DoubleUtil.GreaterThan(tabGroup.DesiredExtraPaddingPerTab, 0.0))
            {
                // The group needs this much more width to reach its ideal size.
                desiredPaddings.Add(tabGroup.DesiredExtraPaddingPerTab);
                totalDesiredPadding += tabGroup.DesiredExtraPaddingPerTab;
            }
        }

        var sizeCount = desiredPaddings.Count;
        if (sizeCount == 0)
        {
            return 0.0;
        }

        desiredPaddings.Sort();
        var delta = totalDesiredPadding - spaceAvailable;
        if (DoubleUtil.LessThanOrClose(delta, 0.0))
        {
            return desiredPaddings[sizeCount - 1];
        }

        // Clip the header that wants the most.
        var maxDesiredPadding = desiredPaddings[sizeCount - 1] - delta;
        for (var i = 1; i < sizeCount; i++)
        {
            var currentDesiredPadding = desiredPaddings[sizeCount - 1 - i];
            if (DoubleUtil.GreaterThanOrClose(maxDesiredPadding, currentDesiredPadding))
            {
                break;
            }

            maxDesiredPadding = ((maxDesiredPadding * i) + currentDesiredPadding) / (i + 1);
        }

        return maxDesiredPadding;
    }

    /// <summary>
    /// Adds up the width of the headers of each contextual tab group, and how much padding per header the group still wants to reach its
    /// ideal width. It is called whenever the headers are measured.
    /// </summary>
    /// <param name="atDefaultPadding">Whether the headers count with their default padding, as before they get the padding of the layout.</param>
    private void NotifyDesiredWidthChanged(bool atDefaultPadding)
    {
        if (Ribbon?.ContextualTabGroupItemsControl?.InternalItemsHost is { } groupsHost)
        {
            foreach (var child in groupsHost.Children)
            {
                if (child is not RibbonContextualTabGroup tabGroup)
                {
                    continue;
                }

                tabGroup.TabsDesiredWidth = 0.0;
                tabGroup.DesiredExtraPaddingPerTab = 0.0;
            }
        }

        foreach (UIElement element in InternalChildren)
        {
            if (element is not RibbonTabHeader { IsVisible: true, IsContextualTab: true } tabHeader || tabHeader.ContextualTabGroup is not { } tabGroup)
            {
                continue;
            }

            var previousTabCount = 0.0;
            if (!DoubleUtil.AreClose(tabGroup.DesiredExtraPaddingPerTab, 0.0))
            {
                previousTabCount = (tabGroup.IdealDesiredWidth - tabGroup.TabsDesiredWidth) / tabGroup.DesiredExtraPaddingPerTab;
            }

            tabGroup.TabsDesiredWidth += GetWidth(tabHeader, atDefaultPadding);

            // Compute the new average.
            tabGroup.DesiredExtraPaddingPerTab = (tabGroup.IdealDesiredWidth - tabGroup.TabsDesiredWidth) / (previousTabCount + 1);
        }
    }

    /// <summary>Makes the headers show their content as a tooltip when they are clipped.</summary>
    /// <param name="showRegularTabHeaderToolTips">Whether the regular headers are clipped.</param>
    /// <param name="showContextualTabHeaderToolTips">Whether the contextual headers are clipped.</param>
    private void UpdateToolTips(bool showRegularTabHeaderToolTips, bool showContextualTabHeaderToolTips)
    {
        var children = InternalChildren;
        for (var i = 0; i < children.Count; i++)
        {
            if (children[i] is RibbonTabHeader tabHeader)
            {
                tabHeader.ShowLabelToolTip = tabHeader.IsContextualTab ? showContextualTabHeaderToolTips : showRegularTabHeaderToolTips;
            }
        }
    }

    /// <summary>Arranges the regular headers and collects the headers of the contextual tabs by the header of their group.</summary>
    /// <param name="arrangeSize">The space the panel has.</param>
    /// <param name="ribbon">The ribbon; null when the headers are not in a ribbon.</param>
    /// <param name="contextualTabHeaders">The headers of the contextual tabs, which this fills.</param>
    /// <param name="displayIndex">The position on screen of the next header.</param>
    /// <param name="childX">The position of the next header.</param>
    private void ArrangeRegularTabHeaders(
        Size arrangeSize,
        Ribbon ribbon,
        Dictionary<object, List<RibbonTabHeaderAndIndex>> contextualTabHeaders,
        ref int displayIndex,
        ref double childX)
    {
        var children = InternalChildren;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                continue;
            }

            if (child is RibbonTabHeader { RibbonTab: { IsContextualTab: true } tab } tabHeader)
            {
                var contextualTabGroupHeader = tab.ContextualTabGroupHeader;
                var list = CollectionsMarshal.GetValueRefOrAddDefault(contextualTabHeaders, contextualTabGroupHeader, out _) ??= [];
                list.Add(new(tabHeader, i));
                continue;
            }

            ArrangeChild(child, arrangeSize, ref childX);
            if (ribbon is null)
            {
                continue;
            }

            ribbon.TabDisplayIndexToIndexMap[displayIndex] = i;
            ribbon.TabIndexToDisplayIndexMap[i] = displayIndex;
            displayIndex++;
        }
    }

    /// <summary>Arranges the headers of the contextual tabs in the order of the headers of their groups.</summary>
    /// <param name="arrangeSize">The space the panel has.</param>
    /// <param name="ribbon">The ribbon; null when the headers are not in a ribbon.</param>
    /// <param name="contextualTabHeaders">The headers of the contextual tabs by the header of their group.</param>
    /// <param name="displayIndex">The position on screen of the next header.</param>
    /// <param name="childX">The position of the next header.</param>
    private void ArrangeContextualTabHeaders(
        Size arrangeSize,
        Ribbon ribbon,
        Dictionary<object, List<RibbonTabHeaderAndIndex>> contextualTabHeaders,
        ref int displayIndex,
        ref double childX)
    {
        if (ribbon?.ContextualTabGroupItemsControl is not { } groupHeaderItemsControl)
        {
            return;
        }

        var groupsPanel = groupHeaderItemsControl.InternalItemsHost as RibbonContextualTabGroupsPanel;
        if (groupHeaderItemsControl.ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            // Tell the panel of the contextual tab groups that this panel is waiting for its measure.
            groupsPanel?.WaitingForMeasure = true;
            return;
        }

        for (var i = 0; i < groupHeaderItemsControl.Items.Count; i++)
        {
            if (groupHeaderItemsControl.ItemContainerGenerator.ContainerFromIndex(i) is not RibbonContextualTabGroup { Header: { } contextualTabGroupHeader }
                || !contextualTabHeaders.TryGetValue(contextualTabGroupHeader, out var headers))
            {
                continue;
            }

            foreach (var headerAndIndex in headers)
            {
                ArrangeChild(headerAndIndex.RibbonTabHeader, arrangeSize, ref childX);
                ribbon.TabDisplayIndexToIndexMap[displayIndex] = headerAndIndex.Index;
                ribbon.TabIndexToDisplayIndexMap[headerAndIndex.Index] = displayIndex;
                displayIndex++;
            }

            _ = contextualTabHeaders.Remove(contextualTabGroupHeader);
        }

        groupsPanel?.WaitingForMeasure = false;
    }

    /// <summary>Arranges a header at the bottom of the panel, scrolled by the offset.</summary>
    /// <param name="child">The header.</param>
    /// <param name="arrangeSize">The space the panel has.</param>
    /// <param name="childX">The position of the header, which moves to the position of the next one.</param>
    private void ArrangeChild(UIElement child, Size arrangeSize, ref double childX)
    {
        child.InvalidateVisual();
        child.Arrange(new(childX - HorizontalOffset, arrangeSize.Height - child.DesiredSize.Height, child.DesiredSize.Width, child.DesiredSize.Height));
        childX += child.DesiredSize.Width;
    }

    /// <summary>A header with the position of its child in the panel.</summary>
    /// <param name="RibbonTabHeader">The header.</param>
    /// <param name="Index">The position of the header among the children.</param>
    private readonly record struct RibbonTabHeaderAndIndex(RibbonTabHeader RibbonTabHeader, int Index);

    /// <summary>The sizes and counts of the first measure.</summary>
    private sealed class InitialMeasureResult
    {
        /// <summary>Gets or sets the size all the visible children need.</summary>
        public Size DesiredSize { get; set; }

        /// <summary>Gets or sets the padding of all the visible headers.</summary>
        public double TotalDefaultPaddingAllTabHeaders { get; set; }

        /// <summary>Gets or sets the padding of the visible regular headers.</summary>
        public double TotalDefaultPaddingRegularTabHeaders { get; set; }

        /// <summary>Gets or sets the width of the visible regular headers.</summary>
        public double TotalDesiredWidthRegularTabHeaders { get; set; }

        /// <summary>Gets or sets the number of visible regular headers.</summary>
        public int CountRegularTabs { get; set; }

        /// <summary>Gets or sets the number of visible headers.</summary>
        public int CountVisibleTabs { get; set; }
    }
}

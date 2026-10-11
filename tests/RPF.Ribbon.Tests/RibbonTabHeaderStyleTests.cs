// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests that the style of a tab header in a shown ribbon follows <see cref="RibbonTab.HeaderStyle"/> and <see cref="WpfRibbon.TabHeaderStyle"/>.</summary>
[NotInParallel]
public sealed class RibbonTabHeaderStyleTests
{
    /// <summary>The header of the tab.</summary>
    private const string Home = "Home";

    /// <summary>Verifies the style of the header follows the style of the ribbon, then the style of the tab, and goes back when they are cleared.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HeaderStyleFollowsTheTabAndTheRibbon() => OnFreshThread(static async () =>
    {
        var tab = new RibbonTab { Header = Home };
        using var scene = RibbonScene.Create(tab);
        var header = HeaderOf(scene.Ribbon);
        var ribbonStyle = CreateStyle(Brushes.Red);
        var changedRibbonStyle = CreateStyle(Brushes.Green);
        var tabStyle = CreateStyle(Brushes.Blue);

        scene.Window.UpdateLayout();
        var initial = header.Style;
        scene.Ribbon.TabHeaderStyle = ribbonStyle;
        scene.Window.UpdateLayout();
        var fromRibbon = (header.Style, header.Background);
        tab.HeaderStyle = tabStyle;
        scene.Window.UpdateLayout();
        var fromTab = (header.Style, header.Background);
        scene.Ribbon.TabHeaderStyle = changedRibbonStyle;
        scene.Window.UpdateLayout();
        var tabKept = header.Style;
        tab.ClearValue(RibbonTab.HeaderStyleProperty);
        scene.Window.UpdateLayout();
        var changed = (header.Style, header.Background);
        scene.Ribbon.ClearValue(WpfRibbon.TabHeaderStyleProperty);
        scene.Window.UpdateLayout();
        var cleared = (header.Style, header.Background);

        await Assert.That(initial).IsNull();
        await Assert.That(fromRibbon.Style).IsSameReferenceAs(ribbonStyle);
        await Assert.That(fromRibbon.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(fromTab.Style).IsSameReferenceAs(tabStyle);
        await Assert.That(fromTab.Background).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(tabKept).IsSameReferenceAs(tabStyle);
        await Assert.That(changed.Style).IsSameReferenceAs(changedRibbonStyle);
        await Assert.That(changed.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(cleared.Style).IsNull();
        await Assert.That(ReferenceEquals(cleared.Background, Brushes.Green)).IsFalse();
    });

    /// <summary>Creates a style of tab headers that sets the background.</summary>
    /// <param name="background">The background.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(Brush background)
    {
        var style = new Style(typeof(RibbonTabHeader));
        style.Setters.Add(new Setter(Control.BackgroundProperty, background));
        return style;
    }

    /// <summary>Gets the header of the first tab of a ribbon.</summary>
    /// <param name="ribbon">The ribbon.</param>
    /// <returns>The header.</returns>
    private static RibbonTabHeader HeaderOf(WpfRibbon ribbon) =>
        (RibbonTabHeader)GetInternal<RibbonTabHeaderItemsControl>(ribbon, nameof(RibbonTabHeaderItemsControl)).ItemContainerGenerator.ContainerFromIndex(0)!;
}

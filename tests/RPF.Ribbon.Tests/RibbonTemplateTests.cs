// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the triggers of the default template of the ribbon: the states of collapsing, minimizing, the toolbar and the window.</summary>
[NotInParallel]
public sealed class RibbonTemplateTests
{
    /// <summary>The name of the border that draws the background of the ribbon.</summary>
    private const string BackgroundName = "BackgroundBorder";

    /// <summary>The name of the border that draws the background of the title bar.</summary>
    private const string TitleBarName = "titleBarBackground";

    /// <summary>The name of the part that keeps the title away from the icon of the window.</summary>
    private const string IconPaddingName = "windowIconPadding";

    /// <summary>The name of the line left of the toolbar in the title bar.</summary>
    private const string LeftBorderName = "QatTopHostLeftBorder";

    /// <summary>The name of the line right of the toolbar in the title bar.</summary>
    private const string RightBorderName = "QatTopHostRightBorder";

    /// <summary>The name of the part that hosts the toolbar in the title bar.</summary>
    private const string QatTopHostName = "QatTopHost";

    /// <summary>The name of the part that hosts the toolbar below the ribbon.</summary>
    private const string QatBottomHostName = "QatBottomHost";

    /// <summary>The name of the part that shows the title.</summary>
    private const string TitleHostName = "PART_TitleHost";

    /// <summary>The name of the popup that shows the groups of a minimized ribbon.</summary>
    private const string PopupName = "PART_ITEMSPRESENTERPOPUP";

    /// <summary>The name of the element that draws the shadow of the popup.</summary>
    private const string ShadowName = "Shdw";

    /// <summary>The number of rows of the template.</summary>
    private const int Rows = 4;

    /// <summary>The smallest width of the title.</summary>
    private const double TitleMinWidth = 75;

    /// <summary>The margin of the toolbar above the ribbon in Aero.</summary>
    private static readonly Thickness AeroMargin = new(0, -3, 0, 0);

    /// <summary>The margin of the line left of the toolbar in Aero.</summary>
    private static readonly Thickness AeroLeftMargin = new(3, 3, 0, 5);

    /// <summary>The margin of the line right of the toolbar in Aero.</summary>
    private static readonly Thickness AeroRightMargin = new(0, 3, 1, 5);

    /// <summary>The margin of the line left of the toolbar outside Aero.</summary>
    private static readonly Thickness LeftMargin = new(8, 2, 0, 2);

    /// <summary>The thickness of the line below the ribbon.</summary>
    private static readonly Thickness BottomLine = new(0, 0, 0, 1);

    /// <summary>The thickness of the line above the toolbar below the ribbon.</summary>
    private static readonly Thickness TopLine = new(0, 1, 0, 0);

    /// <summary>The color of the lines beside the toolbar in Aero.</summary>
    private static readonly Color AeroFill = Color.FromArgb(0x81, 0x44, 0x44, 0x44);

    /// <summary>The color of the shadow of the popup.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>Verifies a ribbon that is not in a ribbon window draws its own title bar, and gives the toolbar the margins of Aero.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ARibbonThatIsNotHostedDrawsTheTitleBar() => OnFreshThread(static async () =>
    {
        var ribbon = Prepare(new WpfRibbon());
        var background = Find<Border>(ribbon, BackgroundName);
        var placement = (Grid.GetRow(background), Grid.GetRowSpan(background));
        var bar = (Find<Border>(ribbon, TitleBarName).Visibility, Find<ContentControl>(ribbon, IconPaddingName).Visibility, Find<Border>(ribbon, LeftBorderName).Visibility);
        var left = Find<Border>(ribbon, LeftBorderName);
        var aeroFill = ((SolidColorBrush?)left.Background)?.Color;
        var aero = (Find<Grid>(ribbon, QatTopHostName).Margin, Find<Border>(ribbon, RightBorderName).Margin, left.Margin);

        await Assert.That(placement).IsEqualTo((0, Rows));
        await Assert.That(bar).IsEqualTo((Visibility.Visible, Visibility.Collapsed, Visibility.Collapsed));
        await Assert.That(aero.Item1).IsEqualTo(AeroMargin);
        await Assert.That(aero.Item2).IsEqualTo(AeroRightMargin);
        await Assert.That(aero.Item3).IsEqualTo(AeroLeftMargin);
        await Assert.That(aeroFill).IsEqualTo(AeroFill);
        await Assert.That(LeftMargin).IsNotEqualTo(aero.Item3);
    });

    /// <summary>Verifies a collapsed ribbon hides its parts but its title, and hides itself while it is not in a ribbon window.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ACollapsedRibbonHidesItsParts() => OnFreshThread(static async () =>
    {
        var ribbon = Prepare(new WpfRibbon());
        var names = new[]
        {
            "applicationMenu", QatBottomHostName, QatTopHostName, "mainItemsPresenterHost", "TabHeaderItemsControl", "PART_HelpPane", "PART_ContextualTabGroupItemsControl",
        };
        var title = Find<ContentPresenter>(ribbon, TitleHostName);
        var before = (title.MinWidth, ribbon.Visibility);
        ribbon.IsCollapsed = true;
        var hiddenCount = 0;
        foreach (var name in names)
        {
            if (Find<FrameworkElement>(ribbon, name).Visibility == Visibility.Collapsed)
            {
                hiddenCount++;
            }
        }

        var collapsed = (title.MinWidth, ribbon.Visibility);
        ribbon.IsCollapsed = false;
        var restored = (title.MinWidth, ribbon.Visibility);

        await Assert.That(before).IsEqualTo((TitleMinWidth, Visibility.Visible));
        await Assert.That(hiddenCount).IsEqualTo(names.Length);
        await Assert.That(collapsed).IsEqualTo((0.0, Visibility.Collapsed));
        await Assert.That(restored).IsEqualTo(before);
    });

    /// <summary>Verifies the window icon visibility of the ribbon hides the space of the icon and the line left of the toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheIconVisibilityHidesTheIconSpace() => OnFreshThread(static async () =>
    {
        var ribbon = Prepare(new WpfRibbon { WindowIconVisibility = Visibility.Collapsed });
        var hidden = (Find<ContentControl>(ribbon, IconPaddingName).Visibility, Find<Border>(ribbon, LeftBorderName).Visibility);

        await Assert.That(hidden).IsEqualTo((Visibility.Collapsed, Visibility.Collapsed));
    });

    /// <summary>Verifies the lines of a minimized ribbon and of a toolbar below it: the background is lined below, and the toolbar is lined above.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheLinesFollowTheStateOfTheRibbon() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = "Home" });
        var ribbon = scene.Ribbon;
        var background = Find<Border>(ribbon, BackgroundName);
        var bottom = Find<Border>(ribbon, QatBottomHostName);
        var plain = (background.BorderThickness, bottom.BorderThickness);
        ribbon.ShowQuickAccessToolBarOnTop = false;
        var below = (background.BorderThickness, bottom.BorderThickness);
        ribbon.IsMinimized = true;
        scene.Layout();
        var minimizedBelow = (background.BorderThickness, bottom.BorderThickness);
        ribbon.ShowQuickAccessToolBarOnTop = true;
        scene.Layout();
        var minimizedAbove = (background.BorderThickness, bottom.BorderThickness);
        ribbon.IsDropDownOpen = true;
        scene.Layout();
        var open = background.BorderThickness;

        await Assert.That(plain).IsEqualTo((default(Thickness), default(Thickness)));
        await Assert.That(below).IsEqualTo((BottomLine, default(Thickness)));
        await Assert.That(minimizedBelow).IsEqualTo((BottomLine, TopLine));
        await Assert.That(minimizedAbove).IsEqualTo((BottomLine, default(Thickness)));
        await Assert.That(open).IsEqualTo(default(Thickness));
    });

    /// <summary>Verifies the shadow of the popup of a minimized ribbon is drawn while the popup has a drop shadow.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheShadowFollowsThePopup() => OnFreshThread(static async () =>
    {
        var ribbon = Prepare(new WpfRibbon());
        var popup = Find<Popup>(ribbon, PopupName);
        var shadow = Find<FrameworkElement>(ribbon, ShadowName);
        var color = (Color)shadow.GetValue(Microsoft.Windows.Themes.SystemDropShadowChrome.ColorProperty);
        var expected = popup.HasDropShadow ? ShadowColor : Colors.Transparent;

        await Assert.That(color).IsEqualTo(expected);
        await Assert.That(popup.AllowsTransparency).IsTrue();
    });
}

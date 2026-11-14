// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using Microsoft.Windows.Themes;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the tooltip of the ribbon controls.</summary>
public sealed class RibbonToolTipTests
{
    /// <summary>The title of the tooltip.</summary>
    private const string Title = "Paste";

    /// <summary>The description of the tooltip.</summary>
    private const string Description = "Paste the contents of the clipboard.";

    /// <summary>The title of the footer.</summary>
    private const string FooterTitle = "Press F1 for more help.";

    /// <summary>The width of a tooltip with an image.</summary>
    private const double WidthWithImage = 318;

    /// <summary>The width of a tooltip without an image.</summary>
    private const double WidthWithoutImage = 210;

    /// <summary>The smallest height of a tooltip that has more than a title.</summary>
    private const double SmallestHeight = 50;

    /// <summary>The padding below the content of the tooltip.</summary>
    private const double BottomPadding = 4;

    /// <summary>The number of columns of the header.</summary>
    private const int HeaderColumns = 2;

    /// <summary>The number of placements the tooltip offers: the preferred one and the fallback.</summary>
    private const int PlacementCount = 2;

    /// <summary>The side of the area the tree of the placement target is laid out in.</summary>
    private const double Available = 300;

    /// <summary>The width of the popup in the placement tests.</summary>
    private const double PopupWidth = 200;

    /// <summary>The height of the popup in the placement tests.</summary>
    private const double PopupHeight = 80;

    /// <summary>The height of the placement target in the placement tests.</summary>
    private const double TargetHeight = 22;

    /// <summary>Verifies the header and the footer exist while any of their three parts has content.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HeaderAndFooterFollowTheirContent()
    {
        var toolTip = new RibbonToolTip();
        var empty = toolTip.HasHeader || toolTip.HasFooter;

        toolTip.Title = Title;
        var titled = toolTip.HasHeader;
        toolTip.Title = null;
        toolTip.ImageSource = new DrawingImage();
        var pictured = toolTip.HasHeader;
        toolTip.FooterDescription = Description;
        var withFooter = toolTip.HasFooter;
        toolTip.FooterDescription = string.Empty;

        await Assert.That(empty).IsFalse();
        await Assert.That(titled).IsTrue();
        await Assert.That(pictured).IsTrue();
        await Assert.That(withFooter).IsTrue();
        await Assert.That(toolTip.HasFooter).IsFalse();
    }

    /// <summary>Verifies the default style: the status font and the colors of the system, the size and the placement of WPF's theme.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var toolTip = Create(new() { Title = Title, Description = Description, ImageSource = new DrawingImage() });

        await Assert.That(toolTip.Width).IsEqualTo(WidthWithImage);
        await Assert.That(toolTip.Placement).IsEqualTo(PlacementMode.Mouse);
        await Assert.That(toolTip.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(toolTip.Padding.Bottom).IsEqualTo(BottomPadding);
        await Assert.That(toolTip.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(toolTip.FontSize).IsEqualTo(SystemFonts.StatusFontSize);
        await Assert.That(toolTip.FontFamily).IsSameReferenceAs(SystemFonts.StatusFontFamily);
        await Assert.That(toolTip.Foreground).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(toolTip.HasDropShadow).IsEqualTo(SystemParameters.DropShadow);
        await Assert.That(VisualTreeHelper.GetChild(toolTip, 0)).IsTypeOf<SystemDropShadowChrome>();
    }

    /// <summary>Verifies the template shows the parts that have content: the header, the image, the footer and its description.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateShowsThePartsThatHaveContent()
    {
        var toolTip = Create(new() { Title = Title, Description = Description });
        var image = Find<Image>(toolTip, nameof(Image));
        var description = Find<TextBlock>(toolTip, nameof(Description));
        var footer = Find<Grid>(toolTip, "Footer");
        var separator = Find<RibbonSeparator>(toolTip, nameof(Separator));
        var footerDescription = Find<TextBlock>(toolTip, "FooterDescription");
        var withoutImage = (toolTip.Width, image.Visibility, Grid.GetColumn(description), Grid.GetColumnSpan(description));
        var withoutFooter = (footer.Visibility, separator.Visibility);

        toolTip.ImageSource = new DrawingImage();
        toolTip.FooterTitle = FooterTitle;

        await Assert.That(withoutImage).IsEqualTo((WidthWithoutImage, Visibility.Collapsed, 0, HeaderColumns));
        await Assert.That(withoutFooter).IsEqualTo((Visibility.Collapsed, Visibility.Collapsed));
        await Assert.That(description.Text).IsEqualTo(Description);
        await Assert.That(toolTip.Width).IsEqualTo(WidthWithImage);
        await Assert.That(image.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(Grid.GetColumn(description)).IsEqualTo(1);
        await Assert.That(footer.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(separator.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(footerDescription.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(Find<TextBlock>(toolTip, nameof(FooterTitle)).Text).IsEqualTo(FooterTitle);
    }

    /// <summary>Verifies a tooltip that only has a title is as small as its title, in the normal weight.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TitleAloneMakesASmallToolTip()
    {
        var toolTip = Create(new() { Title = Title });
        var title = Find<TextBlock>(toolTip, nameof(Title));
        var border = Find<Border>(toolTip, nameof(Border));
        var small = (double.IsNaN(toolTip.Width), border.MinHeight, title.FontWeight, Find<TextBlock>(toolTip, nameof(Description)).Visibility);

        toolTip.Description = Description;

        await Assert.That(small).IsEqualTo((true, 0.0, FontWeights.Normal, Visibility.Collapsed));
        await Assert.That(title.Text).IsEqualTo(Title);
        await Assert.That(toolTip.Width).IsEqualTo(WidthWithoutImage);
        await Assert.That(border.MinHeight).IsEqualTo(SmallestHeight);
        await Assert.That(title.FontWeight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>Verifies the tooltip takes the ribbon of its placement target, and with it the colors of its default style.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RibbonComesFromThePlacementTarget()
    {
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { Background = Brushes.Red, BorderBrush = Brushes.Blue };
        var target = new Button();
        _ = typeof(RibbonControlService).GetMethod("SetRibbon", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [target, ribbon]);
        var toolTip = Create(new() { Title = Title });

        toolTip.PlacementTarget = target;
        var taken = toolTip.Ribbon;
        var background = toolTip.Background;
        toolTip.PlacementTarget = null;

        await Assert.That(taken).IsSameReferenceAs(ribbon);
        await Assert.That(background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(toolTip.Ribbon).IsNull();
    }

    /// <summary>Verifies the custom placement puts the tooltip below its target and falls back to the place above it, mirrored from right to left.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CustomPlacementIsBelowThenAboveTheTarget()
    {
        var toolTip = new RibbonToolTip { PlacementTarget = new Button() };
        var placements = toolTip.CustomPopupPlacementCallback!(new(PopupWidth, PopupHeight), new(PopupWidth, TargetHeight), default);
        toolTip.FlowDirection = FlowDirection.RightToLeft;
        var mirrored = toolTip.CustomPopupPlacementCallback!(new(PopupWidth, PopupHeight), new(PopupWidth, TargetHeight), default);

        await Assert.That(placements.Length).IsEqualTo(PlacementCount);
        await Assert.That((placements[0].Point.X, placements[0].Point.Y)).IsEqualTo((0, TargetHeight));
        await Assert.That((placements[1].Point.X, placements[1].Point.Y)).IsEqualTo((0, -PopupHeight));
        await Assert.That(placements[0].PrimaryAxis).IsEqualTo(PopupPrimaryAxis.Horizontal);
        await Assert.That((mirrored[0].Point.X, mirrored[0].Point.Y)).IsEqualTo((-PopupWidth, TargetHeight));
    }

    /// <summary>
    /// Verifies the tooltip of a control in a ribbon group is placed below what stands in for the ribbon, the root of the tree of the
    /// control, with a gap of one pixel, and above it as the fallback.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipOfAGroupedControlIsPlacedOutsideTheRibbon()
    {
        var target = new Button { Height = TargetHeight, VerticalAlignment = VerticalAlignment.Top };
        var root = new Grid();
        _ = root.Children.Add(target);
        root.Measure(new(Available, Available));
        root.Arrange(new(0, 0, Available, Available));
        var toolTip = Create(new() { Title = Title, PlacementTarget = target });
        typeof(RibbonToolTip).GetProperty(nameof(RibbonToolTip.IsPlacementTargetInRibbonGroup))!.SetValue(toolTip, true);

        var placements = toolTip.CustomPopupPlacementCallback!(new(PopupWidth, PopupHeight), new(Available, TargetHeight), default);

        await Assert.That(toolTip.Placement).IsEqualTo(PlacementMode.Custom);
        await Assert.That((placements[0].Point.X, placements[0].Point.Y)).IsEqualTo((0, Available + 1));
        await Assert.That((placements[1].Point.X, placements[1].Point.Y)).IsEqualTo((0, -PopupHeight - 1));
    }

    /// <summary>
    /// Verifies a tooltip that is asked to open finds out whether its target is inside a ribbon group, which switches it to the custom
    /// placement. The test has no shown window, so the popup itself does not open.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OpeningFindsTheRibbonGroupOfTheTarget()
    {
        var grouped = new Button();
        var group = new RibbonGroup();
        _ = group.Items.Add(grouped);
        group.Measure(new(Available, Available));
        group.Arrange(new(0, 0, Available, Available));
        var inGroup = Create(new() { Title = Title, PlacementTarget = grouped });
        var outside = Create(new() { Title = Title, PlacementTarget = new Button() });

        await Assert.That(() => inGroup.IsOpen = true).Throws<InvalidOperationException>();
        await Assert.That(() => outside.IsOpen = true).Throws<InvalidOperationException>();
        var found = (inGroup.IsPlacementTargetInRibbonGroup, inGroup.Placement);
        var notFound = (outside.IsPlacementTargetInRibbonGroup, outside.Placement);

        await Assert.That(found).IsEqualTo((true, PlacementMode.Custom));
        await Assert.That(notFound).IsEqualTo((false, PlacementMode.Mouse));
    }

    /// <summary>Verifies the automation peer is named after the title unless the tooltip has an automation name.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerIsNamedAfterTheTitle()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new RibbonToolTip { Title = Title })!;

        await Assert.That(peer).IsTypeOf<RibbonToolTipAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonToolTip));
        await Assert.That(peer.GetName()).IsEqualTo(Title);
    }

    /// <summary>Activates the default style of a tooltip and applies its template.</summary>
    /// <param name="toolTip">The tooltip to prepare.</param>
    /// <returns>The same tooltip, with its template applied.</returns>
    private static RibbonToolTip Create(RibbonToolTip toolTip)
    {
        toolTip.UpdateDefaultStyle();
        _ = toolTip.ApplyTemplate();
        return toolTip;
    }

    /// <summary>Finds a named element of the template of a tooltip.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="toolTip">The tooltip.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(RibbonToolTip toolTip, string name)
        where T : FrameworkElement => (T)toolTip.Template!.FindName(name, toolTip)!;
}

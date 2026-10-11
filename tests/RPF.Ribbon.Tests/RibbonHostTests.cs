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

/// <summary>Tests the ribbon in the window that hosts it: the title and icon of a ribbon window, and the title the ribbon shows.</summary>
[NotInParallel]
public sealed class RibbonHostTests
{
    /// <summary>The title of a ribbon window.</summary>
    private const string WindowTitle = "Document";

    /// <summary>The title of a ribbon.</summary>
    private const string RibbonTitle = "Ribbon";

    /// <summary>The name of the part that shows the title.</summary>
    private const string TitleHostName = "PART_TitleHost";

    /// <summary>The name of the image that shows the icon of a ribbon window.</summary>
    private const string IconName = "PART_Icon";

    /// <summary>The name of the part that keeps the title away from the icon of the window.</summary>
    private const string IconPaddingName = "windowIconPadding";

    /// <summary>The name of the border that draws the background of the title bar.</summary>
    private const string TitleBarName = "titleBarBackground";

        /// <summary>The width of the window.</summary>
    private const double WindowWidth = 800;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>Verifies a ribbon in a ribbon window is hosted in it and shows the title of the window, and is no longer hosted once it left the window.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ARibbonWindowGivesItsTitle() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon { Title = RibbonTitle };
        _ = ribbon.Items.Add(new RibbonTab { Header = "Home" });
        RibbonWindow window = new() { Title = WindowTitle, Content = ribbon, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        KeyTipScene.Pump();
        window.UpdateLayout();
        var hosted = (ribbon.IsHostedInRibbonWindow, ribbon.Title);
        window.Title = RibbonTitle;
        var renamed = ribbon.Title;
        window.Title = string.Empty;
        var emptied = ribbon.Title;
        window.Title = WindowTitle;
        window.Content = null;
        KeyTipScene.Pump();
        window.UpdateLayout();
        var released = (ribbon.IsHostedInRibbonWindow, ribbon.Title);
        window.Close();

        await Assert.That(hosted).IsEqualTo((true, WindowTitle));
        await Assert.That(renamed).IsEqualTo(RibbonTitle);
        await Assert.That(emptied).IsEqualTo(RibbonTitle);
        await Assert.That(released).IsEqualTo((false, RibbonTitle));
    });

    /// <summary>Verifies the icon visibility of the ribbon goes to the icon of the ribbon window, whenever it is set.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheIconVisibilityGoesToTheWindow() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon { WindowIconVisibility = Visibility.Hidden };
        RibbonWindow window = new() { Content = ribbon, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        KeyTipScene.Pump();
        window.UpdateLayout();
        var icon = Find<Image>(window, IconName);
        var initial = icon.Visibility;
        ribbon.WindowIconVisibility = Visibility.Collapsed;
        var collapsed = icon.Visibility;
        ribbon.WindowIconVisibility = Visibility.Visible;
        var shown = icon.Visibility;
        window.Close();

        await Assert.That(initial).IsEqualTo(Visibility.Hidden);
        await Assert.That(collapsed).IsEqualTo(Visibility.Collapsed);
        await Assert.That(shown).IsEqualTo(Visibility.Visible);
    });

    /// <summary>Verifies a ribbon in a window that is no ribbon window is not hosted in a ribbon window, keeps its title, and draws its own title bar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task APlainWindowIsNoRibbonWindow() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = "Home" });
        scene.Ribbon.Title = RibbonTitle;
        scene.Window.Title = WindowTitle;
        scene.Layout();
        var ribbon = scene.Ribbon;
        var bar = Find<Border>(ribbon, TitleBarName);
        var padding = Find<ContentControl>(ribbon, IconPaddingName);
        var state = (ribbon.IsHostedInRibbonWindow, ribbon.Title, bar.Visibility, padding.Visibility);

        await Assert.That(state).IsEqualTo((false, RibbonTitle, Visibility.Visible, Visibility.Collapsed));
    });

    /// <summary>Verifies a title that is text shows in a text block with an ellipsis, centered vertically as the theme draws it without glass.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ATextTitleShowsInATextBlock() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = "Home" });
        scene.Ribbon.Title = RibbonTitle;
        scene.Layout();
        var host = Find<ContentPresenter>(scene.Ribbon, TitleHostName);
        var text = (TextBlock)VisualTreeHelper.GetChild(host, 0);
        var shown = (text.Text, text.TextTrimming, text.Margin, text.VerticalAlignment);

        await Assert.That(shown).IsEqualTo((RibbonTitle, TextTrimming.CharacterEllipsis, default(Thickness), VerticalAlignment.Center));
    });

    /// <summary>Verifies the title is shown with the template of the title when the ribbon has one, and the font of the caption of a window otherwise.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheTitleTemplateReplacesTheText() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = "Home" });
        scene.Ribbon.Title = RibbonTitle;
        scene.Layout();
        var host = Find<ContentPresenter>(scene.Ribbon, TitleHostName);
        var captionSize = TextBlock.GetFontSize(host);
        scene.Ribbon.TitleTemplate = new DataTemplate { Factory = static _ => new Border { Name = "custom" } };
        scene.Layout();
        var child = VisualTreeHelper.GetChild(host, 0);

        await Assert.That(captionSize).IsEqualTo(SystemFonts.CaptionFontSize);
        await Assert.That(child).IsTypeOf<Border>();
        await Assert.That(host.HorizontalAlignment).IsEqualTo(scene.Ribbon.HorizontalContentAlignment);
        await Assert.That(host.MinWidth).IsGreaterThan(0);
    });
}

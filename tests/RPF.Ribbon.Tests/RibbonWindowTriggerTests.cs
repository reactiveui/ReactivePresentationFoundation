// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using static RPF.Ribbon.Tests.RibbonTabScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the triggers of the template of a ribbon that depend on the window that hosts it: the activation and the maximized state.</summary>
[NotInParallel]
public sealed class RibbonWindowTriggerTests
{
    /// <summary>The title of a ribbon.</summary>
    private const string RibbonTitle = "Ribbon";

    /// <summary>The name of the part that shows the title.</summary>
    private const string TitleHostName = "PART_TitleHost";

    /// <summary>The name of the part that holds the quick access toolbar in the title bar.</summary>
    private const string QatTopHostName = "QatTopHost";

    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 800;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The offset of the quick access toolbar that the Aero theme gives it, which is taken away while the window is maximized.</summary>
    private const double AeroOffset = -3;

    /// <summary>Verifies the title of a ribbon in an inactive ribbon window has the color of an inactive caption, and the title of a ribbon outside of a ribbon window does not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheTitleOfAnInactiveRibbonWindowHasTheInactiveCaptionColor() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon { Title = RibbonTitle };
        _ = ribbon.Items.Add(new RibbonTab { Header = "Home" });
        RibbonWindow window = new() { Content = ribbon, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        KeyTipScene.Pump();
        window.UpdateLayout();
        var hosted = TextElement.GetForeground(Find<ContentPresenter>(ribbon, TitleHostName));
        var isActive = window.IsActive;
        window.Close();

        using var scene = RibbonScene.Create(new RibbonTab { Header = "Home" });
        scene.Ribbon.Title = RibbonTitle;
        scene.Layout();
        var plain = TextElement.GetForeground(Find<ContentPresenter>(scene.Ribbon, TitleHostName));

        await Assert.That(isActive).IsFalse();
        await Assert.That(hosted).IsSameReferenceAs(SystemColors.InactiveCaptionTextBrush);
        await Assert.That(plain).IsNotSameReferenceAs(SystemColors.InactiveCaptionTextBrush);
    });

    /// <summary>Verifies the quick access toolbar of the title bar moves up in a normal ribbon window, and sits on the edge of a maximized one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AMaximizedRibbonWindowRemovesTheMarginOfTheToolBar() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon { Title = RibbonTitle };
        _ = ribbon.Items.Add(new RibbonTab { Header = "Home" });
        RibbonWindow window = new() { Content = ribbon, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        KeyTipScene.Pump();
        window.UpdateLayout();
        var host = Find<FrameworkElement>(ribbon, QatTopHostName);
        var normal = host.Margin.Top;
        window.WindowState = WindowState.Maximized;
        window.UpdateLayout();
        var maximized = host.Margin;
        window.WindowState = WindowState.Normal;
        window.UpdateLayout();
        var restored = host.Margin.Top;
        window.Close();

        await Assert.That(normal).IsEqualTo(AeroOffset);
        await Assert.That(maximized).IsEqualTo(default(Thickness));
        await Assert.That(restored).IsEqualTo(AeroOffset);
    });
}

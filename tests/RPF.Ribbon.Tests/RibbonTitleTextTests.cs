// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the text template of the title: its triggers are evaluated for the tree the template creates.</summary>
[NotInParallel]
public sealed class RibbonTitleTextTests
{
    /// <summary>The text of the title.</summary>
    private const string TitleText = "Document";

    /// <summary>The name of the part that shows the title.</summary>
    private const string TitleHostName = "PART_TitleHost";

    /// <summary>Verifies the text block of the title takes the margin and alignment of the trigger of the theme that applies while the desktop has no glass.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheTriggersOfTheTextTemplateApply() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = "Home" });
        scene.Ribbon.Title = TitleText;
        scene.Layout();
        var text = FindText(Find<FrameworkElement>(scene.Ribbon, TitleHostName));
        var glass = SystemParameters.IsGlassEnabled;

        await Assert.That(text).IsNotNull();
        await Assert.That(glass).IsFalse();
        await Assert.That(text!.Margin).IsEqualTo(default(Thickness));
        await Assert.That(text.VerticalAlignment).IsEqualTo(VerticalAlignment.Center);
    });

    /// <summary>Finds the text block that shows the title.</summary>
    /// <param name="element">The element to search below.</param>
    /// <returns>The text block, or null.</returns>
    private static TextBlock? FindText(DependencyObject element)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
        {
            var child = VisualTreeHelper.GetChild(element, index);
            if (child is TextBlock { Text: TitleText } text)
            {
                return text;
            }

            if (FindText(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}

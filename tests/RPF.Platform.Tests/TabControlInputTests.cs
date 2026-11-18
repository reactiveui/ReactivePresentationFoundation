// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Verifies native window pointer routing selects a tab through its default header host.</summary>
[NotInParallel]
public sealed class TabControlInputTests
{
    /// <summary>The name of the template part that presents the selected content.</summary>
    private const string SelectedContentHost = "PART_SelectedContentHost";

    /// <summary>Routes a pointer through nonfocusable header content to its interactive tab container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerThroughHeaderVisualSelectsTabAndTransfersContent()
    {
        const double HeaderWidth = 40;
        const double HeaderHeight = 20;
        const double WindowWidth = 200;
        const double WindowHeight = 100;
        const double PointerInset = 5;
        var firstContent = new Border();
        var secondContent = new Border();
        var first = new TabItem { Header = new Border { Width = HeaderWidth, Height = HeaderHeight }, Content = firstContent };
        var second = new TabItem { Header = new Border { Width = HeaderWidth, Height = HeaderHeight }, Content = secondContent };
        var tabs = new TabControl();
        _ = tabs.Items.Add(first);
        _ = tabs.Items.Add(second);
        var root = new Grid();
        _ = root.Children.Add(tabs);
        root.Measure(new(WindowWidth, WindowHeight));
        root.Arrange(new(0, 0, WindowWidth, WindowHeight));
        var input = new WindowInputDispatcher(root);
        var point = ((UIElement)second.Header).TranslatePoint(new(PointerInset, PointerInset), root);
        input.PointerPressed(point);
        input.PointerReleased(point);
        var focused = second.IsKeyboardFocused;
        input.Deactivate();
        await Assert.That(tabs.SelectedIndex).IsEqualTo(1);
        await Assert.That(tabs.SelectedContent).IsSameReferenceAs(secondContent);
        await Assert.That(first.IsSelected).IsFalse();
        await Assert.That(second.IsSelected).IsTrue();
        await Assert.That(focused).IsTrue();
        await Assert.That(firstContent.VisualParent).IsNull();
        await Assert.That(secondContent.VisualParent).IsSameReferenceAs(tabs.Template!.FindName(SelectedContentHost, tabs));
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Controls;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies pattern classes against the peers of real controls.</summary>
[NotInParallel]
public sealed class ControlPatternTests
{
    /// <summary>The size of the content that is larger than the window.</summary>
    private const double Large = 2000;

    /// <summary>A position on the screen.</summary>
    private const double Position = 120;

    /// <summary>A size.</summary>
    private const double Size = 333;

    /// <summary>The middle of the scroll range.</summary>
    private const double Middle = 50;

    /// <summary>The size of a view that shows all the content.</summary>
    private const double FullView = 100;

    /// <summary>Verifies the window and transform patterns of a window.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlsAWindowThroughItsPatterns()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            var pattern = (WindowPattern)window.GetCurrentPattern(WindowPattern.Pattern);
            var transform = (TransformPattern)window.GetCurrentPattern(TransformPattern.Pattern);
            var current = pattern.Current;
            var before = UiaFind.Join(current.CanMaximize, current.CanMinimize, current.IsModal, current.IsTopmost, current.WindowVisualState, current.WindowInteractionState);
            pattern.SetWindowVisualState(WindowVisualState.Maximized);
            var maximized = UiaFind.Join(scene.Window.WindowState, pattern.Current.WindowVisualState);
            pattern.SetWindowVisualState(WindowVisualState.Normal);
            transform.Move(Position, Position);
            transform.Resize(Size, Size);
            var info = transform.Current;
            var moved = UiaFind.Join(scene.Window.Left, scene.Window.Top, scene.Window.Width, scene.Window.Height, info.CanMove, info.CanResize, info.CanRotate);
            var rotateRefused = UiaFind.Throws<InvalidOperationException, TransformPattern>(static t => t.Rotate(1), transform);
            var idle = pattern.WaitForInputIdle(1);
            pattern.Close();
            return UiaFind.Join(before, maximized, moved, rotateRefused, idle, scene.Window.IsVisible);
        });

        await Assert.That(result).IsEqualTo("True|True|False|False|Normal|ReadyForUserInteraction|Maximized|Maximized|120|120|333|333|True|True|False|True|True|False");
    }

    /// <summary>Verifies the selection item, scroll item and item container patterns of a list box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectsAndFindsListItems()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var list = UiaFind.ById(scene, UiaFind.ListId);
            var beta = list.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Beta"));
            var gamma = list.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Gamma"));
            scene.ListBox.SelectionMode = SelectionMode.Extended;
            var item = (SelectionItemPattern)beta.GetCurrentPattern(SelectionItemPattern.Pattern);
            item.Select();
            var afterSelect = scene.ListBox.SelectedItem;
            ((SelectionItemPattern)gamma.GetCurrentPattern(SelectionItemPattern.Pattern)).AddToSelection();
            ((SelectionItemPattern)beta.GetCurrentPattern(SelectionItemPattern.Pattern)).RemoveFromSelection();
            ((ScrollItemPattern)gamma.GetCurrentPattern(ScrollItemPattern.Pattern)).ScrollIntoView();
            var container = (ItemContainerPattern)list.GetCurrentPattern(ItemContainerPattern.Pattern);
            var found = container.FindItemByProperty(null, AutomationElement.NameProperty, "Beta");
            return UiaFind.Join(afterSelect, item.Current.IsSelected, found?.Current.Name, scene.ListBox.SelectedItem);
        });

        await Assert.That(result).IsEqualTo("Beta|False|Beta|Gamma");
    }

    /// <summary>Verifies the expand collapse pattern of an expander.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExpandsAnExpander()
    {
        var result = await UiaScene.Run(static () =>
        {
            Expander expander = new() { Header = "More", Content = new Button { Content = "Inner" } };
            using UiaContentScene scene = new(expander);
            var element = AutomationElement.FromHandle(scene.Handle).FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.IsExpandCollapsePatternAvailableProperty, true));
            var pattern = (ExpandCollapsePattern)element.GetCurrentPattern(ExpandCollapsePattern.Pattern);
            var before = pattern.Current.ExpandCollapseState;
            pattern.Expand();
            var expanded = UiaFind.Join(expander.IsExpanded, pattern.Current.ExpandCollapseState);
            pattern.Collapse();
            return UiaFind.Join(before, expanded, expander.IsExpanded, pattern.Current.ExpandCollapseState);
        });

        await Assert.That(result).IsEqualTo("Collapsed|True|Expanded|False|Collapsed");
    }

    /// <summary>Verifies the scroll pattern of a scroll viewer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ScrollsAScrollViewer()
    {
        var result = await UiaScene.Run(static () =>
        {
            ScrollViewer viewer = new()
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = new Border { Width = Large, Height = Large },
            };
            using UiaContentScene scene = new(viewer);
            scene.Window.UpdateLayout();
            var element = AutomationElement.FromHandle(scene.Handle).FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ClassNameProperty, "ScrollViewer"));
            var pattern = (ScrollPattern)element.GetCurrentPattern(ScrollPattern.Pattern);
            var before = pattern.Current.VerticalScrollPercent;
            pattern.SetScrollPercent(ScrollPattern.NoScroll, Middle);
            pattern.ScrollHorizontal(ScrollAmount.LargeIncrement);
            pattern.ScrollVertical(ScrollAmount.SmallIncrement);
            pattern.Scroll(ScrollAmount.NoAmount, ScrollAmount.NoAmount);

            // As in WPF, the scroll viewer runs the scroll commands of the pattern after the next layout.
            scene.Window.UpdateLayout();
            var scrolled = viewer.VerticalOffset > 0 && viewer.HorizontalOffset > 0;
            return UiaFind.Join(pattern.Current.HorizontallyScrollable, pattern.Current.VerticallyScrollable, before, scrolled, pattern.Current.VerticalViewSize < FullView);
        });

        await Assert.That(result).IsEqualTo("True|True|0|True|True");
    }
}

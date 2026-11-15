// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel that hosts the controls of the quick access toolbar and moves the ones that do not fit to the overflow panel.</summary>
public sealed class RibbonQuickAccessToolBarPanelTests
{
    /// <summary>The width of a toolbar that holds all the controls of a test.</summary>
    private const double Wide = 400;

    /// <summary>The width of a toolbar that holds two buttons.</summary>
    private const double TwoButtons = 130;

    /// <summary>The width of a toolbar that holds three buttons.</summary>
    private const double ThreeButtons = 180;

    /// <summary>The number of buttons in a row of buttons.</summary>
    private const int Four = 4;

    /// <summary>The number of buttons that fit in a toolbar that holds two buttons.</summary>
    private const int Two = 2;

    /// <summary>The number of buttons of the tests that need three.</summary>
    private const int Three = 3;

    /// <summary>Verifies the controls are placed side by side, each as wide as it asks for and as high as the toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlsAreArrangedSideBySide()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(Two, Wide);
        var panel = RibbonQuickAccessToolBarScene.MainPanel(qat);
        var first = panel.Children[0];
        var second = panel.Children[1];
        var firstOffset = VisualTreeHelper.GetOffset(first);
        var secondOffset = VisualTreeHelper.GetOffset(second);

        await Assert.That(panel.DesiredSize.Width).IsEqualTo(RibbonQuickAccessToolBarScene.ButtonWidth * Two);
        await Assert.That(panel.DesiredSize.Height).IsEqualTo(RibbonQuickAccessToolBarScene.ButtonHeight);
        await Assert.That(firstOffset.X).IsEqualTo(0);
        await Assert.That(first.RenderSize.Width).IsEqualTo(RibbonQuickAccessToolBarScene.ButtonWidth);
        await Assert.That(secondOffset.X).IsEqualTo(RibbonQuickAccessToolBarScene.ButtonWidth);
        await Assert.That(second.RenderSize.Width).IsEqualTo(RibbonQuickAccessToolBarScene.ButtonWidth);
        await Assert.That(second.RenderSize.Height).IsEqualTo(panel.RenderSize.Height);
        await Assert.That(qat.HasOverflowItems).IsFalse();
    }

    /// <summary>Verifies the controls from the first one that does not fit on are moved to the overflow panel, in order, and are marked.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlsThatDoNotFitMoveToTheOverflowPanel()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(Three, TwoButtons);
        var panel = RibbonQuickAccessToolBarScene.MainPanel(qat);
        var overflow = RibbonQuickAccessToolBarScene.Find<RibbonQuickAccessToolBarOverflowPanel>(qat, RibbonQuickAccessToolBarScene.OverflowPanelName);
        var first = qat.ItemContainerGenerator.ContainerFromIndex(0)!;
        var third = qat.ItemContainerGenerator.ContainerFromIndex(Two)!;

        await Assert.That(qat.HasOverflowItems).IsTrue();
        await Assert.That(panel.Children.Count).IsEqualTo(Two);
        await Assert.That(overflow.Children.Count).IsEqualTo(1);
        await Assert.That(panel.Children[0]).IsSameReferenceAs(first);
        await Assert.That(overflow.Children[0]).IsSameReferenceAs(third);
        await Assert.That(RibbonQuickAccessToolBar.GetIsOverflowItem(first)).IsFalse();
        await Assert.That(RibbonQuickAccessToolBar.GetIsOverflowItem(third)).IsTrue();
        await Assert.That(panel.DesiredSize.Width).IsEqualTo(RibbonQuickAccessToolBarScene.ButtonWidth * Two);
    }

    /// <summary>Verifies the controls in the overflow panel come back when the toolbar gets wide enough, and the toolbar reports no overflow.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlsReturnWhenThereIsRoom()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(Three, TwoButtons);
        var panel = RibbonQuickAccessToolBarScene.MainPanel(qat);
        var overflow = RibbonQuickAccessToolBarScene.Find<RibbonQuickAccessToolBarOverflowPanel>(qat, RibbonQuickAccessToolBarScene.OverflowPanelName);
        var third = qat.ItemContainerGenerator.ContainerFromIndex(Two)!;
        var overflowing = qat.HasOverflowItems;

        RibbonQuickAccessToolBarScene.Layout(qat, ThreeButtons);

        await Assert.That(overflowing).IsTrue();
        await Assert.That(qat.HasOverflowItems).IsFalse();
        await Assert.That(panel.Children.Count).IsEqualTo(Three);
        await Assert.That(panel.Children[Two]).IsSameReferenceAs(third);
        await Assert.That(overflow.Children.Count).IsEqualTo(0);
        await Assert.That(RibbonQuickAccessToolBar.GetIsOverflowItem(third)).IsFalse();
    }

    /// <summary>Verifies a narrower toolbar sends controls to the overflow panel that were shown before.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlsMoveToTheOverflowPanelWhenTheToolBarShrinks()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(Four, Wide);
        var overflow = RibbonQuickAccessToolBarScene.Find<RibbonQuickAccessToolBarOverflowPanel>(qat, RibbonQuickAccessToolBarScene.OverflowPanelName);
        var wideOverflow = overflow.Children.Count;

        RibbonQuickAccessToolBarScene.Layout(qat, ThreeButtons);
        var third = qat.ItemContainerGenerator.ContainerFromIndex(Two)!;
        var fourth = qat.ItemContainerGenerator.ContainerFromIndex(Three)!;

        await Assert.That(wideOverflow).IsEqualTo(0);
        await Assert.That(RibbonQuickAccessToolBarScene.MainPanel(qat).Children.Count).IsEqualTo(Three);
        await Assert.That(overflow.Children.Count).IsEqualTo(1);
        await Assert.That(overflow.Children[0]).IsSameReferenceAs(fourth);
        await Assert.That(RibbonQuickAccessToolBar.GetIsOverflowItem(third)).IsFalse();
    }

    /// <summary>Verifies inserting, removing and clearing items while controls are in the overflow panel keeps every control in its place.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChangingTheItemsKeepsTheOrderAcrossBothPanels()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(Four, TwoButtons);
        var panel = RibbonQuickAccessToolBarScene.MainPanel(qat);
        var overflow = RibbonQuickAccessToolBarScene.Find<RibbonQuickAccessToolBarOverflowPanel>(qat, RibbonQuickAccessToolBarScene.OverflowPanelName);
        var inserted = RibbonQuickAccessToolBarScene.CreateButton();

        qat.Items.Insert(1, inserted);
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var insertedContainer = qat.ItemContainerGenerator.ContainerFromIndex(1)!;
        var afterInsert = (panel.Children.Count, overflow.Children.Count, ReferenceEquals(panel.Children[1], insertedContainer));
        var lastContainer = qat.ItemContainerGenerator.ContainerFromIndex(Four)!;
        var lastInOverflow = ReferenceEquals(overflow.Children[overflow.Children.Count - 1], lastContainer);

        qat.Items.RemoveAt(Four);
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var afterRemoveFromOverflow = (panel.Children.Count, overflow.Children.Count);

        qat.Items.RemoveAt(0);
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var afterRemoveFromMain = (panel.Children.Count, overflow.Children.Count, ReferenceEquals(panel.Children[0], insertedContainer));

        qat.Items.Clear();
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);

        await Assert.That(afterInsert).IsEqualTo((Two, Three, true));
        await Assert.That(lastInOverflow).IsTrue();
        await Assert.That(afterRemoveFromOverflow).IsEqualTo((Two, Two));
        await Assert.That(afterRemoveFromMain).IsEqualTo((Two, 1, true));
        await Assert.That(panel.Children.Count).IsEqualTo(0);
        await Assert.That(overflow.Children.Count).IsEqualTo(0);
        await Assert.That(qat.HasOverflowItems).IsFalse();
    }

    /// <summary>Verifies the controls follow the items of a source that moves and replaces them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlsFollowTheItemsOfASource()
    {
        var source = new ObservableCollection<object>();
        for (var i = 0; i < Four; i++)
        {
            source.Add(RibbonQuickAccessToolBarScene.CreateButton());
        }

        var qat = new RibbonQuickAccessToolBar { ItemsSource = source };
        _ = RibbonQuickAccessToolBarScene.Prepare(qat, TwoButtons);
        var panel = RibbonQuickAccessToolBarScene.MainPanel(qat);
        var overflow = RibbonQuickAccessToolBarScene.Find<RibbonQuickAccessToolBarOverflowPanel>(qat, RibbonQuickAccessToolBarScene.OverflowPanelName);
        var last = source[Three];

        source.Move(Three, 0);
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var moved = (panel.Children.Count, overflow.Children.Count, ReferenceEquals(((RibbonControl)panel.Children[0]).Content, last));

        var replacement = RibbonQuickAccessToolBarScene.CreateButton();
        source[0] = replacement;
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var replaced = (panel.Children.Count, overflow.Children.Count, ReferenceEquals(((RibbonControl)panel.Children[0]).Content, replacement));

        await Assert.That(moved).IsEqualTo((Two, Two, true));
        await Assert.That(replaced).IsEqualTo((Two, Two, true));
    }

    /// <summary>Verifies a change of the presentation of the items, which makes the items control reconcile its containers, works while controls are in the overflow panel.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChangingThePresentationKeepsControlsInTheOverflowPanel()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(Three, TwoButtons);
        var panel = RibbonQuickAccessToolBarScene.MainPanel(qat);
        var overflow = RibbonQuickAccessToolBarScene.Find<RibbonQuickAccessToolBarOverflowPanel>(qat, RibbonQuickAccessToolBarScene.OverflowPanelName);
        var third = qat.ItemContainerGenerator.ContainerFromIndex(Two)!;

        qat.ItemContainerStyle = new(typeof(RibbonControl));
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var styled = (panel.Children.Count, overflow.Children.Count, ReferenceEquals(overflow.Children[0], third));

        qat.ItemStringFormat = "{0}";
        qat.DisplayMemberPath = string.Empty;
        qat.AlternationCount = 1;
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);

        await Assert.That(styled).IsEqualTo((Two, 1, true));
        await Assert.That(panel.Children.Count).IsEqualTo(Two);
        await Assert.That(overflow.Children.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a toolbar whose template has no overflow panel keeps every control in the toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WithoutAnOverflowPanelEveryControlStays()
    {
        var qat = new RibbonQuickAccessToolBar { Template = CreatePresenterTemplate() };
        for (var i = 0; i < Three; i++)
        {
            _ = qat.Items.Add(RibbonQuickAccessToolBarScene.CreateButton());
        }

        _ = qat.ApplyTemplate();
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var panel = (RibbonQuickAccessToolBarPanel)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(qat, 0), 0);

        await Assert.That(panel.Children.Count).IsEqualTo(Three);
        await Assert.That(qat.HasOverflowItems).IsFalse();
    }

    /// <summary>Verifies applying another template takes the controls out of the overflow panel of the previous one, and they are shown again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReplacingTheTemplateBringsTheControlsBack()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(Three, TwoButtons);
        var oldOverflow = RibbonQuickAccessToolBarScene.Find<RibbonQuickAccessToolBarOverflowPanel>(qat, RibbonQuickAccessToolBarScene.OverflowPanelName);
        var overflowed = oldOverflow.Children.Count;

        qat.Template = CreatePresenterTemplate();
        _ = qat.ApplyTemplate();
        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var panel = (RibbonQuickAccessToolBarPanel)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(qat, 0), 0);

        await Assert.That(overflowed).IsEqualTo(1);
        await Assert.That(oldOverflow.Children.Count).IsEqualTo(0);
        await Assert.That(panel.Children.Count).IsEqualTo(Three);
    }

    /// <summary>Creates a template that shows the controls and has no overflow panel.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreatePresenterTemplate() => new(typeof(RibbonQuickAccessToolBar)) { Factory = static _ => new ItemsPresenter() };
}

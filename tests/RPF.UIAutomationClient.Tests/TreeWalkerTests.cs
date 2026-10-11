// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using Condition = System.Windows.Automation.Condition;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies the tree walkers over the views of the tree.</summary>
[NotInParallel]
public sealed class TreeWalkerTests
{
    /// <summary>The identifiers of the controls of the scene in the order of the panel.</summary>
    private const string PanelOrder = "okButton,rememberBox,list,edit,slider";

    /// <summary>Verifies the control view walker visits the siblings forward and backward.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WalksTheSiblingsInBothDirections()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var walker = TreeWalker.ControlViewWalker;
            var panel = walker.GetParent(UiaFind.ById(scene, UiaFind.ButtonId));
            List<string> forward = [];
            for (var child = walker.GetFirstChild(panel); child is not null; child = walker.GetNextSibling(child))
            {
                forward.Add(child.Current.AutomationId);
            }

            List<string> backward = [];
            for (var child = walker.GetLastChild(panel); child is not null; child = walker.GetPreviousSibling(child))
            {
                backward.Insert(0, child.Current.AutomationId);
            }

            return UiaFind.Join(string.Join(',', forward), string.Join(',', backward), walker.GetParent(panel) is not null);
        });

        await Assert.That(result).IsEqualTo($"{PanelOrder}|{PanelOrder}|True");
    }

    /// <summary>Verifies the raw view contains the control view, and the desktop is the parent of the windows in every view.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ComparesTheRawAndControlViews()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            var rawCount = CountDescendants(TreeWalker.RawViewWalker, window);
            var controlCount = CountDescendants(TreeWalker.ControlViewWalker, window);
            var searched = window.FindAll(TreeScope.Descendants, Condition.TrueCondition).Count;
            var first = TreeWalker.RawViewWalker.GetFirstChild(AutomationElement.RootElement);
            return UiaFind.Join(rawCount >= controlCount, controlCount > 0, rawCount == searched, first == window, TreeWalker.ControlViewWalker.GetParent(window) == AutomationElement.RootElement);
        });

        await Assert.That(result).IsEqualTo("True|True|True|True|True");
    }

    /// <summary>Verifies a walker with a custom condition skips elements that do not satisfy it (the next button is a page button of the slider) and normalizes to ancestors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WalksACustomView()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            TreeWalker walker = new(UiaFind.OfType(ControlType.Button));
            var window = UiaFind.WindowOf(scene);
            var button = UiaFind.ById(window, UiaFind.ButtonId);
            var box = UiaFind.ById(window, UiaFind.CheckBoxId);
            return UiaFind.Join(
                walker.GetFirstChild(window) == button,
                Equals(walker.GetNextSibling(button)?.Current.ControlType, ControlType.Button),
                walker.GetParent(button) is null,
                walker.Normalize(button) == button,
                walker.Normalize(box) is null,
                walker.Condition is PropertyCondition);
        });

        await Assert.That(result).IsEqualTo("True|True|True|True|True|True");
    }

    /// <summary>Verifies the walker validates its arguments.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ValidatesTheArguments()
    {
        await Assert.That(static () => new TreeWalker(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => TreeWalker.RawViewWalker.GetParent(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Counts the elements below an element in the view of a walker.</summary>
    /// <param name="walker">The walker.</param>
    /// <param name="element">The element.</param>
    /// <returns>The number of descendants.</returns>
    private static int CountDescendants(TreeWalker walker, AutomationElement element)
    {
        var count = 0;
        for (var child = walker.GetFirstChild(element); child is not null; child = walker.GetNextSibling(child))
        {
            count += 1 + CountDescendants(walker, child);
        }

        return count;
    }
}

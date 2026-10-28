// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Checks native dirty-state retention across detached explicit layout and reattachment.</summary>
[NotInParallel]
public sealed partial class UIElementDetachedLayoutTests
{
    /// <summary>The native root-update suspended-subtree trace.</summary>
    private const string RootUpdateTrace = """
root-update
ready=1/1:True/True:True/True:20
dirty=1/1:False/True:True/True:20
detached=1/1:False/True:True/True:20
after=1/1:False/True:True/True:20
returned=2/2:True/True:True/True:20
""";

    /// <summary>The native child-update suspended-subtree trace.</summary>
    private const string ChildUpdateTrace = """
child-update
ready=1/1:True/True:True/True:20
dirty=1/1:False/True:True/True:20
detached=1/1:False/True:True/True:20
after=1/1:False/True:True/True:20
returned=2/2:True/True:True/True:20
""";

    /// <summary>The native explicit suspended-subtree trace.</summary>
    private const string ExplicitTrace = """
explicit
ready=1/1:True/True:True/True:20
dirty=1/1:False/True:True/True:20
detached=1/1:False/True:True/True:20
after=1/1:False/True:False/True:20
returned=2/2:True/True:True/True:20
""";

    /// <summary>The native leaf-explicit suspended-subtree trace.</summary>
    private const string LeafExplicitTrace = """
leaf-explicit
ready=1/1:True/True:True/True:20
dirty=1/1:False/True:True/True:20
detached=1/1:False/True:True/True:20
after=1/1:False/True:True/True:20
returned=2/2:True/True:True/True:20
""";

    /// <summary>The native reattach suspended-subtree trace.</summary>
    private const string ReattachTrace = """
reattach
ready=1/1:True/True:True/True:20
dirty=1/1:False/True:True/True:20
detached=1/1:False/True:True/True:20
after=2/2:True/True:True/True:20
""";

    /// <summary>The native clean-detach suspended-subtree trace.</summary>
    private const string CleanDetachTrace = """
clean-detach
ready=1/1:True/True:True/True:20
dirty=1/1:True/True:True/True:20
detached=1/1:True/True:True/True:20
after=1/1:True/True:True/True:20
returned=1/1:True/True:True/True:20
""";

    /// <summary>The native descendant suspended-subtree trace.</summary>
    private const string DescendantTrace = """
descendant
ready=1/1:True/True:True/True:20
dirty=1/1:False/True:True/True:20
detached=1/1:False/True:True/True:20
after=1/1:False/True:True/True:20
returned=2/2:True/True:True/True:20
""";

    /// <summary>The accepted root constraint and explicit detached request.</summary>
    private static readonly Size Constraint = new(100, 100);

    /// <summary>The accepted root arrangement slot.</summary>
    private static readonly Rect Slot = new(default(Point), Constraint);

    /// <summary>Replays native suspension without manufacturing dirty-state or size changes.</summary>
    /// <param name="mode">The detached layout operation.</param>
    /// <param name="expected">The native callback-count and validity trace.</param>
    /// <returns>The exact native trace assertion.</returns>
    [Test]
    [Arguments("root-update", RootUpdateTrace)]
    [Arguments("child-update", ChildUpdateTrace)]
    [Arguments("explicit", ExplicitTrace)]
    [Arguments("leaf-explicit", LeafExplicitTrace)]
    [Arguments("reattach", ReattachTrace)]
    [Arguments("clean-detach", CleanDetachTrace)]
    [Arguments("descendant", DescendantTrace)]
    public async Task DetachedRequestsPreserveNativeDirtyState(string mode, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                completion.SetResult(Run(mode));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        await Assert.That(await completion.Task).IsEqualTo(expected);
    }

    /// <summary>Captures the accepted layout, suspended request and resumed callback sequence.</summary>
    /// <param name="mode">The requested suspended operation.</param>
    /// <returns>The immutable complete observation sequence.</returns>
    private static string Run(string mode)
    {
        var leaf = new Leaf();
        var branch = new Border { Child = leaf };
        var root = new StackPanel();
        _ = root.Children.Add(branch);
        root.Measure(Constraint);
        root.Arrange(Slot);
        string State() => $"{leaf.Measures}/{leaf.Arranges}:{leaf.IsMeasureValid}/{leaf.IsArrangeValid}:{branch.IsMeasureValid}/{branch.IsArrangeValid}:{leaf.DesiredSize.Width}";
        var trace = new List<string> { mode, $"ready={State()}" };
        if (mode != "clean-detach")
        {
            leaf.InvalidateMeasure();
        }

        trace.Add($"dirty={State()}");
        root.Children.Remove(branch);
        trace.Add($"detached={State()}");
        Request(mode, root, branch, leaf);
        trace.Add($"after={State()}");
        if (mode != "reattach")
        {
            _ = root.Children.Add(branch);
            root.UpdateLayout();
            trace.Add($"returned={State()}");
        }

        return string.Join('\n', trace);
    }

    /// <summary>Executes one public request while actual visual ownership remains detached.</summary>
    /// <param name="mode">The selected request.</param>
    /// <param name="root">The former layout root.</param>
    /// <param name="branch">The detached subtree root.</param>
    /// <param name="leaf">The actual dirty descendant.</param>
    private static void Request(string mode, StackPanel root, Border branch, Leaf leaf)
    {
        Action request = mode switch
        {
            "child-update" or "descendant" => leaf.UpdateLayout,
            "leaf-explicit" => () => LayoutDetached(leaf),
            "explicit" => () => LayoutDetached(branch),
            "reattach" => () => Reattach(root, branch),
            _ => root.UpdateLayout
        };
        request();
    }

    /// <summary>Issues both explicit layout phases against a suspended visual.</summary>
    /// <param name="element">The suspended visual.</param>
    private static void LayoutDetached(UIElement element)
    {
        element.Measure(Constraint);
        element.Arrange(Slot);
    }

    /// <summary>Restores actual ownership before draining retained dirty requests.</summary>
    /// <param name="root">The former layout root.</param>
    /// <param name="branch">The suspended subtree.</param>
    private static void Reattach(StackPanel root, Border branch)
    {
        _ = root.Children.Add(branch);
        root.UpdateLayout();
    }

    /// <summary>Provides unchanged native natural geometry and counts actual override invocations.</summary>
    private sealed class Leaf : FrameworkElement
    {
        /// <summary>The unchanged natural extent.</summary>
        private static readonly Size NaturalSize = new(20, 10);

        /// <summary>Gets actual measurement callbacks.</summary>
        internal int Measures { get; private set; }

        /// <summary>Gets actual arrangement callbacks.</summary>
        internal int Arranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return NaturalSize;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return finalSize;
        }
    }
}

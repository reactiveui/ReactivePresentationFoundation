// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks native attachment of independent children beneath an already suspended parent.</summary>
public sealed partial class UIElementDetachedLayoutTests
{
    /// <summary>The native independent-child trace for measured=False, dirty=False.</summary>
    private const string AttachmentFalseFalseTrace = """
before=0/0:True/True:0,0/0,0
attached=0/0:True/True:0,0/0,0
invalidated=0/0:True/True:0,0/0,0
suspended=1/1:True/True:20,10/80,60
resumed=2/2:True/True:20,10/100,10
""";

    /// <summary>The native independent-child trace for measured=False, dirty=True.</summary>
    private const string AttachmentFalseTrueTrace = """
before=0/0:True/True:0,0/0,0
attached=0/0:True/True:0,0/0,0
invalidated=0/0:False/True:0,0/0,0
suspended=1/1:True/True:20,10/80,60
resumed=2/2:True/True:20,10/100,10
""";

    /// <summary>The native independent-child trace for measured=True, dirty=False.</summary>
    private const string AttachmentTrueFalseTrace = """
before=1/1:True/True:20,10/100,100
attached=1/1:True/True:20,10/100,100
invalidated=1/1:True/True:20,10/100,100
suspended=2/2:True/True:20,10/80,60
resumed=3/3:True/True:20,10/100,10
""";

    /// <summary>The native independent-child trace for measured=True, dirty=True.</summary>
    private const string AttachmentTrueTrueTrace = """
before=1/1:True/True:20,10/100,100
attached=1/1:True/True:20,10/100,100
invalidated=1/1:False/True:20,10/100,100
suspended=2/2:True/True:20,10/80,60
resumed=3/3:True/True:20,10/100,10
""";

    /// <summary>The independent explicit request issued while its parent remains detached.</summary>
    private static readonly Size AttachmentConstraint = new(80, 60);

    /// <summary>The corresponding independent arrangement slot.</summary>
    private static readonly Rect AttachmentSlot = new(default(Point), AttachmentConstraint);

    /// <summary>Preserves native independent-child eligibility when the parent was suspended earlier.</summary>
    /// <param name="measured">Whether the incoming child already accepted independent layout.</param>
    /// <param name="dirty">Whether its independent measurement is explicitly invalidated after attachment.</param>
    /// <param name="expected">The complete native observation sequence.</param>
    /// <returns>The exact native trace assertion.</returns>
    [Test]
    [Arguments(false, false, AttachmentFalseFalseTrace)]
    [Arguments(false, true, AttachmentFalseTrueTrace)]
    [Arguments(true, false, AttachmentTrueFalseTrace)]
    [Arguments(true, true, AttachmentTrueTrueTrace)]
    public async Task IndependentChildAttachedAfterSuspensionRetainsNativeEligibility(bool measured, bool dirty, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                completion.SetResult(RunAttachment(measured, dirty));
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

    /// <summary>Records attachment and explicit layout without changing the earlier suspension frame.</summary>
    /// <param name="measured">Whether independent layout preceded attachment.</param>
    /// <param name="dirty">Whether independent measurement is explicitly invalidated.</param>
    /// <returns>The complete observed native lifecycle.</returns>
    private static string RunAttachment(bool measured, bool dirty)
    {
        var root = new StackPanel();
        var branch = new Border();
        _ = root.Children.Add(branch);
        root.Measure(Constraint);
        root.Arrange(Slot);
        root.Children.Remove(branch);
        var leaf = new Leaf();
        if (measured)
        {
            leaf.Measure(Constraint);
            leaf.Arrange(Slot);
        }

        string State() => $"{leaf.Measures}/{leaf.Arranges}:{leaf.IsMeasureValid}/{leaf.IsArrangeValid}:{leaf.DesiredSize}/{leaf.RenderSize}";
        var trace = new List<string> { $"before={State()}" };
        branch.Child = leaf;
        trace.Add($"attached={State()}");
        if (dirty)
        {
            leaf.InvalidateMeasure();
        }

        trace.Add($"invalidated={State()}");
        leaf.Measure(AttachmentConstraint);
        leaf.Arrange(AttachmentSlot);
        leaf.UpdateLayout();
        trace.Add($"suspended={State()}");
        _ = root.Children.Add(branch);
        root.UpdateLayout();
        trace.Add($"resumed={State()}");
        return string.Join('\n', trace);
    }
}

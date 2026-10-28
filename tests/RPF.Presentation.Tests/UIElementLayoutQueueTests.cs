// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Replays native WPF dispatcher-wide measurement, arrangement and parent callback traces.</summary>
[NotInParallel]
public sealed partial class UIElementLayoutQueueTests
{
    /// <summary>The native measure callback and validity trace.</summary>
    private const string MeasureTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=False/True:18,14/94,74
child-measure:94,74
child-arrange:94,74
updated:root=True/True:24,20/100,80 child=True/True:18,14/94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>The native size callback and validity trace.</summary>
    private const string SizeTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=False/True:18,14/94,74
child-measure:94,74
desired:32,14
root-measure:100,80
root-arrange:100,80
child-arrange:94,74
updated:root=True/True:38,20/100,80 child=True/True:32,14/94,74
again:root=True/True:38,20/100,80 child=True/True:32,14/94,74
""";

    /// <summary>The native width callback and validity trace.</summary>
    private const string WidthTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=False/True:18,14/94,74
child-measure:25,74
desired:25,14
root-measure:100,80
root-arrange:100,80
child-arrange:25,74
updated:root=True/True:31,20/100,80 child=True/True:25,14/25,74
again:root=True/True:31,20/100,80 child=True/True:25,14/25,74
""";

    /// <summary>The native arrange callback and validity trace.</summary>
    private const string ArrangeTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=True/False:18,14/94,74
child-arrange:94,74
updated:root=True/True:24,20/100,80 child=True/True:18,14/94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>The native visual callback and validity trace.</summary>
    private const string VisualTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=True/False:18,14/94,74
child-arrange:94,74
updated:root=True/True:24,20/100,80 child=True/True:18,14/94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>The native align callback and validity trace.</summary>
    private const string AlignTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=True/False:18,14/94,74
child-arrange:18,74
updated:root=True/True:24,20/100,80 child=True/True:18,14/18,74
again:root=True/True:24,20/100,80 child=True/True:18,14/18,74
""";

    /// <summary>The native parent-measure callback and validity trace.</summary>
    private const string ParentMeasureTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=False/True:24,20/100,80 child=True/True:18,14/94,74
root-measure:100,80
root-arrange:100,80
updated:root=True/True:24,20/100,80 child=True/True:18,14/94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>The native parent-arrange callback and validity trace.</summary>
    private const string ParentArrangeTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/False:24,20/100,80 child=True/True:18,14/94,74
root-arrange:100,80
updated:root=True/True:24,20/100,80 child=True/True:18,14/94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>The native child-update callback and validity trace.</summary>
    private const string ChildUpdateTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=False/True:18,14/94,74
child-measure:94,74
desired:32,14
root-measure:100,80
root-arrange:100,80
child-arrange:94,74
updated:root=True/True:38,20/100,80 child=True/True:32,14/94,74
again:root=True/True:38,20/100,80 child=True/True:32,14/94,74
""";

    /// <summary>The native unrelated-update callback and validity trace.</summary>
    private const string UnrelatedUpdateTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=False/True:18,14/94,74
child-measure:94,74
desired:32,14
root-measure:100,80
root-arrange:100,80
child-arrange:94,74
updated:root=True/True:38,20/100,80 child=True/True:32,14/94,74
again:root=True/True:38,20/100,80 child=True/True:32,14/94,74
""";

    /// <summary>The native suppress-parent callback and validity trace.</summary>
    private const string SuppressParentTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=False/True:18,14/94,74
child-measure:94,74
desired:32,14
child-arrange:94,74
updated:root=True/True:24,20/100,80 child=True/True:32,14/94,74
again:root=True/True:24,20/100,80 child=True/True:32,14/94,74
""";

    /// <summary>The native manual-child callback and validity trace.</summary>
    private const string ManualChildTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
child-measure:94,74
desired:32,14
manually-measured:root=False/True:24,20/100,80 child=True/False:32,14/94,74
changed:root=False/True:24,20/100,80 child=True/False:32,14/94,74
root-measure:100,80
root-arrange:100,80
child-arrange:94,74
updated:root=True/True:38,20/100,80 child=True/True:32,14/94,74
again:root=True/True:38,20/100,80 child=True/True:32,14/94,74
""";

    /// <summary>The native self-measure callback and validity trace.</summary>
    private const string SelfMeasureTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=False/True:18,14/94,74
child-measure:94,74
child-arrange:94,74
updated:root=True/True:24,20/100,80 child=True/True:18,14/94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>The native self-arrange callback and validity trace.</summary>
    private const string SelfArrangeTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=True/False:18,14/94,74
child-arrange:94,74
updated:root=True/True:24,20/100,80 child=True/True:18,14/94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>The native never-arranged callback and validity trace.</summary>
    private const string NeverArrangedTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
ready:root=True/False:24,20/0,0 child=True/False:18,14/0,0
changed:root=True/False:24,20/0,0 child=False/False:18,14/0,0
child-measure:94,74
updated:root=True/False:24,20/0,0 child=True/False:18,14/0,0
again:root=True/False:24,20/0,0 child=True/False:18,14/0,0
""";

    /// <summary>The native never-measured callback and validity trace.</summary>
    private const string NeverMeasuredTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
ready:root=False/False:0,0/0,0 child=True/True:0,0/0,0
changed:root=False/False:0,0/0,0 child=False/True:0,0/0,0
updated:root=False/False:0,0/0,0 child=False/True:0,0/0,0
again:root=False/False:0,0/0,0 child=False/True:0,0/0,0
""";

    /// <summary>The native pump callback and validity trace.</summary>
    private const string PumpTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=False/True:18,14/94,74
child-measure:94,74
desired:32,14
root-measure:100,80
root-arrange:100,80
child-arrange:94,74
updated:root=True/True:38,20/100,80 child=True/True:32,14/94,74
again:root=True/True:38,20/100,80 child=True/True:32,14/94,74
""";

    /// <summary>The native collapse parent callback and retained cache trace.</summary>
    private const string CollapseTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
desired:0,0
changed:root=False/True:24,20/100,80 child=True/True:0,0/0,0
root-measure:100,80
root-arrange:100,80
updated:root=True/True:6,6/100,80 child=True/True:0,0/0,0
desired:18,14
restored:root=False/True:6,6/100,80 child=True/False:18,14/94,74
root-measure:100,80
root-arrange:100,80
child-arrange:94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>The native start-collapsed parent callback and retained cache trace.</summary>
    private const string StartCollapsedTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
root-arrange:100,80
ready:root=True/True:6,6/100,80 child=False/True:0,0/0,0
desired:0,0
changed:root=False/True:6,6/100,80 child=False/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
updated:root=True/True:24,20/100,80 child=True/True:18,14/94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>The native focusable metadata transition that preserves both layout flags.</summary>
    private const string FocusableTrace = """
initial:root=False/False:0,0/0,0 child=True/True:0,0/0,0
root-measure:100,80
child-measure:94,74
root-arrange:100,80
child-arrange:94,74
ready:root=True/True:24,20/100,80 child=True/True:18,14/94,74
changed:root=True/True:24,20/100,80 child=True/True:18,14/94,74
updated:root=True/True:24,20/100,80 child=True/True:18,14/94,74
again:root=True/True:24,20/100,80 child=True/True:18,14/94,74
""";

    /// <summary>Checks local invalidation and cached queue inputs without a presentation host.</summary>
    /// <param name="mode">The requested child or parent transition.</param>
    /// <param name="expected">The complete native callback and validity trace.</param>
    /// <returns>The exact native trace assertion.</returns>
    [Test]
    [Arguments("measure", MeasureTrace)]
    [Arguments("size", SizeTrace)]
    [Arguments("width", WidthTrace)]
    [Arguments("arrange", ArrangeTrace)]
    [Arguments("visual", VisualTrace)]
    [Arguments("align", AlignTrace)]
    [Arguments("parent-measure", ParentMeasureTrace)]
    [Arguments("parent-arrange", ParentArrangeTrace)]
    [Arguments("child-update", ChildUpdateTrace)]
    [Arguments("unrelated-update", UnrelatedUpdateTrace)]
    [Arguments("suppress-parent", SuppressParentTrace)]
    [Arguments("manual-child", ManualChildTrace)]
    [Arguments("self-measure", SelfMeasureTrace)]
    [Arguments("self-arrange", SelfArrangeTrace)]
    [Arguments("never-arranged", NeverArrangedTrace)]
    [Arguments("never-measured", NeverMeasuredTrace)]
    [Arguments("collapse", CollapseTrace)]
    [Arguments("start-collapsed", StartCollapsedTrace)]
    [Arguments("focusable", FocusableTrace)]
    [Arguments("pump", PumpTrace)]
    public async Task LocalRequestsMatchNativeQueue(string mode, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                completion.SetResult(new Scenario(mode).Run());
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
}

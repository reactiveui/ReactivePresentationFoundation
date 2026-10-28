// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Replays native queue-owned failure recovery and preserves explicit exception propagation.</summary>
[NotInParallel]
public sealed partial class UIElementLayoutFailureTests
{
    /// <summary>The native measure trace for initial=False.</summary>
    private const string MeasureFalseTrace = """
ready=root:True/True leaf:1/1:True/True
attempt:InvalidOperationException
failed=root:True/True leaf:2/1:False/False
updated=root:True/True leaf:3/2:True/True
again=root:True/True leaf:3/2:True/True
explicit=root:True/True leaf:3/2:True/True
""";

    /// <summary>The native measure trace for initial=True.</summary>
    private const string MeasureTrueTrace = """
ready=root:False/True leaf:0/0:True/True
attempt:InvalidOperationException
failed=root:False/False leaf:1/0:False/False
updated=root:False/False leaf:1/0:False/False
again=root:False/False leaf:1/0:False/False
explicit=root:True/True leaf:2/1:True/True
""";

    /// <summary>The native arrange trace for initial=False.</summary>
    private const string ArrangeFalseTrace = """
ready=root:True/True leaf:1/1:True/True
attempt:InvalidOperationException
failed=root:True/True leaf:1/2:True/False
updated=root:True/True leaf:2/3:True/True
again=root:True/True leaf:2/3:True/True
explicit=root:True/True leaf:2/3:True/True
""";

    /// <summary>The native arrange trace for initial=True.</summary>
    private const string ArrangeTrueTrace = """
ready=root:False/True leaf:0/0:True/True
attempt:InvalidOperationException
failed=root:True/False leaf:1/1:True/False
updated=root:True/False leaf:1/1:True/False
again=root:True/False leaf:1/1:True/False
explicit=root:True/True leaf:1/2:True/True
""";

    /// <summary>The native first render retry followed by idle recovery for measure.</summary>
    private const string MeasureIdleTrace = """
caught:InvalidOperationException:2/1:True/True:False/False
unhandled:InvalidOperationException:3/1:False/False:False/False
context:3/1:False/False:False/False
stop:4/2:True/True:True/True
after:4/2:True/True:True/True
""";

    /// <summary>The native first render retry followed by idle recovery for arrange.</summary>
    private const string ArrangeIdleTrace = """
caught:InvalidOperationException:1/2:True/True:True/False
unhandled:InvalidOperationException:2/3:True/False:True/False
context:2/3:True/False:True/False
stop:3/4:True/True:True/True
after:3/4:True/True:True/True
""";

    /// <summary>Checks full-tree recovery only after queue-owned failures and preserves unqueued initial failures.</summary>
    /// <param name="phase">The failing layout callback.</param>
    /// <param name="initial">Whether failure precedes the first accepted layout.</param>
    /// <param name="expected">The complete native callback and validity trace.</param>
    /// <returns>The exact native observation assertion.</returns>
    [Test]
    [Arguments("measure", false, MeasureFalseTrace)]
    [Arguments("measure", true, MeasureTrueTrace)]
    [Arguments("arrange", false, ArrangeFalseTrace)]
    [Arguments("arrange", true, ArrangeTrueTrace)]
    public async Task QueueFailureRecoversWholeTreeWhileInitialFailureRemainsUnqueued(string phase, bool initial, string expected) =>
        await Assert.That(await Observe(() => new Scenario(phase).Run(initial))).IsEqualTo(expected);

    /// <summary>Checks a retained render request retries first, then another failure yields below ContextIdle.</summary>
    /// <param name="phase">The failing layout callback.</param>
    /// <param name="expected">The native exception, context-idle and recovery ordering.</param>
    /// <returns>The exact bounded dispatcher trace assertion.</returns>
    [Test]
    [Arguments("measure", MeasureIdleTrace)]
    [Arguments("arrange", ArrangeIdleTrace)]
    public async Task RepeatedQueueFailureYieldsToIdleAfterFirstPendingRenderRetry(string phase, string expected) =>
        await Assert.That(await Observe(() => new Scenario(phase).RunIdle())).IsEqualTo(expected);

    /// <summary>Owns a dedicated native-compatible dispatcher without concealing callback exceptions.</summary>
    /// <param name="run">The bounded synchronous dispatcher scenario.</param>
    /// <returns>The scenario's complete trace or original unexpected failure.</returns>
    private static Task<string> Observe(Func<string> run)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                completion.SetResult(run());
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
        return completion.Task;
    }
}

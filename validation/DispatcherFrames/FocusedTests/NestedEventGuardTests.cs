// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native event admission across real managed dispatcher frames.</summary>
public sealed class NestedEventGuardTests
{
    /// <summary>The maximum time allowed for the dispatcher thread.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    /// <summary>A nested frame can pump independently and the stopped outer frame remains guarded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedFrameCanDrainWhileOuterGuardIsStopped()
    {
        var completion = new TaskCompletionSource<(int Inner, int Outer)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var inner = 0;
                var outer = 0;
                var frame = new DispatcherFrame();
                bool ProcessInner()
                {
                    inner++;
                    return true;
                }

                bool ProcessOuter()
                {
                    outer++;
                    return true;
                }

                using (BoundedNativeEventPump.EnterStopScope(static () => true, () => dispatcher.FrameDepth))
                {
                    _ = dispatcher.BeginInvoke(() =>
                    {
                        BoundedNativeEventPump.Drain(ProcessInner, 1);
                        frame.Continue = false;
                    });
                    Dispatcher.PushFrame(frame);
                    BoundedNativeEventPump.Drain(ProcessOuter, 1);
                }

                dispatcher.InvokeShutdown();
                completion.SetResult((inner, outer));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        var result = await completion.Task.WaitAsync(Timeout);
        await Assert.That(result.Inner).IsEqualTo(1);
        await Assert.That(result.Outer).IsEqualTo(0);
    }
}

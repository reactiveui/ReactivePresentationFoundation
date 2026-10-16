// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace RPF.Validation.DispatcherRun;

/// <summary>Calls the canonical main-frame API using only official public declarations.</summary>
public static class RunCaller
{
    /// <summary>Runs queued work on the current owner until the main frame exits.</summary>
    /// <param name="callback">The callback whose execution proves the frame processed work.</param>
    public static void Execute(Action callback)
    {
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() =>
        {
            callback();
            Dispatcher.ExitAllFrames();
        }));
        Dispatcher.Run();
    }
}

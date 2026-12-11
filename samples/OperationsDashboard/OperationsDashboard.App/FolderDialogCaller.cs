// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace OperationsDashboard.App;

/// <summary>Runs the isolated caller without starting a dispatcher loop on that thread.</summary>
internal static class FolderDialogCaller
{
    /// <summary>Starts the real caller and delivers its status after work and disposal finish.</summary>
    /// <param name="work">The caller work, including resource disposal.</param>
    /// <param name="failure">Reports setup, work or disposal exceptions.</param>
    /// <param name="completed">Posts completion to the application dispatcher.</param>
    /// <returns>The started caller thread.</returns>
    internal static Thread Start(Func<int> work, Action<Exception> failure, Action<int> completed)
    {
        var caller = new Thread(() =>
        {
            var exitCode = 1;
            try
            {
                exitCode = work();
            }
            catch (Exception exception)
            {
                failure(exception);
            }
            finally
            {
                completed(exitCode);
            }
        }) { IsBackground = true, Name = "Isolated folder direct caller" };
        if (OperatingSystem.IsWindows())
        {
            caller.SetApartmentState(ApartmentState.STA);
        }

        caller.Start();
        return caller;
    }

    /// <summary>Finishes the original dispatcher before the finished-caller action is entered.</summary>
    /// <param name="before">Records the request before shutdown.</param>
    /// <param name="after">Records the request after shutdown.</param>
    internal static void FinishDispatcher(Action before, Action after)
    {
        before();
        Dispatcher.CurrentDispatcher.InvokeShutdown();
        after();
    }
}

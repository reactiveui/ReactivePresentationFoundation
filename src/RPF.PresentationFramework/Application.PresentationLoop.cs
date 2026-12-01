// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Waits for compositor input and managed dispatcher work together on desktop platforms that can signal both.</summary>
public partial class Application
{
    /// <summary>Preserves the polling interval when an embedded browser needs periodic service.</summary>
    private const int BrowserPollingMilliseconds = 1;

    /// <summary>Installs the native wake signal when the host supports it.</summary>
    /// <param name="dispatcher">The application dispatcher.</param>
    /// <returns>The optional native event loop.</returns>
    private static IPresentationEventLoop? RegisterPresentationWait(Dispatcher dispatcher)
    {
        if (PresentationRuntime.HostFactory is IPresentationEventLoop host && host.SupportsEventWait)
        {
            dispatcher.SetPresentationWake(host.SignalPresentationWork);
            return host;
        }

        return null;
    }

    /// <summary>Waits for native input or the next dispatcher deadline.</summary>
    /// <param name="dispatcher">The application dispatcher.</param>
    /// <param name="eventLoop">The host's opt-in native wait.</param>
    private static void WaitForPresentationWork(Dispatcher dispatcher, IPresentationEventLoop eventLoop)
    {
        var timeout = dispatcher.GetPresentationWaitTimeout();
        if (timeout is < 0 or > BrowserPollingMilliseconds && BrowserRuntimeRegistry.For(dispatcher).RequiresPolling)
        {
            timeout = BrowserPollingMilliseconds;
        }

        if (timeout != 0)
        {
            eventLoop.WaitForPresentationWork(timeout);
        }
    }
}

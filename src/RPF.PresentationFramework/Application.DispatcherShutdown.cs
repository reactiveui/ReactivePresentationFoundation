// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retires a dispatcher-owned Run loop without synthesizing application shutdown events.</summary>
public partial class Application
{
    /// <summary>Keeps explicit application shutdown separate from dispatcher-only resource retirement.</summary>
    private void CompleteRunShutdown()
    {
        if (!Dispatcher.HasShutdownStarted)
        {
            Shutdown(_exitCode);
            return;
        }

        Dispatcher.ShutdownResources += RetireDispatcherResources;
    }

    /// <summary>Releases application-native resources after the window retirement registrations.</summary>
    /// <param name="sender">The application's dispatcher.</param>
    /// <param name="args">The resource-retirement notification.</param>
    private void RetireDispatcherResources(object? sender, EventArgs args)
    {
        Dispatcher.ShutdownResources -= RetireDispatcherResources;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        CaptureCleanup(DestroyParkingWindow, ref failure);
        CaptureCleanup(() => RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).Shutdown(), ref failure);
        failure?.Throw();
    }
}

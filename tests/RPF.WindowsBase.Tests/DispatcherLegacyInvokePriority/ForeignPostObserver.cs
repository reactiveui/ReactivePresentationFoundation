// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Signals once a foreign thread has published an operation to the owner queue.</summary>
internal sealed class ForeignPostObserver : IDisposable
{
    /// <summary>The observed dispatcher.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>Set by the first publication from a thread other than the owner.</summary>
    private readonly ManualResetEventSlim _posted = new(false);

    /// <summary>Initializes a new instance of the <see cref="ForeignPostObserver"/> class.</summary>
    /// <param name="dispatcher">The owner dispatcher to observe.</param>
    internal ForeignPostObserver(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _dispatcher.Hooks.OperationPosted += OnOperationPosted;
    }

    /// <summary>Stops observing the dispatcher and releases the signal.</summary>
    public void Dispose()
    {
        _dispatcher.Hooks.OperationPosted -= OnOperationPosted;
        _posted.Dispose();
    }

    /// <summary>Waits until a foreign thread has queued an operation.</summary>
    internal void WaitForForeignPost()
    {
        if (_posted.Wait(DispatcherLegacyInvokePriorityFixture.ThreadTimeout))
        {
            return;
        }

        throw new TimeoutException("The foreign caller did not queue its operation.");
    }

    /// <summary>Records a publication from a thread other than the owner.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The published operation.</param>
    private void OnOperationPosted(object? sender, DispatcherHookEventArgs e)
    {
        if (_dispatcher.CheckAccess())
        {
            return;
        }

        _posted.Set();
    }
}

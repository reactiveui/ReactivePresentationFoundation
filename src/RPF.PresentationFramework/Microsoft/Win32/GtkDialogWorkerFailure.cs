// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Retains GTK exchange failures across the native callback's managed failure boundary.</summary>
internal sealed class GtkDialogWorkerFailure
{
    /// <summary>The first failed worker exchange in this acceptance transaction.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Runs a GTK exchange while preserving its original failure independently of callback handling.</summary>
    /// <typeparam name="T">The value produced by the worker exchange.</typeparam>
    /// <param name="callback">The worker exchange.</param>
    /// <returns>The completed exchange value.</returns>
    internal T Invoke<T>(Func<T> callback)
    {
        try
        {
            return callback();
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
            throw;
        }
    }

    /// <summary>Rethrows the transport failure after the callback has restored its tentative selection.</summary>
    internal void ThrowIfFailed() => _failure?.Throw();
}

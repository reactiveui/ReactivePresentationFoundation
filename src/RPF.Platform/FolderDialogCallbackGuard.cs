// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.Platform;

/// <summary>Defers a native callback failure until the managed dialog loop can unwind.</summary>
internal sealed class FolderDialogCallbackGuard
{
    /// <summary>The first callback failure.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Runs a callback without allowing its failure to escape into native code.</summary>
    /// <param name="action">The callback body.</param>
    internal void Run(Action action)
    {
        if (_failure is not null)
        {
            return;
        }

        try
        {
            action();
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Rethrows the original failure on the managed dialog loop.</summary>
    internal void ThrowIfFailed() => _failure?.Throw();
}

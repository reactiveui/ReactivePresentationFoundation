// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Coordinates managed work and accessory updates while a native modal panel runs.</summary>
/// <param name="checkFailure">Rethrows a captured native accessory failure.</param>
/// <param name="pumpDispatcher">Runs a bounded amount of managed dispatcher work.</param>
/// <param name="updateAccessory">Delivers a pending accessory update.</param>
/// <param name="ownerClosed">Signals that the dialog should stop.</param>
/// <param name="isStopping">Signals dispatcher shutdown.</param>
/// <param name="pumpNative">Optionally runs a bounded amount of native event work.</param>
internal sealed class FolderDialogModalPanelWork(
    Action checkFailure,
    Action pumpDispatcher,
    Action updateAccessory,
    CancellationToken ownerClosed,
    Func<bool>? isStopping = null,
    Action? pumpNative = null)
{
    /// <summary>Runs a single modal-panel work slice.</summary>
    internal void Run()
    {
        checkFailure();
        if (ShouldStop())
        {
            return;
        }

        pumpDispatcher();
        checkFailure();
        if (ShouldStop())
        {
            return;
        }

        if (pumpNative is not null)
        {
            pumpNative();
            checkFailure();
            if (ShouldStop())
            {
                return;
            }
        }

        updateAccessory();
    }

    /// <summary>Checks whether the panel must stop before the next work slice.</summary>
    /// <returns>Whether the owner, sheet, or dispatcher has stopped.</returns>
    private bool ShouldStop() => ownerClosed.IsCancellationRequested || isStopping?.Invoke() == true;
}

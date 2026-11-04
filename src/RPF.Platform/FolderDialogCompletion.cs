// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Coordinates a native folder panel's completion with its nested dispatcher frame.</summary>
internal sealed class FolderDialogCompletion
{
    /// <summary>Ends the nested dispatcher frame.</summary>
    private readonly Action _stopFrame;

    /// <summary>Whether the first native result was an acceptance.</summary>
    private bool _accepted;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogCompletion"/> class.</summary>
    /// <param name="stopFrame">The action that ends the nested dispatcher frame.</param>
    internal FolderDialogCompletion(Action stopFrame) => _stopFrame = stopFrame;

    /// <summary>Gets whether a native completion was observed.</summary>
    internal bool Completed { get; private set; }

    /// <summary>Records the first native result and stops the nested frame.</summary>
    /// <param name="accepted">Whether the user accepted the panel.</param>
    internal void Complete(bool accepted)
    {
        if (Completed)
        {
            return;
        }

        _accepted = accepted;
        Completed = true;
        _stopFrame();
    }

    /// <summary>Hides a completed native panel before returning its result.</summary>
    /// <param name="hide">The action that orders the panel out.</param>
    /// <returns>Whether the panel completed with acceptance.</returns>
    internal bool Finish(Action hide)
    {
        if (!Completed)
        {
            return false;
        }

        hide();
        return _accepted;
    }
}

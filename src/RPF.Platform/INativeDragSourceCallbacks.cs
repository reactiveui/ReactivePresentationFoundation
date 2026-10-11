// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Lets the operating system query the drag source while it runs a drag loop of its own: the answer to <c>QueryContinueDrag</c> and the feedback of <c>GiveFeedback</c>.</summary>
internal interface INativeDragSourceCallbacks
{
    /// <summary>Asks the drag source whether the drag goes on, ends with a drop or is cancelled.</summary>
    /// <param name="escapePressed">Whether the Escape key is held down.</param>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <returns>The action the drag source chose.</returns>
    DragAction QueryContinueDrag(bool escapePressed, DragDropKeyStates keyStates);

    /// <summary>Lets the drag source show feedback for the effect of the drag.</summary>
    /// <param name="effect">The effect the target applies.</param>
    /// <returns><see langword="true"/> when the standard drag cursors should be shown.</returns>
    bool GiveFeedback(DragDropEffects effect);
}

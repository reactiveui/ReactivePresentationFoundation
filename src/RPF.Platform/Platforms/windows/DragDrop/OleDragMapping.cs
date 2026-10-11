// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Maps the key states and effects of OLE drag and drop to the framework's.</summary>
internal static class OleDragMapping
{
    /// <summary>The effect bits that exist: copy, move, link and scroll.</summary>
    private const uint EffectMask = OleConstants.EffectCopy | OleConstants.EffectMove | OleConstants.EffectLink | OleConstants.EffectScroll;

    /// <summary>The key state bits that exist.</summary>
    private const uint KeyMask = OleConstants.KeyLeftButton | OleConstants.KeyRightButton | OleConstants.KeyShift | OleConstants.KeyControl
        | OleConstants.KeyMiddleButton | OleConstants.KeyAlt;

    /// <summary>Converts the <c>MK_</c> key state of a drop target call.</summary>
    /// <param name="keyState">The key state.</param>
    /// <returns>The framework key states; bits that are not defined are dropped.</returns>
    internal static DragDropKeyStates ToKeyStates(uint keyState) => (DragDropKeyStates)(keyState & KeyMask);

    /// <summary>Converts framework effects to <c>DROPEFFECT_</c> flags.</summary>
    /// <param name="effects">The effects.</param>
    /// <returns>The flags; bits that are not defined are dropped.</returns>
    internal static uint ToNative(DragDropEffects effects) => (uint)effects & EffectMask;

    /// <summary>Converts <c>DROPEFFECT_</c> flags to framework effects.</summary>
    /// <param name="effect">The flags.</param>
    /// <returns>The effects; bits that are not defined are dropped.</returns>
    internal static DragDropEffects FromNative(uint effect) => (DragDropEffects)(effect & EffectMask);

    /// <summary>Reports the result of <c>DoDragDrop</c> to the framework.</summary>
    /// <param name="result">The <c>HRESULT</c> of <c>DoDragDrop</c>.</param>
    /// <param name="effect">The effect the target applied.</param>
    /// <param name="sink">Receives the progress of the drag.</param>
    /// <returns><see langword="true"/> when the drag ran; <see langword="false"/> when the system could not start it, so that it runs inside the process.</returns>
    internal static bool Report(int result, uint effect, INativeDragSourceSink sink)
    {
        if (result == OleConstants.DragDropDrop)
        {
            sink.Completed(FromNative(effect));
            return true;
        }

        if (result != OleConstants.DragDropCancel)
        {
            return false;
        }

        sink.Cancelled();
        return true;
    }

    /// <summary>Converts the answer of the framework's <c>QueryContinueDrag</c> to the result of <c>IDropSource::QueryContinueDrag</c>.</summary>
    /// <param name="action">The action.</param>
    /// <returns><c>S_OK</c> to continue, <c>DRAGDROP_S_DROP</c> to drop, <c>DRAGDROP_S_CANCEL</c> to cancel.</returns>
    internal static int ToResult(DragAction action) => action switch
    {
        DragAction.Drop => OleConstants.DragDropDrop,
        DragAction.Cancel => OleConstants.DragDropCancel,
        _ => OleConstants.Ok,
    };
}

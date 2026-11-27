// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Takes the modifier keys and mouse buttons of a drag from a backend that reads them with the drag, because the keyboard state of a window is stale while a drag runs.</summary>
internal interface INativeDropKeyStates
{
    /// <summary>Sets the keys and buttons the next drag callbacks report.</summary>
    /// <param name="states">The states of the drag, or null to read the keyboard again.</param>
    void SetNativeKeyStates(DragDropKeyStates? states);
}

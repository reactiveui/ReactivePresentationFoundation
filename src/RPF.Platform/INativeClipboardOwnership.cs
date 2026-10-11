// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Tells whether the data a backend last published is still the content of the operating system clipboard. A backend that does not implement it is compared by packet.</summary>
internal interface INativeClipboardOwnership
{
    /// <summary>Asks whether the data this backend published is still on the clipboard, as <c>OleIsCurrentClipboard</c> does on Windows.</summary>
    /// <returns><see langword="true"/> when no other process has replaced the data and it was not rendered away by a flush.</returns>
    bool IsClipboardCurrent();
}

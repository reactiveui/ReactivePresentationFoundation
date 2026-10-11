// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>Forwards the requests of <c>NSAccessibility</c> to the mirror, which runs them on the UI thread.</summary>
/// <param name="requests">The requests of the mirror.</param>
internal sealed class MacMirrorRequests(UiRequests requests) : IMacAccessibilityRequests
{
    /// <inheritdoc/>
    public bool DoAction(int slot, int index) => requests.DoAction(slot, index);

    /// <inheritdoc/>
    public bool SetValue(int slot, double value) => requests.SetValue(slot, value);

    /// <inheritdoc/>
    public bool GrabFocus(int slot) => requests.GrabFocus(slot);

    /// <inheritdoc/>
    public bool SetSelection(int slot, int start, int end) => requests.SetSelection(slot, start, end);

    /// <inheritdoc/>
    public bool SetText(int slot, string text) => requests.SetText(slot, text);

    /// <inheritdoc/>
    public bool SetChildSelected(int slot, bool selected) => requests.SetChildSelected(slot, selected);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Presentation;

namespace RPF.Platform.Linux;

/// <summary>Receives the decoded signals of an IBus input context, on the receive loop of its connection.</summary>
internal interface IIBusContextSink
{
    /// <summary>Handles <c>UpdatePreeditText</c>.</summary>
    /// <param name="text">The preedit text.</param>
    /// <param name="caret">The caret in the text, in UTF-16 code units.</param>
    /// <param name="runs">The clause styles, or null.</param>
    /// <param name="visible">Whether the preedit text is shown.</param>
    void OnPreedit(string text, int caret, ImePreeditRun[]? runs, bool visible);

    /// <summary>Handles <c>ShowPreeditText</c> and <c>HidePreeditText</c>.</summary>
    /// <param name="visible">Whether the preedit text is shown.</param>
    void OnPreeditVisible(bool visible);

    /// <summary>Handles <c>CommitText</c>.</summary>
    /// <param name="text">The committed text.</param>
    void OnCommit(string text);

    /// <summary>Handles <c>DeleteSurroundingText</c>.</summary>
    /// <param name="offset">The start of the text to delete relative to the cursor, in Unicode scalars.</param>
    /// <param name="count">The number of Unicode scalars to delete.</param>
    void OnDeleteSurroundingText(int offset, uint count);

    /// <summary>Handles <c>ForwardKeyEvent</c>, a key that the engine sends on to the client.</summary>
    /// <param name="keySym">The keysym.</param>
    /// <param name="keyCode">The Linux key code.</param>
    /// <param name="state">The X11 modifier mask, with the release bit for a release.</param>
    void OnForwardKey(uint keySym, uint keyCode, uint state);

    /// <summary>Handles a change of the global engine.</summary>
    /// <param name="name">The name of the engine, or an empty string for none.</param>
    void OnEngine(string name);
}

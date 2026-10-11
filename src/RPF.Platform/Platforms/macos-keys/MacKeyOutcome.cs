// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Names what the input method of macOS did with a key event.</summary>
internal enum MacKeyOutcome
{
    /// <summary>The input method did not take the event, so the key and its characters are queued as before.</summary>
    NotHandled = 0,

    /// <summary>The event belongs to a composition: no key or text is queued, the notifications carry the text.</summary>
    Composing = 1,

    /// <summary>The input method inserted text for the event: the key is queued, the text arrives as a notification.</summary>
    Inserted = 2,

    /// <summary>The input method turned the event into a command: the key is queued, no text.</summary>
    Command = 3,
}

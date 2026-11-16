// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.Tests;

/// <summary>Records the calls that a window makes to its input method and plays back queued notifications.</summary>
internal sealed class FakeTextInputBackend : INativeTextInputBackend
{
    /// <summary>Gets the notifications that the fake input method will send.</summary>
    internal Queue<NativeTextInputEvent> Queue { get; } = new();

    /// <summary>Gets the recorded calls in order.</summary>
    internal List<string> Calls { get; } = [];

    /// <inheritdoc />
    public int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose)
    {
        Calls.Add($"enabled:{enabled}:{purpose}");
        return 0;
    }

    /// <inheritdoc />
    public int SetTextInputCursorRectangle(ulong handle, int x, int y, int width, int height)
    {
        Calls.Add($"rect:{x},{y},{width},{height}");
        return 0;
    }

    /// <inheritdoc />
    public int SetTextInputSurroundingText(ulong handle, string text, int cursor, int anchor)
    {
        Calls.Add($"surrounding:{text}:{cursor}:{anchor}");
        return 0;
    }

    /// <inheritdoc />
    public int ResetTextInput(ulong handle)
    {
        Calls.Add("reset");
        return 0;
    }

    /// <inheritdoc />
    public int NextTextInputEvent(ulong handle, out NativeTextInputEvent input)
    {
        if (Queue.TryDequeue(out input))
        {
            return 1;
        }

        input = default;
        return 0;
    }
}

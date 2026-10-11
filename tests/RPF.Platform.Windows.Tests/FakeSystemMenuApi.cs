// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Tests;

/// <summary>System menu calls that record every call in order, and answer from settable values.</summary>
internal sealed class FakeSystemMenuApi : IWindowsSystemMenuApi
{
    /// <summary>Gets the calls in the order they were made.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the enabled state of each command as last set.</summary>
    internal Dictionary<uint, bool> Items { get; } = [];

    /// <summary>Gets or sets the style bits of the window.</summary>
    internal uint Style { get; set; }

    /// <summary>Gets or sets the state of the native window.</summary>
    internal WindowState State { get; set; }

    /// <summary>Gets or sets the menu the window has; zero for none.</summary>
    internal nint Menu { get; set; } = 0x77;

    /// <summary>Gets or sets the command the user chooses when the menu is shown.</summary>
    internal uint Choice { get; set; }

    /// <summary>Gets the position at which the menu was shown.</summary>
    internal (int X, int Y) ShownAt { get; private set; }

    /// <inheritdoc />
    public uint ReadStyle(nint window)
    {
        Calls.Add("read-style");
        return Style;
    }

    /// <inheritdoc />
    public void WriteStyle(nint window, uint style)
    {
        Calls.Add($"write-style:{style:X8}");
        Style = style;
    }

    /// <inheritdoc />
    public WindowState ReadState(nint window)
    {
        Calls.Add("read-state");
        return State;
    }

    /// <inheritdoc />
    public nint GetMenu(nint window)
    {
        Calls.Add("get-menu");
        return Menu;
    }

    /// <inheritdoc />
    public void SetItemEnabled(nint menu, uint command, bool enabled)
    {
        Calls.Add($"item:{command:X4}:{enabled}");
        Items[command] = enabled;
    }

    /// <inheritdoc />
    public uint Track(nint window, nint menu, int x, int y)
    {
        Calls.Add("track");
        ShownAt = (x, y);
        return Choice;
    }

    /// <inheritdoc />
    public void PostCommand(nint window, uint command) => Calls.Add($"post:{command:X4}");
}

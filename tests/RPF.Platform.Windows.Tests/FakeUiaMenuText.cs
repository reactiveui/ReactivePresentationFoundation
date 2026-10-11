// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.UiaCore;

namespace RPF.Platform.Windows.Tests;

/// <summary>A managed text range that shows a context menu, which records the call.</summary>
/// <param name="name">The name that tells ranges apart.</param>
/// <param name="log">The log that the calls are written to.</param>
internal sealed class FakeUiaMenuText(string name, List<string> log) : FakeUiaText(name, log), ITextRangeContextMenuProvider
{
    /// <inheritdoc/>
    public void ShowContextMenu() => Log.Add($"{Name} context menu");
}

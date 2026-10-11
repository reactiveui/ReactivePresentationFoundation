// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Tells which text a change of the shared selection of a flow document touches: the range before and the range after.</summary>
/// <param name="oldStart">The offset of the first character of the old selection.</param>
/// <param name="oldEnd">The offset after the last character of the old selection.</param>
/// <param name="newStart">The offset of the first character of the new selection.</param>
/// <param name="newEnd">The offset after the last character of the new selection.</param>
internal sealed class FlowPageSelectionRangeEventArgs(int oldStart, int oldEnd, int newStart, int newEnd) : EventArgs
{
    /// <summary>Gets the offset of the first character of the old selection.</summary>
    internal int OldStart { get; } = oldStart;

    /// <summary>Gets the offset after the last character of the old selection.</summary>
    internal int OldEnd { get; } = oldEnd;

    /// <summary>Gets the offset of the first character of the new selection.</summary>
    internal int NewStart { get; } = newStart;

    /// <summary>Gets the offset after the last character of the new selection.</summary>
    internal int NewEnd { get; } = newEnd;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Reports that a window closed.</summary>
public sealed class WindowClosedEventArgs : AutomationEventArgs
{
    /// <summary>Stores the runtime identifier of the closed window.</summary>
    private readonly int[] _runtimeId;

    /// <summary>Initializes a new instance of the <see cref="WindowClosedEventArgs"/> class.</summary>
    /// <param name="runtimeId">The runtime identifier of the closed window.</param>
    public WindowClosedEventArgs(int[] runtimeId)
        : base(WindowPatternIdentifiers.WindowClosedEvent)
    {
        ArgumentNullException.ThrowIfNull(runtimeId);
        _runtimeId = (int[])runtimeId.Clone();
    }

    /// <summary>Gets a copy of the runtime identifier of the closed window.</summary>
    /// <returns>The runtime identifier.</returns>
    public int[] GetRuntimeId() => (int[])_runtimeId.Clone();
}

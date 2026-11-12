// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Reports a change to the automation tree structure.</summary>
public sealed class StructureChangedEventArgs : AutomationEventArgs
{
    /// <summary>Stores the runtime identifier of the affected element.</summary>
    private readonly int[] _runtimeId;

    /// <summary>Initializes a new instance of the <see cref="StructureChangedEventArgs"/> class.</summary>
    /// <param name="structureChangeType">The kind of structure change.</param>
    /// <param name="runtimeId">The runtime identifier of the affected element.</param>
    public StructureChangedEventArgs(StructureChangeType structureChangeType, int[] runtimeId)
        : base(AutomationElementIdentifiers.StructureChangedEvent)
    {
        ArgumentNullException.ThrowIfNull(runtimeId);
        StructureChangeType = structureChangeType;
        _runtimeId = (int[])runtimeId.Clone();
    }

    /// <summary>Gets the kind of structure change.</summary>
    public StructureChangeType StructureChangeType { get; }

    /// <summary>Gets a copy of the runtime identifier of the affected element.</summary>
    /// <returns>The runtime identifier.</returns>
    public int[] GetRuntimeId() => (int[])_runtimeId.Clone();
}

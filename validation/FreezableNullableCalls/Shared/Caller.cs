// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace FreezableDeclaredFixture;

/// <summary>Exercises ordinary derived Freezable copy hooks and CLR child ownership.</summary>
public static class Caller
{
    /// <summary>Identifies the initial child value.</summary>
    private const int InitialChildNumber = 7;

    /// <summary>Identifies the parent value.</summary>
    private const int ParentNumber = 17;

    /// <summary>Identifies the changed child value.</summary>
    private const int UpdatedChildNumber = 11;

    /// <summary>Identifies the independent cloned child value.</summary>
    private const int ClonedChildNumber = 29;

    /// <summary>Runs valid derived clone, notification and freeze behavior.</summary>
    /// <returns>Whether the observed values and graph identities are correct.</returns>
    public static bool Observe()
    {
        var child = new Node { Number = InitialChildNumber };
        var source = new Node { Number = ParentNumber, Child = child };
        var changed = 0;
        source.Changed += (_, _) => changed++;
        source.ChangeSubscription(null);
        child.Number = UpdatedChildNumber;
        var propagated = changed == 1;
        var clone = (Node)source.Clone();
        var current = (Node)source.CloneCurrentValue();
        var frozen = (Node)source.GetAsFrozen();
        var frozenCurrent = (Node)source.GetCurrentValueAsFrozen();
        var copied = IsCopy(source, clone, false) && IsCopy(source, current, false) && IsCopy(source, frozen, true) && IsCopy(source, frozenCurrent, true);
        if (clone.Child is { } clonedChild)
        {
            clonedChild.Number = ClonedChildNumber;
        }

        var independent = child.Number == UpdatedChildNumber && changed == 1;
        source.Freeze();
        return propagated && copied && independent && IsFrozenGraph(source, child);
    }

    /// <summary>Checks actual copied fields, children and immutable graph publication.</summary>
    /// <param name="source">The original mutable graph.</param>
    /// <param name="copy">The copied graph.</param>
    /// <param name="frozen">Whether the copied graph must be immutable.</param>
    /// <returns>Whether the copy is independent and retains its fields.</returns>
    private static bool IsCopy(Node source, Node copy, bool frozen) =>
        !ReferenceEquals(source, copy) && copy.Number == ParentNumber && copy.Child is { Number: UpdatedChildNumber } child &&
        !ReferenceEquals(source.Child, child) && copy.IsFrozen == frozen && child.IsFrozen == frozen;

    /// <summary>Checks immutable publication through the actual parent and child.</summary>
    /// <param name="source">The parent.</param>
    /// <param name="child">The owned child.</param>
    /// <returns>Whether both are frozen and the parent is sealed.</returns>
    private static bool IsFrozenGraph(Node source, Node child) => source.IsFrozen && child.IsFrozen && source.IsSealed;
}

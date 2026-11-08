// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Publishes callback-free feasibility classifications for foreign-thread readers.</summary>
public abstract partial class Freezable
{
    /// <summary>Publishes only immutable classifications, independently of mutable effective storage.</summary>
    private ForeignFreezeSnapshot _foreignFreezeSnapshot = new([], false);

    /// <summary>Distinguishes callback-free scalar slots from expression vetoes and unclassified references.</summary>
    private enum ForeignFreezeSlot
    {
        /// <summary>A value-type property needs no foreign value-provider access.</summary>
        Scalar,

        /// <summary>An expression prevents freezing.</summary>
        Expression,

        /// <summary>A reference property requires owner-thread selection.</summary>
        Reference,
    }

    /// <summary>Classifies each accepted slot without retaining raw values or invoking application hooks.</summary>
    private void PublishForeignFreezeSnapshot()
    {
        var slots = new ForeignFreezeSlot[_cloneEntryCount];
        for (var index = 0; index < slots.Length; index++)
        {
            var entry = _cloneEntries![index];
            if (entry.IsExpression)
            {
                slots[index] = ForeignFreezeSlot.Expression;
            }
            else if (entry.Property is { PropertyType.IsValueType: false })
            {
                slots[index] = ForeignFreezeSlot.Reference;
            }
        }

        Volatile.Write(ref _foreignFreezeSnapshot, new(slots, _fieldChildren.Count != 0));
    }

    /// <summary>Inspects one coherent publication without accessing mutable owner storage.</summary>
    /// <returns>Whether the published scalar-only graph permits freezing.</returns>
    /// <remarks>
    /// Reference properties and field children conservatively require owner access until their selected
    /// values have a trusted immutable publication covering all modifier and materialization boundaries.
    /// This temporary parity gap includes ordinary objects and already frozen child references.
    /// </remarks>
    private bool CheckForeignFreezeValues()
    {
        var snapshot = Volatile.Read(ref _foreignFreezeSnapshot);
        foreach (var slot in snapshot.Slots)
        {
            if (slot == ForeignFreezeSlot.Expression)
            {
                return false;
            }

            if (slot == ForeignFreezeSlot.Reference)
            {
                ReadPreamble();
            }
        }

        if (!snapshot.HasFieldChildren)
        {
            return true;
        }

        ReadPreamble();
        return true;
    }

    /// <summary>Owns a never-mutated classification array and its matching field-child summary.</summary>
    /// <param name="Slots">The accepted classifications in native iteration order.</param>
    /// <param name="HasFieldChildren">Whether an owner-thread field traversal is required.</param>
    private sealed record ForeignFreezeSnapshot(ForeignFreezeSlot[] Slots, bool HasFieldChildren);
}

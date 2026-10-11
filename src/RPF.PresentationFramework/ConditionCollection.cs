// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf ConditionCollection.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

#nullable disable annotations

/// <summary>Collects the conditions of a multiple property or binding trigger.</summary>
public sealed class ConditionCollection : Collection<Condition>
{
    /// <summary>The canonical sealed-collection diagnostic.</summary>
    private const string SealedMessage = "After a 'ConditionCollection' is in use (sealed), it cannot be modified.";

    /// <summary>Stores the immutable collection state.</summary>
    private bool _sealed;

    /// <summary>Gets a value indicating whether this collection rejects mutation.</summary>
    public bool IsSealed => _sealed;

    /// <summary>Seals this collection before visiting conditions in declaration order.</summary>
    /// <param name="useBindings">Whether the conditions require binding declarations.</param>
    internal void Seal(bool useBindings)
    {
        _sealed = true;
        foreach (var condition in this)
        {
            condition.Seal(useBindings);
        }
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        CheckSealed();
        base.ClearItems();
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void InsertItem(int index, Condition item)
    {
        CheckSealed();
        ValidateCondition(item);
        base.InsertItem(index, item);
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        CheckSealed();
        base.RemoveItem(index);
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, Condition item)
    {
        CheckSealed();
        ValidateCondition(item);
        base.SetItem(index, item);
        ResourceDictionary.AdvanceVersion();
    }

    /// <summary>Rejects null condition entries with the canonical parameter name.</summary>
    /// <param name="value">The proposed entry.</param>
    private static void ValidateCondition(Condition value) => ArgumentNullException.ThrowIfNull(value);

    /// <summary>Rejects structural mutation after sealing begins.</summary>
    private void CheckSealed()
    {
        if (!IsSealed)
        {
            return;
        }

        throw new InvalidOperationException(SealedMessage);
    }
}

#nullable restore annotations

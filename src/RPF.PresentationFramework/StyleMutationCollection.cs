// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf ConditionCollection.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Invalidates cached style resolution when a definition collection changes.</summary>
/// <typeparam name="T">The definition item type.</typeparam>
internal sealed class StyleMutationCollection<T> : Collection<T>, IStyleSealable
{
    /// <summary>Identifies binding conditions in a multi-data trigger.</summary>
    private readonly bool _useBindings;

    /// <summary>Stores the immutable graph state.</summary>
    private bool _sealed;

    /// <summary>Initializes a new instance of the <see cref="StyleMutationCollection{T}"/> class.</summary>
    /// <param name="useBindings">Whether conditions require bindings.</param>
    internal StyleMutationCollection(bool useBindings = false) => _useBindings = useBindings;

    /// <inheritdoc/>
    protected override void InsertItem(int index, T item)
    {
        CheckMutable();
        ArgumentNullException.ThrowIfNull(item);
        base.InsertItem(index, item);
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, T item)
    {
        CheckMutable();
        ArgumentNullException.ThrowIfNull(item);
        base.SetItem(index, item);
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        CheckMutable();
        base.RemoveItem(index);
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        CheckMutable();
        base.ClearItems();
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    void IStyleSealable.Seal(StyleSealContext context)
    {
        _sealed = true;
        foreach (var item in this)
        {
            if (item is Condition condition)
            {
                condition.Seal(_useBindings);
            }
            else if (item is IStyleSealable definition)
            {
                context.Visit(definition);
            }
        }
    }

    /// <summary>Rejects structural changes during or after sealing.</summary>
    private void CheckMutable()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException("A sealed definition collection cannot be changed.");
    }
}

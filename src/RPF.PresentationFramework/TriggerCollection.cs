// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf TriggerCollection.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Stores triggers in setter precedence order.</summary>
public sealed class TriggerCollection : Collection<TriggerBase>, IStyleSealable
{
    /// <summary>Checks mutable style ownership without retaining styled elements.</summary>
    private readonly Style? _owner;

    /// <summary>Stores immutable graph state.</summary>
    private bool _sealed;

    /// <summary>Initializes a new instance of the <see cref="TriggerCollection"/> class.</summary>
    public TriggerCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TriggerCollection"/> class.</summary>
    /// <param name="owner">The style definition owner.</param>
    internal TriggerCollection(Style owner) => _owner = owner;

    /// <summary>Gets a value indicating whether the collection is sealed.</summary>
    public bool IsSealed => _sealed;

    /// <inheritdoc/>
    protected override void InsertItem(int index, TriggerBase item)
    {
        CheckMutable();
        ArgumentNullException.ThrowIfNull(item);
        base.InsertItem(index, item);
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, TriggerBase item)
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
        foreach (var trigger in this)
        {
            context.Visit(trigger);
        }
    }

    /// <summary>Rejects immutable edits and foreign mutable-owner access.</summary>
    private void CheckMutable()
    {
        _owner?.VerifyAccess();
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException("A sealed trigger collection cannot be changed.");
    }
}

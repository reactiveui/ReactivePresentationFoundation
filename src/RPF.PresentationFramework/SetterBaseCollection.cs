// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf SetterBaseCollection.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Stores property setters and becomes immutable with its owning style.</summary>
public sealed class SetterBaseCollection : Collection<SetterBase>, IStyleSealable
{
    /// <summary>Stores immutable graph state.</summary>
    private bool _sealed;

    /// <summary>Initializes a new instance of the <see cref="SetterBaseCollection"/> class.</summary>
    public SetterBaseCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SetterBaseCollection"/> class.</summary>
    /// <param name="owner">The mutable definition owner.</param>
    internal SetterBaseCollection(Style owner) => _ = owner;

    /// <summary>Gets whether this collection is immutable.</summary>
    public bool IsSealed => _sealed;

    /// <inheritdoc/>
    protected override void InsertItem(int index, SetterBase item)
    {
        CheckMutable();
        ValidateSetter(item);
        base.InsertItem(index, item);
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, SetterBase item)
    {
        CheckMutable();
        ValidateSetter(item);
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
        foreach (var setter in this)
        {
            context.Visit(setter);
        }
    }

    /// <summary>Rejects a null setter.</summary>
    /// <param name="setterBase">The setter being inserted or replaced.</param>
    private static void ValidateSetter(SetterBase setterBase) => ArgumentNullException.ThrowIfNull(setterBase);

    /// <summary>Rejects immutable edits.</summary>
    private void CheckMutable()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException("After a 'SetterBaseCollection' is in use (sealed), it cannot be modified.");
    }
}

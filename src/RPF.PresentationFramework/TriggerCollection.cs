// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf TriggerCollection.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

#nullable disable annotations

/// <summary>Stores triggers in setter precedence order.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed class TriggerCollection : Collection<TriggerBase>, IStyleSealable
{
    /// <summary>Stores whether the collection belongs to an element and accepts only event triggers.</summary>
    private readonly bool _elementOwned;

    /// <summary>Stores immutable graph state.</summary>
    private bool _sealed;

    /// <summary>Initializes a new instance of the <see cref="TriggerCollection"/> class.</summary>
    internal TriggerCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TriggerCollection"/> class.</summary>
    /// <param name="owner">The style definition owner.</param>
    internal TriggerCollection(Style owner) => _ = owner;

    /// <summary>Initializes a new instance of the <see cref="TriggerCollection"/> class for an element's own triggers.</summary>
    /// <param name="owner">The element declaring the triggers.</param>
    internal TriggerCollection(FrameworkElement owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        _elementOwned = true;
    }

    /// <summary>Gets a value indicating whether the collection is sealed.</summary>
    public bool IsSealed => _sealed;

    /// <inheritdoc/>
    protected override void InsertItem(int index, TriggerBase item)
    {
        CheckMutable();
        ValidateTrigger(item);
        base.InsertItem(index, item);
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, TriggerBase item)
    {
        CheckMutable();
        ValidateTrigger(item);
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

    /// <summary>Rejects a null trigger.</summary>
    /// <param name="triggerBase">The trigger being inserted or replaced.</param>
    private void ValidateTrigger(TriggerBase triggerBase)
    {
        ArgumentNullException.ThrowIfNull(triggerBase);
        if (!_elementOwned || triggerBase is EventTrigger)
        {
            return;
        }

        throw new InvalidOperationException("Only EventTrigger objects are supported on an element's Triggers collection.");
    }

    /// <summary>Rejects immutable edits.</summary>
    private void CheckMutable()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException("After a 'TriggerCollection' is in use (sealed), it cannot be modified.");
    }
}

#nullable restore annotations

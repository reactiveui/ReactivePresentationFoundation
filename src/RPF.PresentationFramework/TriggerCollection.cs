// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores triggers in setter precedence order.</summary>
public sealed class TriggerCollection : Collection<TriggerBase>, IStyleSealable
{
    /// <summary>Checks mutable style ownership without retaining styled elements.</summary>
    private readonly Style? _owner;

    /// <summary>Stores immutable graph state.</summary>
    private bool _sealed;

    /// <summary>Rejects edits during graph validation.</summary>
    private bool _sealing;

    /// <summary>Initializes a new instance of the <see cref="TriggerCollection"/> class.</summary>
    public TriggerCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TriggerCollection"/> class.</summary>
    /// <param name="owner">The style definition owner.</param>
    internal TriggerCollection(Style owner) => _owner = owner;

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
    bool IStyleSealable.IsSealed => _sealed;

    /// <inheritdoc/>
    void IStyleSealable.PrepareSeal(StyleSealContext context)
    {
        CheckMutable();
        _sealing = true;
        context.Track(this);
        foreach (var trigger in this)
        {
            context.Visit(trigger);
        }
    }

    /// <inheritdoc/>
    void IStyleSealable.ValidateSeal()
    {
    }

    /// <inheritdoc/>
    void IStyleSealable.FinishSeal(bool success)
    {
        _sealed = success;
        _sealing = false;
    }

    /// <summary>Rejects immutable edits and foreign mutable-owner access.</summary>
    private void CheckMutable()
    {
        _owner?.VerifyAccess();
        if (!_sealed && !_sealing)
        {
            return;
        }

        throw new InvalidOperationException("A sealed trigger collection cannot be changed.");
    }
}

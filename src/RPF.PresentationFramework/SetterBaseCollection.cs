// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores property setters and becomes immutable with its owning style.</summary>
public sealed class SetterBaseCollection : Collection<SetterBase>, IStyleSealable
{
    /// <summary>Checks mutable style ownership without retaining any styled element.</summary>
    private readonly Style? _owner;

    /// <summary>Rejects edits during seal validation.</summary>
    private bool _sealing;

    /// <summary>Initializes a new instance of the <see cref="SetterBaseCollection"/> class.</summary>
    public SetterBaseCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SetterBaseCollection"/> class.</summary>
    /// <param name="owner">The mutable definition owner.</param>
    internal SetterBaseCollection(Style owner) => _owner = owner;

    /// <summary>Gets whether this collection is immutable.</summary>
    public bool IsSealed { get; private set; }

    /// <inheritdoc/>
    protected override void InsertItem(int index, SetterBase item)
    {
        CheckMutable();
        ArgumentNullException.ThrowIfNull(item);
        base.InsertItem(index, item);
        ResourceDictionary.AdvanceVersion();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, SetterBase item)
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
    bool IStyleSealable.IsSealed => IsSealed;

    /// <inheritdoc/>
    void IStyleSealable.PrepareSeal(StyleSealContext context)
    {
        CheckMutable();
        _sealing = true;
        context.Track(this);
        foreach (var setter in this)
        {
            context.Visit(setter);
        }
    }

    /// <inheritdoc/>
    void IStyleSealable.ValidateSeal()
    {
    }

    /// <inheritdoc/>
    void IStyleSealable.FinishSeal(bool success)
    {
        IsSealed = success;
        _sealing = false;
    }

    /// <summary>Rejects immutable edits and foreign mutable-owner access.</summary>
    private void CheckMutable()
    {
        _owner?.VerifyAccess();
        if (!IsSealed && !_sealing)
        {
            return;
        }

        throw new InvalidOperationException("A sealed setter collection cannot be changed.");
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Invalidates cached style resolution when a definition collection changes.</summary>
/// <typeparam name="T">The definition item type.</typeparam>
internal sealed class StyleMutationCollection<T> : Collection<T>, IStyleSealable
{
    /// <summary>Stores the immutable graph state.</summary>
    private bool _sealed;

    /// <summary>Rejects edits during graph validation.</summary>
    private bool _sealing;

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
    bool IStyleSealable.IsSealed => _sealed;

    /// <inheritdoc/>
    void IStyleSealable.PrepareSeal(StyleSealContext context)
    {
        CheckMutable();
        _sealing = true;
        context.Track(this);
        foreach (var item in this)
        {
            if (item is IStyleSealable definition)
            {
                context.Visit(definition);
            }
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

    /// <summary>Rejects structural changes during or after sealing.</summary>
    private void CheckMutable()
    {
        if (!_sealed && !_sealing)
        {
            return;
        }

        throw new InvalidOperationException("A sealed definition collection cannot be changed.");
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines one dependency property or binding comparison.</summary>
public sealed class Condition : IStyleSealable
{
    /// <summary>Rejects edits after graph sealing.</summary>
    private bool _sealed;

    /// <summary>Rejects edits during graph validation.</summary>
    private bool _sealing;

    /// <summary>Gets or sets the observed dependency property.</summary>
    public DependencyProperty? Property
    {
        get;
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the observed binding.</summary>
    public Data.Binding? Binding
    {
        get;
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the matching value.</summary>
    public object? Value
    {
        get;
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <inheritdoc/>
    bool IStyleSealable.IsSealed => _sealed;

    /// <inheritdoc/>
    void IStyleSealable.PrepareSeal(StyleSealContext context)
    {
        CheckMutable();
        _sealing = true;
        context.Track(this);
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

        throw new InvalidOperationException("A sealed condition cannot be changed.");
    }
}

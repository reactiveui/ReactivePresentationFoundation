// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the immutable lifecycle shared by style setters.</summary>
public abstract class SetterBase : IStyleSealable
{
    /// <summary>Rejects edits while the owning graph is being validated.</summary>
    private bool _sealing;

    /// <summary>Initializes a new instance of the <see cref="SetterBase"/> class.</summary>
    internal SetterBase()
    {
    }

    /// <summary>Gets whether this setter is immutable.</summary>
    public bool IsSealed { get; private set; }

    /// <summary>Validates the supported setter before committing its immutable state.</summary>
    internal abstract void ValidateSeal();

    /// <summary>Rejects changes after sealing or during seal validation.</summary>
    protected void CheckSealed()
    {
        if (!IsSealed && !_sealing)
        {
            return;
        }

        throw new InvalidOperationException("A sealed setter cannot be changed.");
    }

    /// <inheritdoc/>
    bool IStyleSealable.IsSealed => IsSealed;

    /// <inheritdoc/>
    void IStyleSealable.PrepareSeal(StyleSealContext context)
    {
        CheckSealed();
        _sealing = true;
        context.Track(this);
    }

    /// <inheritdoc/>
    void IStyleSealable.ValidateSeal() => ValidateSeal();

    /// <inheritdoc/>
    void IStyleSealable.FinishSeal(bool success)
    {
        IsSealed = success;
        _sealing = false;
    }
}

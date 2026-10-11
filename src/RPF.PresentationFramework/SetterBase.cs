// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf SetterBase.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Provides the immutable lifecycle shared by style setters.</summary>
[Localizability(LocalizationCategory.Ignore)]
public abstract class SetterBase : IStyleSealable
{
    /// <summary>Stores whether the setter has been sealed.</summary>
    private bool _sealed;

    /// <summary>Initializes a new instance of the <see cref="SetterBase"/> class.</summary>
    internal SetterBase()
    {
    }

    /// <summary>Gets whether this setter is immutable.</summary>
    public bool IsSealed => _sealed;

    /// <summary>Validates the supported setter before setting its immutable state.</summary>
    internal abstract void ValidateSeal();

    /// <summary>Rejects changes after the setter becomes sealed.</summary>
    protected void CheckSealed()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException("After a 'SetterBase' is in use (sealed), it cannot be modified.");
    }

    /// <inheritdoc/>
    void IStyleSealable.Seal(StyleSealContext context)
    {
        ValidateSeal();
        _sealed = true;
    }
}

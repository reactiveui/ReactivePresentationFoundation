// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Style.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
namespace System.Windows;

/// <summary>Provides lazy ambient resources for a style.</summary>
public partial class Style : Markup.IQueryAmbient
{
    /// <summary>Stores the dictionary without materializing it during ambient queries.</summary>
    private ResourceDictionary? _resources;

    /// <summary>Gets or sets resources available to the style and its consumers.</summary>
    [Markup.Ambient]
#nullable disable annotations
    public ResourceDictionary Resources
#nullable restore annotations
    {
        get
        {
            VerifyAccess();
            return _resources ??= CreateResources();
        }
        set
        {
            CheckMutable();
            _resources = value;
        }
    }

    /// <summary>Reports whether an ambient member already has a value without invoking its getter.</summary>
    /// <param name="propertyName">The ambient member name.</param>
    /// <returns>Whether markup services should query the member.</returns>
    bool Markup.IQueryAmbient.IsAmbientPropertyAvailable(string propertyName) => propertyName switch
    {
        nameof(Resources) => _resources is not null,
        nameof(BasedOn) => _basedOn is not null,
        _ => true,
    };

    /// <summary>Creates a dictionary with the style's current immutable state.</summary>
    /// <returns>The lazy resource dictionary.</returns>
    private ResourceDictionary CreateResources()
    {
        var resources = new ResourceDictionary();
        if (IsSealed)
        {
            resources.IsReadOnly = true;
        }

        return resources;
    }
}

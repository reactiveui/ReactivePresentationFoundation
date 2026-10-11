// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Contains information about a client-side UI Automation provider.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve the genuine mutable private field shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the genuine mutable private field shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Preserve genuine getters without added readonly metadata.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Preserve the genuine named fields and non-readonly getter metadata.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "The canonical WPF struct inherits ValueType equality without additional public equality members.")]
public struct ClientSideProviderDescription
{
    /// <summary>Stores the invariant window class name.</summary>
    private string _className;

    /// <summary>Stores the invariant executable image name.</summary>
    private string _imageName;

    /// <summary>Stores the unmodified matching flags.</summary>
    private ClientSideProviderMatchIndicator _flags;

    /// <summary>Stores the original provider factory callback.</summary>
    private ClientSideProviderFactoryCallback _proxyFactoryCallback;

    /// <summary>Initializes a new instance of the <see cref="ClientSideProviderDescription"/> struct with default matching options.</summary>
    /// <param name="clientSideProviderFactoryCallback">The delegate called to request a provider.</param>
    /// <param name="className">The window class name, or null for a fallback provider.</param>
    public ClientSideProviderDescription(ClientSideProviderFactoryCallback clientSideProviderFactoryCallback, string className)
    {
        if (className is not null)
        {
            _className = className.ToLower(CultureInfo.InvariantCulture);
        }
        else
        {
            _className = null;
        }

        _flags = 0;
        _imageName = null;
        _proxyFactoryCallback = clientSideProviderFactoryCallback;
    }

    /// <summary>Initializes a new instance of the <see cref="ClientSideProviderDescription"/> struct with an image name and matching options.</summary>
    /// <param name="clientSideProviderFactoryCallback">The delegate called to request a provider.</param>
    /// <param name="className">The window class name, or null for a fallback provider.</param>
    /// <param name="imageName">The executable image name for the window's process.</param>
    /// <param name="flags">The provider matching options.</param>
    public ClientSideProviderDescription(ClientSideProviderFactoryCallback clientSideProviderFactoryCallback, string className, string imageName, ClientSideProviderMatchIndicator flags)
    {
        if (className is not null)
        {
            _className = className.ToLower(CultureInfo.InvariantCulture);
        }
        else
        {
            _className = null;
        }

        _flags = flags;
        if (imageName is not null)
        {
            _imageName = imageName.ToLower(CultureInfo.InvariantCulture);
        }
        else
        {
            _imageName = null;
        }

        _proxyFactoryCallback = clientSideProviderFactoryCallback;
    }

    /// <summary>Gets the window class name for the provider.</summary>
    public string ClassName => _className;

    /// <summary>Gets the matching options for this description.</summary>
    public ClientSideProviderMatchIndicator Flags => _flags;

    /// <summary>Gets the executable image name for the window's process.</summary>
    public string ImageName => _imageName;

    /// <summary>Gets the delegate called to request a provider.</summary>
    public ClientSideProviderFactoryCallback ClientSideProviderFactoryCallback => _proxyFactoryCallback;
}

#nullable restore annotations

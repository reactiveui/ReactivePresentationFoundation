// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Windows;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides data for the KeyTipAccessed routed event.</summary>
public class KeyTipAccessedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="KeyTipAccessedEventArgs"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1433", Justification = "The explicit constructor preserves the canonical public constructor metadata.")]
    public KeyTipAccessedEventArgs()
    {
    }

    /// <summary>Gets or sets the next key-tip scope after this event is routed.</summary>
    public DependencyObject TargetKeyTipScope { get; set; }

    /// <summary>Invokes the strongly typed key-tip handler.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        KeyTipAccessedEventHandler handler = (KeyTipAccessedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents the method that handles the KeyTipAccessed routed event.</summary>
/// <param name="sender">The event source.</param>
/// <param name="e">The key-tip event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF public delegate name.")]
public delegate void KeyTipAccessedEventHandler(object sender, KeyTipAccessedEventArgs e);

#nullable restore annotations

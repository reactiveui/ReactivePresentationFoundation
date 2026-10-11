// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort InitializingNewItemEventArgsParityV1413); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides access to the new item during the InitializingNewItem event.</summary>
public class InitializingNewItemEventArgs : EventArgs
{
    /// <summary>The new item supplied to the constructor.</summary>
    private readonly object _newItem;

    /// <summary>Initializes a new instance of the <see cref="InitializingNewItemEventArgs"/> class.</summary>
    /// <param name="newItem">The new item added to the DataGrid.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical public metadata without synthesized member attributes.")]
    public InitializingNewItemEventArgs(object newItem)
    {
        _newItem = newItem;
    }

    /// <summary>Gets the new item added to the DataGrid's items source.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves the canonical public accessor without CompilerGeneratedAttribute.")]
    public object NewItem
    {
        get => _newItem;
    }
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort AddingNewItemEventArgsParityV1376); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides access to the new item during the AddingNewItem event.</summary>
public class AddingNewItemEventArgs : EventArgs
{
    /// <summary>The new item supplied by the event handler.</summary>
    private object _newItem;

    /// <summary>Gets or sets the item added to the DataGrid's items source.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical public accessors without CompilerGeneratedAttribute.")]
    public object NewItem
    {
        get => _newItem;
        set => _newItem = value;
    }
}

#nullable restore annotations

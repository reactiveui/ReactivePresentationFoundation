// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows;

#nullable disable annotations

/// <summary>Represents a data format by using a format name and numeric ID.</summary>
public sealed class DataFormat
{
    /// <summary>Initializes a new instance of the <see cref="DataFormat"/> class.</summary>
    /// <param name="name">The name for the data format.</param>
    /// <param name="id">The integer ID for the data format.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "The explicit public constructor preserves the canonical WPF metadata.")]
    public DataFormat(string name, int id)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Length == 0)
        {
            throw new ArgumentException(DataFormatResources.DataObject_EmptyFormatNotAllowed);
        }

        Name = name;
        Id = id;
    }

    /// <summary>Gets the name of the data format.</summary>
    public string Name { get; }

    /// <summary>Gets the numeric ID of the data format.</summary>
    public int Id { get; }
}

#nullable restore annotations

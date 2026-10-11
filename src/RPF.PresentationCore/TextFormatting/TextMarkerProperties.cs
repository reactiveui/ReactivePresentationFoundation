// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.13, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Provides the text source and marker offset used for paragraph markers.</summary>
public abstract class TextMarkerProperties
{
    /// <summary>Initializes a new instance of the <see cref="TextMarkerProperties"/> class.</summary>
    protected TextMarkerProperties()
    {
    }

    /// <summary>Gets the distance from the start of the line to the end of the marker symbol.</summary>
    public abstract double Offset
    {
        get;
    }

    /// <summary>Gets the source of text runs used for the marker.</summary>
    public abstract TextSource TextSource
    {
        get;
    }
}

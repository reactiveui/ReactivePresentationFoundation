// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextRun.cs.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Represents a group of characters that share the same character properties.</summary>
[SuppressMessage("Design", "SST2323", Justification = "WPF requires an abstract class with protected construction and abstract property slots; an interface changes that API.")]
public abstract class TextRun
{
    /// <summary>Gets the character buffer reference for this run.</summary>
    public abstract CharacterBufferReference CharacterBufferReference { get; }

    /// <summary>Gets the number of characters in this run.</summary>
    public abstract int Length { get; }

    /// <summary>Gets the properties shared by every character in this run.</summary>
    public abstract TextRunProperties Properties { get; }
}

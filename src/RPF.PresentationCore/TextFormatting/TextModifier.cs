// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextModifier.cs.
namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Represents a text run that modifies properties within its scope.</summary>
/// <remarks>The scope extends to the next matching end-of-segment run or to the next end-of-paragraph run.</remarks>
public abstract class TextModifier : TextRun
{
    /// <summary>Gets the character buffer reference for this modifier.</summary>
    public sealed override CharacterBufferReference CharacterBufferReference => default;

    /// <summary>Gets whether this modifier represents directional embedding.</summary>
    public abstract bool HasDirectionalEmbedding { get; }

    /// <summary>Gets the flow direction for directional embedding.</summary>
    /// <remarks>The formatter ignores this value unless <see cref="HasDirectionalEmbedding"/> is true.</remarks>
    public abstract FlowDirection FlowDirection { get; }

    /// <summary>Modifies the properties of a text run.</summary>
    /// <param name="properties">The properties of a text run or the result of a nested modifier.</param>
    /// <returns>The properties to use for formatting, subject to modification by outer modifiers.</returns>
    public abstract TextRunProperties ModifyProperties(TextRunProperties properties);
}

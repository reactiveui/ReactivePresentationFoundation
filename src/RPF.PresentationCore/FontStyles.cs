// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides standard font styles.</summary>
public static class FontStyles
{
    /// <summary>Defines the canonical italic style code.</summary>
    private const int ItalicStyle = 2;

    /// <summary>Gets the upright style.</summary>
    public static FontStyle Normal => default;

    /// <summary>Gets the italic style.</summary>
    public static FontStyle Italic => new(ItalicStyle);

    /// <summary>Gets the oblique style.</summary>
    public static FontStyle Oblique => new(1);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides shared, frozen standard text decoration collections.</summary>
public static class TextDecorations
{
    /// <summary>Gets the shared underline collection.</summary>
    public static TextDecorationCollection Underline { get; } = Create(TextDecorationLocation.Underline);

    /// <summary>Gets the shared overline collection.</summary>
    public static TextDecorationCollection OverLine { get; } = Create(TextDecorationLocation.OverLine);

    /// <summary>Gets the shared strikethrough collection.</summary>
    public static TextDecorationCollection Strikethrough { get; } = Create(TextDecorationLocation.Strikethrough);

    /// <summary>Gets the shared baseline collection.</summary>
    public static TextDecorationCollection Baseline { get; } = Create(TextDecorationLocation.Baseline);

    /// <summary>Creates a standard immutable decoration graph.</summary>
    /// <param name="location">The standard line location.</param>
    /// <returns>The frozen collection and child.</returns>
    private static TextDecorationCollection Create(TextDecorationLocation location)
    {
        TextDecorationCollection collection = [new TextDecoration { Location = location }];
        collection.Freeze();
        return collection;
    }
}

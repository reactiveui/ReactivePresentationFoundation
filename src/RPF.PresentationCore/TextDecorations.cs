// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides standard text decoration collections.</summary>
public static class TextDecorations
{
    /// <summary>Gets an underline decoration.</summary>
    public static TextDecorationCollection Underline => [new()
    {
        Location = TextDecorationLocation.Underline
    }

    ];

    /// <summary>Gets an overline decoration.</summary>
    public static TextDecorationCollection OverLine => [new()
    {
        Location = TextDecorationLocation.OverLine
    }

    ];

    /// <summary>Gets a strikethrough decoration.</summary>
    public static TextDecorationCollection Strikethrough => [new()
    {
        Location = TextDecorationLocation.Strikethrough
    }

    ];

    /// <summary>Gets a baseline decoration.</summary>
    public static TextDecorationCollection Baseline => [new()
    {
        Location = TextDecorationLocation.Baseline
    }

    ];
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Identifies a clipboard text representation.</summary>
public enum TextDataFormat
{
    /// <summary>Plain text.</summary>
    Text,

    /// <summary>Unicode plain text.</summary>
    UnicodeText,

    /// <summary>Rich Text Format.</summary>
    Rtf,

    /// <summary>HTML fragment.</summary>
    Html,

    /// <summary>Comma-separated values.</summary>
    CommaSeparatedValue,

    /// <summary>XAML document.</summary>
    Xaml,
}

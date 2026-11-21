// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>What a line segment holds.</summary>
internal enum LineSegmentKind
{
    /// <summary>Shaped text.</summary>
    Text,

    /// <summary>A tab character.</summary>
    Tab,

    /// <summary>An embedded object.</summary>
    Embedded,

    /// <summary>A newline inside a character run, or a line or paragraph end run.</summary>
    EndOfLine,

    /// <summary>A hidden run.</summary>
    Hidden,

    /// <summary>The start of a modifier scope.</summary>
    Modifier,

    /// <summary>The end of a modifier scope.</summary>
    EndOfSegment,
}

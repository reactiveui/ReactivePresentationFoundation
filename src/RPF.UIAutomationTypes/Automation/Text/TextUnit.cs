// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation.Text;

/// <summary>Specifies units of text for navigation within a document.</summary>
[ComVisible(true)]
[Guid("A044E5C8-FC20-4747-8CC8-1487F9CBB680")]
public enum TextUnit
{
    /// <summary>A single character.</summary>
    Character = 0,

    /// <summary>A span with a common format specification.</summary>
    Format = 1,

    /// <summary>A single word.</summary>
    Word = 2,

    /// <summary>A single line.</summary>
    Line = 3,

    /// <summary>A single paragraph.</summary>
    Paragraph = 4,

    /// <summary>A document-specific page.</summary>
    Page = 5,

    /// <summary>An entire document.</summary>
    Document = 6,
}

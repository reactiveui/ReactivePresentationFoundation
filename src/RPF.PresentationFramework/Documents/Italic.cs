// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups italic inline content.</summary>
public class Italic : Span
{
    /// <summary>Initializes a new instance of the <see cref = "Italic"/> class.</summary>
    public Italic() => FontStyle = FontStyles.Italic;

    /// <summary>Initializes a new instance of the <see cref = "Italic"/> class.</summary>
    /// <param name = "childInline">The childInline value.</param>
    public Italic(Inline childInline)
        : this() => Inlines.Add(childInline);
}

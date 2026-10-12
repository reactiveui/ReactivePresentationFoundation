// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups underlined inline content.</summary>
public class Underline : Span
{
    /// <summary>Initializes a new instance of the <see cref = "Underline"/> class.</summary>
    public Underline() => TextDecorations = System.Windows.TextDecorations.Underline;

    /// <summary>Initializes a new instance of the <see cref = "Underline"/> class.</summary>
    /// <param name = "childInline">The childInline value.</param>
    public Underline(Inline childInline)
        : this() => Inlines.Add(childInline);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups bold inline content.</summary>
public class Bold : Span
{
    /// <summary>Initializes a new instance of the <see cref = "Bold"/> class.</summary>
    public Bold() => FontWeight = FontWeights.Bold;

    /// <summary>Initializes a new instance of the <see cref = "Bold"/> class.</summary>
    /// <param name = "childInline">The childInline value.</param>
    public Bold(Inline childInline)
        : this() => Inlines.Add(childInline);
}

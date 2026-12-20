// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

/// <content>The anchor as the text of a fixed document, which WPF also gives as a <see cref="TextAnchor"/> with fixed text pointers as its bounds.</content>
public sealed partial class TextAnchor
{
    /// <summary>The anchor in the text of a fixed document that this anchor shows, or null for an anchor in a flow document.</summary>
    private readonly FixedTextAnchor? _fixed;

    /// <summary>Initializes a new instance of the <see cref="TextAnchor"/> class over an anchor in the text of a fixed document.</summary>
    /// <param name="anchor">The anchor of the fixed document.</param>
    internal TextAnchor(FixedTextAnchor anchor)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        _fixed = anchor;
    }

    /// <summary>Gets the anchor in the text of a fixed document that this anchor shows, or null for an anchor in a flow document.</summary>
    internal FixedTextAnchor? Fixed => _fixed;

    /// <summary>Gets the anchor as the public object that WPF resolves it to: a <see cref="TextAnchor"/> for text of a fixed document too.</summary>
    /// <param name="anchor">The resolved anchor.</param>
    /// <param name="previous">The public object given for the anchor before, which is reused when it shows the same anchor.</param>
    /// <returns>The public object.</returns>
    internal static object? ToPublic(object? anchor, object? previous)
    {
        if (anchor is not FixedTextAnchor fixedAnchor)
        {
            return anchor;
        }

        return previous is TextAnchor { _fixed: { } shown } kept && ReferenceEquals(shown, fixedAnchor) ? kept : new TextAnchor(fixedAnchor);
    }
}

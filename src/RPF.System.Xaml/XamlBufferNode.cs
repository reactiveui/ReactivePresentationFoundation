// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Stores a public node, line coordinates, or an end-of-stream marker.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "PSH1005:Implement equality members for structs",
    Justification = "This internal transport record is never compared, hashed, or boxed; payload reference identity is preserved independently.")]
internal readonly struct XamlBufferNode
{
    /// <summary>Initializes a new instance of the <see cref="XamlBufferNode"/> struct.</summary>
    /// <param name="nodeType">The public node kind, or None for a control record.</param>
    /// <param name="data">The node payload.</param>
    /// <param name="isEof">Whether this record marks the end of the stream.</param>
    /// <param name="isLineInfo">Whether this record supplies line coordinates.</param>
    /// <param name="lineNumber">The source line number.</param>
    /// <param name="linePosition">The source line position.</param>
    internal XamlBufferNode(XamlNodeType nodeType = XamlNodeType.None, object data = null, bool isEof = false, bool isLineInfo = false, int lineNumber = 0, int linePosition = 0)
    {
        NodeType = nodeType;
        Data = data;
        IsEof = isEof;
        IsLineInfo = isLineInfo;
        LineNumber = lineNumber;
        LinePosition = linePosition;
    }

    /// <summary>Gets the public node kind.</summary>
    internal XamlNodeType NodeType { get; }

    /// <summary>Gets the payload reference.</summary>
    internal object Data { get; }

    /// <summary>Gets a value indicating whether this is the end of the stream.</summary>
    internal bool IsEof { get; }

    /// <summary>Gets a value indicating whether this is a line record.</summary>
    internal bool IsLineInfo { get; }

    /// <summary>Gets the source line number.</summary>
    internal int LineNumber { get; }

    /// <summary>Gets the source line position.</summary>
    internal int LinePosition { get; }
}

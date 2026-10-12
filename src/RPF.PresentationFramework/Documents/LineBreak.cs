// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Inserts a line break.</summary>
public class LineBreak : Inline
{
    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => [];
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The text of one <see cref="Glyphs"/> element of a fixed page, in markup order.</summary>
/// <param name="Node">The node that identifies the element on its page.</param>
/// <param name="Glyphs">The element.</param>
/// <param name="Text">The Unicode string of the element.</param>
internal sealed record FixedTextRun(FixedNode Node, Glyphs Glyphs, string Text);

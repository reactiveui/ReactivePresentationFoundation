// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextBuilder.cs.
namespace System.Windows.Documents;

/// <summary>The text of one <see cref="Glyphs"/> element of a fixed page, in reading order.</summary>
/// <param name="Node">The node that identifies the element on its page.</param>
/// <param name="Glyphs">The element.</param>
/// <param name="Text">The Unicode string of the element.</param>
/// <param name="Break">What separates the text of the run from the text of the run before it.</param>
/// <param name="Line">The index of the line of the run on its page, in reading order.</param>
/// <param name="Paragraph">The index of the paragraph of the run on its page, in reading order.</param>
internal sealed record FixedTextRun(FixedNode Node, Glyphs Glyphs, string Text, FixedTextBreak Break = FixedTextBreak.Paragraph, int Line = 0, int Paragraph = 0);

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextParagraphCache.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// The result of breaking a paragraph into lines of the least total demerits (internal in WPF, where it wraps a native paragraph
/// breaking session). The lines are re-created with <see cref="TextFormatter.RecreateLine"/>.
/// </summary>
/// <param name="lineLengths">The number of source positions of each line.</param>
internal sealed class TextParagraphCache(IReadOnlyList<int> lineLengths) : IDisposable
{
    /// <summary>Gets the number of source positions of each line, in order.</summary>
    internal IReadOnlyList<int> LineLengths => lineLengths;

    /// <summary>Gets the number of lines.</summary>
    internal int LineCount => lineLengths.Count;

    /// <inheritdoc/>
    public void Dispose()
    {
    }
}

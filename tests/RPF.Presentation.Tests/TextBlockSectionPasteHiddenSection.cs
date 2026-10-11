// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>A custom section with distinct storage for a hidden clipboard-marker member.</summary>
public sealed class TextBlockSectionPasteHiddenSection : Section
{
    /// <summary>Gets or sets a converted custom value independently of the framework Boolean.</summary>
    [TypeConverter(typeof(TextBlockNativeContentConverter))]
    public new string HasTrailingParagraphBreakOnPaste { get; set; } = string.Empty;
}

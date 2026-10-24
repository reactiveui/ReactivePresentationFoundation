// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>A custom root whose hidden Inlines member owns scalar content.</summary>
public sealed class TextBlockNativeContentHiddenTarget : TextBlock
{
    /// <summary>Gets or sets the custom content independently of the base inline collection.</summary>
    [TypeConverter(typeof(TextBlockNativeContentConverter))]
    public new string Inlines { get; set; } = string.Empty;
}

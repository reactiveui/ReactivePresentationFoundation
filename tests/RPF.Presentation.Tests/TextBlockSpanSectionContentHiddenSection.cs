// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>A custom section whose hidden collection-named member stores scalar content.</summary>
public sealed class TextBlockSpanSectionContentHiddenSection : Section
{
    /// <summary>Gets or sets scalar content independently of the base collection.</summary>
    [TypeConverter(typeof(TextBlockNativeContentConverter))]
    public new string Blocks { get; set; } = string.Empty;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Supplies the character properties used when coalescing native formatting.</summary>
public abstract partial class TextElement
{
    /// <summary>Gets known character formatting properties for reset coalescence.</summary>
    internal static IEnumerable<DependencyProperty> ResetFormattingProperties => FormattingProperties;
}

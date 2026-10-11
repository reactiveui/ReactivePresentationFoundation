// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Selects a single text representation during XAML serialization.</summary>
public partial class TextBlock
{
    /// <summary>Determines whether simple local text should be serialized independently of inline content.</summary>
    /// <returns>Whether the local Text value represents nonempty simple content.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeText()
    {
        VerifyAccess();
        var value = ReadLocalValue(TextProperty);
        return !_hasComplexInlineContent && value is not null && !ReferenceEquals(value, DependencyProperty.UnsetValue) && value is not "";
    }

    /// <summary>Determines whether a designer manager should serialize complex inline content.</summary>
    /// <param name="manager">The current designer serialization manager.</param>
    /// <returns>Whether the manager requests object-form complex content.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeInlines(Markup.XamlDesignerSerializationManager? manager)
    {
        VerifyAccess();
        return ShouldSerializeInlines() && manager is not null && manager.XmlWriter is null;
    }

    /// <summary>Prevents ordinary object serialization from materializing and duplicating simple text.</summary>
    /// <returns>Whether inline content already exists.</returns>
    private bool ShouldSerializeInlines() => _hasComplexInlineContent;
}

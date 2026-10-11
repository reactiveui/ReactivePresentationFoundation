// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Declares merge and formatting behavior for a text element class.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class TextElementEditingBehaviorAttribute : Attribute
{
    /// <summary>Stores whether the element can merge.</summary>
    private bool _isMergeable;

    /// <summary>Stores whether the element carries only formatting.</summary>
    private bool _isTypographicOnly;

    /// <summary>Gets or sets whether equivalent adjacent elements may merge. The default is false.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata.")]
    public bool IsMergeable
    {
        get => _isMergeable;
        set => _isMergeable = value;
    }

    /// <summary>Gets or sets whether the element conveys formatting alone. The default is false.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata.")]
    public bool IsTypographicOnly
    {
        get => _isTypographicOnly;
        set => _isTypographicOnly = value;
    }
}

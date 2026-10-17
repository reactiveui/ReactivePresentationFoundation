// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Describes changes to an element's rendered size.</summary>
public class SizeChangedInfo
{
    /// <summary>Links the next pending size change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1401", Justification = "Preserves the canonical internal link field used by layout integration.")]
#pragma warning disable CS0649 // Canonical link is assigned by layout integration.
    internal SizeChangedInfo Next;
#pragma warning restore CS0649

    /// <summary>Stores element.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private UIElement _element;

    /// <summary>Stores previousSize.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private Size _previousSize;

    /// <summary>Stores widthChanged.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private bool _widthChanged;

    /// <summary>Stores heightChanged.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private bool _heightChanged;

    /// <summary>Initializes a new instance of the <see cref="SizeChangedInfo"/> class.</summary>
    /// <param name="element">The element whose size changes.</param>
    /// <param name="previousSize">The previous size.</param>
    /// <param name="widthChanged">Whether width changed.</param>
    /// <param name="heightChanged">Whether height changed.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves canonical explicit getter and constructor metadata.")]
    public SizeChangedInfo(UIElement element, Size previousSize, bool widthChanged, bool heightChanged)
    {
        _element = element;
        _previousSize = previousSize;
        _widthChanged = widthChanged;
        _heightChanged = heightChanged;
    }

    /// <summary>Gets PreviousSize.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public Size PreviousSize => _previousSize;

    /// <summary>Gets NewSize.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public Size NewSize => _element.RenderSize;

    /// <summary>Gets WidthChanged.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public bool WidthChanged => _widthChanged;

    /// <summary>Gets HeightChanged.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public bool HeightChanged => _heightChanged;

    /// <summary>Gets Element.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    internal UIElement Element => _element;

    /// <summary>Accumulates subsequent dimension changes.</summary>
    /// <param name="widthChanged">Whether width changed.</param>
    /// <param name="heightChanged">Whether height changed.</param>
    internal void Update(bool widthChanged, bool heightChanged)
    {
        _widthChanged |= widthChanged;
        _heightChanged |= heightChanged;
    }
}

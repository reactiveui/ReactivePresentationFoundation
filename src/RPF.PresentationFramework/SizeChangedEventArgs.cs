// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides data for a rendered size change event.</summary>
public class SizeChangedEventArgs : RoutedEventArgs
{
    /// <summary>Stores widthChangedBit.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private static byte _widthChangedBit = 0x1;

    /// <summary>Stores heightChangedBit.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private static byte _heightChangedBit = 0x2;

    /// <summary>Stores previousSize.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private Size _previousSize;

    /// <summary>Stores element.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private UIElement _element;

    /// <summary>Stores bits.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private byte _bits;

    /// <summary>Initializes a new instance of the <see cref="SizeChangedEventArgs"/> class.</summary>
    /// <param name="element">The element whose rendered size is read.</param>
    /// <param name="info">The change information.</param>
    internal SizeChangedEventArgs(UIElement element, SizeChangedInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        ArgumentNullException.ThrowIfNull(element);
        _element = element;
        _previousSize = info.PreviousSize;
        if (info.WidthChanged)
        {
            _bits |= _widthChangedBit;
        }

        if (!info.HeightChanged)
        {
            return;
        }

        _bits |= _heightChangedBit;
    }

    /// <summary>Gets PreviousSize.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public Size PreviousSize => _previousSize;

    /// <summary>Gets NewSize.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public Size NewSize => _element.RenderSize;

    /// <summary>Gets WidthChanged.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public bool WidthChanged => (_bits & _widthChangedBit) != 0;

    /// <summary>Gets HeightChanged.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public bool HeightChanged => (_bits & _heightChangedBit) != 0;

    /// <summary>Invokes the typed size change handler.</summary>
    /// <param name="genericHandler">The handler.</param>
    /// <param name="genericTarget">The sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (SizeChangedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

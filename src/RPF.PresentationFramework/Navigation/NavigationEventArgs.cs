// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Windows.Navigation;

/// <summary>Provides data for noncancelable navigation events.</summary>
public class NavigationEventArgs : EventArgs
{
    /// <summary>Stores the value exposed by <see cref="Uri"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private Uri _uri;

    /// <summary>Stores the value exposed by <see cref="Content"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private object _content;

    /// <summary>Stores the value exposed by <see cref="ExtraData"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private object _extraData;

    /// <summary>Stores the value exposed by <see cref="WebResponse"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private System.Net.WebResponse _webResponse;

    /// <summary>Stores the value exposed by <see cref="IsNavigationInitiator"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private bool _isNavigationInitiator;

    /// <summary>Stores the value exposed by <see cref="Navigator"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private object _navigator;

    /// <summary>Initializes a new instance of the <see cref="NavigationEventArgs"/> class.</summary>
    /// <param name="uri">The navigation URI.</param>
    /// <param name="content">The navigated content.</param>
    /// <param name="extraData">The optional navigation data.</param>
    /// <param name="response">The navigation response.</param>
    /// <param name="Navigator">The navigator raising the event.</param>
    /// <param name="isNavigationInitiator">Whether the navigator initiated navigation.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SA1313", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves canonical constructor and property metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1313", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1484", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    internal NavigationEventArgs(Uri uri, object content, object extraData, System.Net.WebResponse response, object Navigator, bool isNavigationInitiator)
    {
        _uri = uri;
        _content = content;
        _extraData = extraData;
        _webResponse = response;
        _navigator = Navigator;
        _isNavigationInitiator = isNavigationInitiator;
    }

    /// <summary>Gets the URI of the navigated content.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public Uri Uri => _uri;

    /// <summary>Gets the root of the navigated content.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public object Content => _content;

    /// <summary>Gets the extra data supplied for navigation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public object ExtraData => _extraData;

    /// <summary>Gets the response associated with navigation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public System.Net.WebResponse WebResponse => _webResponse;

    /// <summary>Gets the navigator that raised the event.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public object Navigator => _navigator;

    /// <summary>Gets whether this navigator initiated navigation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public bool IsNavigationInitiator => _isNavigationInitiator;
}

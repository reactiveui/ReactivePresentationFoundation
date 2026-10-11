// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Net;

#nullable disable

namespace System.Windows.Navigation;

/// <summary>Provides the payload and handling state for a failed navigation.</summary>
public class NavigationFailedEventArgs : EventArgs
{
    /// <summary>Stores the value exposed by <see cref="Uri"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private Uri _uri;

    /// <summary>Stores the value exposed by <see cref="ExtraData"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private object _extraData;

    /// <summary>Stores the value exposed by <see cref="Navigator"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private object _navigator;

    /// <summary>Stores the value exposed by <see cref="WebRequest"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private WebRequest _request;

    /// <summary>Stores the value exposed by <see cref="WebResponse"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private WebResponse _response;

    /// <summary>Stores the value exposed by <see cref="Exception"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private Exception _exception;

    /// <summary>Stores whether a subscriber handled the navigation failure.</summary>
    private bool _handled;

    /// <summary>Initializes a new instance of the <see cref="NavigationFailedEventArgs"/> class.</summary>
    /// <param name="uri">The destination URI.</param>
    /// <param name="extraData">The optional navigation data.</param>
    /// <param name="navigator">The navigator raising the event.</param>
    /// <param name="request">The navigation request.</param>
    /// <param name="response">The navigation response.</param>
    /// <param name="e">The navigation exception.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves canonical constructor and property metadata.")]
    internal NavigationFailedEventArgs(Uri uri, object extraData, object navigator, WebRequest request, WebResponse response, Exception e)
    {
        _uri = uri;
        _extraData = extraData;
        _navigator = navigator;
        _request = request;
        _response = response;
        _exception = e;
    }

    /// <summary>Gets the destination URI.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public Uri Uri => _uri;

    /// <summary>Gets the optional navigation data.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public object ExtraData => _extraData;

    /// <summary>Gets the navigator that raised the event.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public object Navigator => _navigator;

    /// <summary>Gets the request used for navigation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public WebRequest WebRequest => _request;

    /// <summary>Gets the response received during navigation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public WebResponse WebResponse => _response;

    /// <summary>Gets the navigation exception.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public Exception Exception => _exception;

    /// <summary>Gets or sets whether the failure has been handled.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata.")]
    public bool Handled
    {
        get => _handled;
        set => _handled = value;
    }
}

/// <summary>Handles a failed navigation event.</summary>
/// <param name="sender">The event source.</param>
/// <param name="e">The failed navigation data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF delegate name.")]
public delegate void NavigationFailedEventHandler(object sender, NavigationFailedEventArgs e);

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

#nullable disable annotations

/// <summary>Describes a hyperlink navigation request.</summary>
/// <param name="uri">The uri value.</param>
/// <param name="target">The target value.</param>
public class RequestNavigateEventArgs(Uri uri, string target) : RoutedEventArgs
{
    /// <summary>The requested destination.</summary>
    private readonly Uri _uri = uri;

    /// <summary>The requested target.</summary>
    private readonly string _target = target;

    /// <summary>Gets the destination.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "WPF accessors do not have the compiler-generated attributes of auto-properties.")]
    public Uri Uri => _uri;

    /// <summary>Gets the navigation target.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "WPF accessors do not have the compiler-generated attributes of auto-properties.")]
    public string Target => _target;
}

#nullable restore annotations

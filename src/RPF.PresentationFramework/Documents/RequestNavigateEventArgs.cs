// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

/// <summary>Describes a hyperlink navigation request.</summary>
public class RequestNavigateEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref = "RequestNavigateEventArgs"/> class.</summary>
    /// <param name = "uri">The uri value.</param>
    /// <param name = "target">The target value.</param>
    public RequestNavigateEventArgs(Uri uri, string target)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(target);
        Uri = uri;
        Target = target;
    }

    /// <summary>Gets the destination.</summary>
    public Uri Uri { get; }

    /// <summary>Gets the navigation target.</summary>
    public string Target { get; }
}

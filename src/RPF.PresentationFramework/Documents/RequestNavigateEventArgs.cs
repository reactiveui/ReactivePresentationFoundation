// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

#nullable disable annotations

/// <summary>Describes a hyperlink navigation request.</summary>
public class RequestNavigateEventArgs : RoutedEventArgs
{
    /// <summary>The requested destination.</summary>
    private readonly Uri _uri;

    /// <summary>The requested target.</summary>
    private readonly string _target;

    /// <summary>Initializes a new instance of the <see cref="RequestNavigateEventArgs"/> class.</summary>
    /// <param name="uri">The requested destination.</param>
    /// <param name="target">The requested target.</param>
    public RequestNavigateEventArgs(Uri uri, string target)
        : base(Documents.Hyperlink.RequestNavigateEvent)
    {
        _uri = uri;
        _target = target;
    }

    /// <summary>Initializes a new instance of the <see cref="RequestNavigateEventArgs"/> class without a destination or target.</summary>
    protected RequestNavigateEventArgs()
        : base(Documents.Hyperlink.RequestNavigateEvent)
    {
    }

    /// <summary>Gets the destination.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "WPF accessors do not have the compiler-generated attributes of auto-properties.")]
    public Uri Uri => _uri;

    /// <summary>Gets the navigation target.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "WPF accessors do not have the compiler-generated attributes of auto-properties.")]
    public string Target => _target;

    /// <summary>Invokes a navigation request handler.</summary>
    /// <param name="genericHandler">The typed navigation handler.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (RoutedEvent is null)
        {
            throw new InvalidOperationException("RequestNavigateEvent must have associated non-null RoutedEvent.");
        }

        var handler = (RequestNavigateEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations

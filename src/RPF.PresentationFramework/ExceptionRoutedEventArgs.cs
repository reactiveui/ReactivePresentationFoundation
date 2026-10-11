// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable

/// <summary>Describes a bubbling media playback failure.</summary>
public sealed class ExceptionRoutedEventArgs : RoutedEventArgs
{
    /// <summary>The original failure supplied by the media provider.</summary>
    private readonly Exception _errorException;

    /// <summary>Initializes a new instance of the <see cref="ExceptionRoutedEventArgs"/> class.</summary>
    /// <param name="routedEvent">The bubbling failure identity.</param>
    /// <param name="error">The original provider or URI-resolution failure.</param>
    internal ExceptionRoutedEventArgs(RoutedEvent routedEvent, Exception error)
        : base(routedEvent) => _errorException = error;

    /// <summary>Gets the playback failure.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The WPF getter is not compiler-generated.")]
    public Exception ErrorException => _errorException;
}

#nullable restore

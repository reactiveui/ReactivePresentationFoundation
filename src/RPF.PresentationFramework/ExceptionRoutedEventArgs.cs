// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes a bubbling media playback failure.</summary>
public sealed class ExceptionRoutedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ExceptionRoutedEventArgs"/> class.</summary>
    /// <param name="routedEvent">The bubbling failure identity.</param>
    /// <param name="error">The original provider or URI-resolution failure.</param>
    internal ExceptionRoutedEventArgs(RoutedEvent routedEvent, Exception error)
        : base(routedEvent) => ErrorException = error;

    /// <summary>Gets the playback failure.</summary>
    public Exception ErrorException { get; }
}

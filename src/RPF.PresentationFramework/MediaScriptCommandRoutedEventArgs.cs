// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Reports an embedded media command without executing its contents.</summary>
public sealed class MediaScriptCommandRoutedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="MediaScriptCommandRoutedEventArgs"/> class.</summary>
    /// <param name="routedEvent">The bubbling embedded-command identity.</param>
    /// <param name="type">The embedded command type.</param>
    /// <param name="value">The embedded command payload, which is never executed.</param>
    internal MediaScriptCommandRoutedEventArgs(RoutedEvent routedEvent, string type, string value)
        : base(routedEvent)
    {
        ParameterType = type;
        ParameterValue = value;
    }

    /// <summary>Gets the embedded command type.</summary>
    public string ParameterType { get; }

    /// <summary>Gets the embedded command value.</summary>
    public string ParameterValue { get; }
}

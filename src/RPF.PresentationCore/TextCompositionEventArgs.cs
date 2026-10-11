// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes Unicode text committed by the platform.</summary>
public sealed class TextCompositionEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="TextCompositionEventArgs"/> class.</summary>
    /// <param name="text">The committed text.</param>
    public TextCompositionEventArgs(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
    }

    /// <summary>Gets the committed text.</summary>
    public string Text { get; }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides brushes behavior.</summary>
public static partial class Brushes
{
    /// <summary>Gets the transparent.</summary>
    public static SolidColorBrush Transparent => new(Colors.Transparent);

    /// <summary>Gets the white.</summary>
    public static SolidColorBrush White => new(Colors.White);

    /// <summary>Gets the black.</summary>
    public static SolidColorBrush Black => new(Colors.Black);

    /// <summary>Gets the red.</summary>
    public static SolidColorBrush Red => new(Colors.Red);
}

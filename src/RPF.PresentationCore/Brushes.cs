// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides shared immutable solid-color paint resources.</summary>
public sealed partial class Brushes
{
    /// <summary>Caches one dispatcher-independent frozen brush for each shared sRGB color value.</summary>
    private static readonly Collections.Concurrent.ConcurrentDictionary<Color, SolidColorBrush> NamedBrushes = new();

    /// <summary>Initializes a new instance of the <see cref="Brushes"/> class.</summary>
    private Brushes()
    {
    }

    /// <summary>Gets the shared frozen transparent brush.</summary>
    public static SolidColorBrush Transparent => GetFrozenNamed(Colors.Transparent);

    /// <summary>Gets the shared frozen white brush.</summary>
    public static SolidColorBrush White => GetFrozenNamed(Colors.White);

    /// <summary>Gets the shared frozen black brush.</summary>
    public static SolidColorBrush Black => GetFrozenNamed(Colors.Black);

    /// <summary>Gets the shared frozen red brush.</summary>
    public static SolidColorBrush Red => GetFrozenNamed(Colors.Red);

    /// <summary>Resolves a named or packed brush safely even when different dispatchers initialize it concurrently.</summary>
    /// <param name="color">The sRGB color value.</param>
    /// <returns>The dispatcher-independent frozen brush.</returns>
    internal static SolidColorBrush GetFrozenNamed(Color color) => NamedBrushes.GetOrAdd(color, RPF.Presentation.FrozenBrushes.Create);
}

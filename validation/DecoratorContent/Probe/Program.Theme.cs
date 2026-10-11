// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Validation.DecoratorContent;

/// <summary>Observes a real classed dictionary through visible DynamicResource consumers.</summary>
internal static partial class Program
{
    /// <summary>The ordinary shared dictionary resource key.</summary>
    private const string ThemeAccentKey = "ShiftAccent";

    /// <summary>The changed accent's red component.</summary>
    private const byte ChangedAccentRed = 232;

    /// <summary>The changed accent's green component.</summary>
    private const byte ChangedAccentGreen = 168;

    /// <summary>The changed accent's blue component.</summary>
    private const byte ChangedAccentBlue = 140;

    /// <summary>Captures an actual keyed-brush update and independently constructed dictionary isolation.</summary>
    /// <typeparam name="TTheme">The actual dictionary type from the sample or dashboard assembly.</typeparam>
    /// <param name="frame">The arranged real frame using the dynamic resource.</param>
    /// <param name="theme">The exact classed dictionary merged into the real consumer.</param>
    /// <param name="setAccent">The real instance method that replaces its keyed brush.</param>
    /// <param name="getRequests">Reads the actual dictionary override's request count.</param>
    /// <param name="directory">The fresh capture directory.</param>
    /// <param name="prefix">The actual scene name.</param>
    /// <returns>Scalar instance-update and focused raster observations.</returns>
    private static object ObserveThemeUpdate<TTheme>(Border frame, TTheme theme, Action<Color> setAccent, Func<int> getRequests, string directory, string prefix)
        where TTheme : ResourceDictionary, new()
    {
        var original = (SolidColorBrush)theme[ThemeAccentKey];
        var independent = new TTheme();
        var independentAccent = (SolidColorBrush)independent[ThemeAccentKey];
        Require(ReferenceEquals(frame.BorderBrush, original), "The frame does not use its classed dictionary's keyed accent.");
        var before = Path.Combine(directory, $"{prefix}-theme-before.png");
        var after = Path.Combine(directory, $"{prefix}-theme-after.png");
        _ = RasterCapture.Capture(frame, before);
        int changed;
        int consumerRequests;
        try
        {
            var requestsBeforeUpdate = getRequests();
            setAccent(Color.FromRgb(ChangedAccentRed, ChangedAccentGreen, ChangedAccentBlue));
            var consumedBrush = frame.BorderBrush;
            consumerRequests = getRequests() - requestsBeforeUpdate;
            Require(consumerRequests > 0, "The real consumer did not invoke its dictionary's value hook.");
            var replacement = (SolidColorBrush)theme[ThemeAccentKey];
            Require(ReferenceEquals(consumedBrush, replacement) && !ReferenceEquals(replacement, original), "DynamicResource did not resolve the replacement keyed brush.");
            _ = RasterCapture.Capture(frame, after);
            changed = RasterCapture.Compare(before, after);
            Require(changed > 0, "The actual dynamic-resource update produced no focused pixel change.");
            Require(ReferenceEquals(independent[ThemeAccentKey], independentAccent), "Updating one dictionary changed an independent instance.");
        }
        finally
        {
            setAccent(original.Color);
        }

        var restored = (SolidColorBrush)theme[ThemeAccentKey];
        Require(ReferenceEquals(frame.BorderBrush, restored) && restored.Color == original.Color, "The ordinary palette was not restored.");
        return new { changed, consumerRequests, independentUnchanged = true, owner = Environment.CurrentManagedThreadId };
    }
}

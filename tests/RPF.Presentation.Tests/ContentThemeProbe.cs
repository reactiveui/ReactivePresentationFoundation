// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>A content element whose default style key names its own type, which the theme dictionaries of the test assembly style.</summary>
internal sealed class ContentThemeProbe : FrameworkContentElement
{
    /// <summary>The tag the theme style gives the probe while the mouse is over it.</summary>
    internal const string HotTag = "hot";

    /// <summary>Initializes static members of the <see cref="ContentThemeProbe"/> class.</summary>
    static ContentThemeProbe() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ContentThemeProbe), new FrameworkPropertyMetadata(typeof(ContentThemeProbe)));

    /// <summary>Sets whether the mouse is over a content element, as the input system does for the content under the pointer.</summary>
    /// <param name="element">The content element.</param>
    /// <param name="value">Whether the mouse is over the element.</param>
    internal static void PlaceMouse(ContentElement element, bool value) =>
        _ = typeof(ContentElement).GetMethod(nameof(SetMouseOver), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(element, [value]);

    /// <summary>Initializes the probe, which makes it take its theme style.</summary>
    internal void Initialize()
    {
        BeginInit();
        EndInit();
    }

    /// <summary>Sets the default style key.</summary>
    /// <param name="key">The key.</param>
    internal void SetKey(object key) => DefaultStyleKey = key;

    /// <summary>Sets whether the mouse is over the probe, as the input system does for the content under the pointer.</summary>
    /// <param name="value">Whether the mouse is over the probe.</param>
    internal void SetMouseOver(bool value) => PlaceMouse(this, value);
}
#endif

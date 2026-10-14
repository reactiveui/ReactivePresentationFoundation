// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Composes portable theme defaults below application styles and local values.</summary>
internal static class DefaultControlStyle
{
    /// <summary>Stores first-party theme definitions by control type.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, Style> Styles = new();

    /// <summary>Registers default text and optional background brushes.</summary>
    /// <param name="type">The control type.</param>
    /// <param name="foreground">The default text or indicator brush.</param>
    /// <param name="background">The optional default background brush.</param>
    internal static void Register(Type type, Brush foreground, Brush? background = null)
    {
        foreground = foreground.IsFrozen ? foreground : (Brush)foreground.GetAsFrozen();
        background = background?.IsFrozen == true ? background : (Brush?)background?.GetAsFrozen();
        var style = new Style(type);
        style.Setters.Add(new(Control.ForegroundProperty, foreground));
        if (background is not null)
        {
            style.Setters.Add(new(Control.BackgroundProperty, background));
        }

        if (Styles.TryAdd(type, style))
        {
            return;
        }

        throw new InvalidOperationException("Default control styles must be registered only once.");
    }

    /// <summary>Collects the nearest control theme before application setters.</summary>
    /// <param name="type">The styled element type.</param>
    /// <param name="visited">The reusable cycle validation path.</param>
    /// <param name="values">The effective setter values.</param>
    internal static void CollectValues(Type type, HashSet<Style> visited, Dictionary<DependencyProperty, object?> values)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (Styles.TryGetValue(current, out var style))
            {
                style.CollectValues(type, visited, values);
                return;
            }
        }
    }
}

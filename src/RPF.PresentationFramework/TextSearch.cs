// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Supplies attached text and member paths for item searches.</summary>
public sealed partial class TextSearch : DependencyObject
{
    /// <summary>Identifies the explicit searchable text attached to an item.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached("Text", typeof(string), typeof(TextSearch), new(string.Empty));

    /// <summary>Identifies the member path used to search an item control.</summary>
    public static readonly DependencyProperty TextPathProperty = DependencyProperty.RegisterAttached("TextPath", typeof(string), typeof(TextSearch), new(string.Empty));

    /// <summary>Gets explicit search text attached to an item.</summary>
    /// <param name="element">The item.</param>
    /// <returns>The explicit search text.</returns>
    public static string GetText(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string?)element.GetValue(TextProperty) ?? string.Empty;
    }

    /// <summary>Sets explicit search text attached to an item.</summary>
    /// <param name="element">The item.</param>
    /// <param name="text">The searchable text.</param>
    public static void SetText(DependencyObject element, string text)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TextProperty, text);
    }

    /// <summary>Gets the member path attached to an item control.</summary>
    /// <param name="element">The item control.</param>
    /// <returns>The member path.</returns>
    public static string GetTextPath(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string?)element.GetValue(TextPathProperty) ?? string.Empty;
    }

    /// <summary>Sets the member path attached to an item control.</summary>
    /// <param name="element">The item control.</param>
    /// <param name="path">The member path.</param>
    public static void SetTextPath(DependencyObject element, string path)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TextPathProperty, path);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the attached localization attributes and comments that describe how an element's text is localized.</summary>
public static class Localization
{
    /// <summary>Identifies the attached property that holds the localization attributes of an element.</summary>
    public static readonly DependencyProperty AttributesProperty = DependencyProperty.RegisterAttached(
        "Attributes",
        typeof(string),
        typeof(Localization),
        new(null));

    /// <summary>Identifies the attached property that holds the localization comments of an element.</summary>
    public static readonly DependencyProperty CommentsProperty = DependencyProperty.RegisterAttached(
        "Comments",
        typeof(string),
        typeof(Localization),
        new(null));

    /// <summary>Gets the localization attributes of an element.</summary>
    /// <param name="element">The element to read. It must be a <see cref="DependencyObject"/>.</param>
    /// <returns>The localization attributes.</returns>
    public static string GetAttributes(object element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)((DependencyObject)element).GetValue(AttributesProperty);
    }

    /// <summary>Gets the localization comments of an element.</summary>
    /// <param name="element">The element to read. It must be a <see cref="DependencyObject"/>.</param>
    /// <returns>The localization comments.</returns>
    public static string GetComments(object element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)((DependencyObject)element).GetValue(CommentsProperty);
    }

    /// <summary>Sets the localization attributes of an element.</summary>
    /// <param name="element">The element to change. It must be a <see cref="DependencyObject"/>.</param>
    /// <param name="attributes">The localization attributes.</param>
    public static void SetAttributes(object element, string attributes)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((DependencyObject)element).SetValue(AttributesProperty, attributes);
    }

    /// <summary>Sets the localization comments of an element.</summary>
    /// <param name="element">The element to change. It must be a <see cref="DependencyObject"/>.</param>
    /// <param name="comments">The localization comments.</param>
    public static void SetComments(object element, string comments)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((DependencyObject)element).SetValue(CommentsProperty, comments);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Helper.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Finds the expander that a template of a group item contains.</summary>
public partial class GroupItem
{
    /// <summary>Gets the expander that the template of the group item created, or null when the template has none.</summary>
    internal Expander? Expander => FindTemplatedDescendant<Expander>(this, this);

    /// <summary>Searches the elements that a template created, depth first, for an element of a type.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="searchStart">The element whose visual children are searched.</param>
    /// <param name="templatedParent">The element whose template created the elements that are searched.</param>
    /// <returns>The first element of the type, or null.</returns>
    private static T? FindTemplatedDescendant<T>(FrameworkElement searchStart, FrameworkElement templatedParent)
        where T : FrameworkElement
    {
        var count = VisualTreeHelper.GetChildrenCount(searchStart);
        for (var index = 0; index < count; index++)
        {
            if (VisualTreeHelper.GetChild(searchStart, index) is not FrameworkElement descendant || !ReferenceEquals(descendant.TemplatedParent, templatedParent))
            {
                continue;
            }

            if (TryMatch(descendant, templatedParent, out T? found))
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds the element itself or an element below it that a template created.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="descendant">The element that the template created.</param>
    /// <param name="templatedParent">The element whose template created it.</param>
    /// <param name="found">Receives the match.</param>
    /// <returns>True when a match was found.</returns>
    private static bool TryMatch<T>(FrameworkElement descendant, FrameworkElement templatedParent, out T? found)
        where T : FrameworkElement
    {
        found = descendant as T ?? FindTemplatedDescendant<T>(descendant, templatedParent);
        return found is not null;
    }
}

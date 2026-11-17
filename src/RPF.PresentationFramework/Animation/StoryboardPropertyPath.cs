// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;

namespace System.Windows.Media.Animation;

/// <summary>
/// Resolves the property path of an animation that reaches a property of an object the target holds, such as
/// <c>(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleX)</c>, as the animation targeting of WPF does.
/// </summary>
internal static class StoryboardPropertyPath
{
    /// <summary>Walks a property path to the object that owns the animated property.</summary>
    /// <param name="propertyPath">The property path of the animation.</param>
    /// <param name="target">The target element, which the first step of the path starts from.</param>
    /// <param name="owner">The object that owns the animated property.</param>
    /// <returns>The animated property, or null when the path does not resolve.</returns>
    internal static DependencyProperty? Resolve(PropertyPath propertyPath, DependencyObject target, out DependencyObject owner)
    {
        owner = target;
        var path = propertyPath.Path;
        var position = 0;
        while (position < path.Length)
        {
            if (path[position] == '.')
            {
                position++;
                continue;
            }

            if (!TryReadStep(path, ref position, out var name, out var index))
            {
                return null;
            }

            var property = FindProperty(propertyPath, name, owner);
            if (property is null || position >= path.Length)
            {
                return property;
            }

            if (!TryStep(owner, property, index, out var next))
            {
                return null;
            }

            owner = next;
        }

        return null;
    }

    /// <summary>Tells whether a path has more than one step, so that it reaches into an object the target holds.</summary>
    /// <param name="path">The path text.</param>
    /// <returns>Whether the path reaches into a nested object.</returns>
    internal static bool IsNested(string path) => path.Contains(").", StringComparison.Ordinal) || path.Contains(")[", StringComparison.Ordinal);

    /// <summary>Reads one parenthesized step and its optional index.</summary>
    /// <param name="path">The path text.</param>
    /// <param name="position">The position in the text, advanced past the step.</param>
    /// <param name="name">The text inside the parentheses.</param>
    /// <param name="index">The index after the step, or minus one.</param>
    /// <returns>Whether a step was read.</returns>
    private static bool TryReadStep(string path, ref int position, out string name, out int index)
    {
        name = string.Empty;
        index = -1;
        if (path[position] != '(')
        {
            return false;
        }

        var close = path.IndexOf(')', position);
        if (close < 0)
        {
            return false;
        }

        name = path[(position + 1)..close];
        position = close + 1;
        if (position >= path.Length || path[position] != '[')
        {
            return true;
        }

        var end = path.IndexOf(']', position);
        if (end < 0 || !int.TryParse(path.AsSpan(position + 1, end - position - 1), NumberStyles.None, CultureInfo.InvariantCulture, out index))
        {
            return false;
        }

        position = end + 1;
        return true;
    }

    /// <summary>Finds the property a step names on an object, from the number of a path parameter or from the name after the owner type.</summary>
    /// <param name="propertyPath">The property path.</param>
    /// <param name="name">The text inside the parentheses.</param>
    /// <param name="owner">The object that holds the property.</param>
    /// <returns>The property, or null.</returns>
    private static DependencyProperty? FindProperty(PropertyPath propertyPath, string name, DependencyObject owner)
    {
        if (int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var parameter))
        {
            return parameter < propertyPath.PathParameters.Count ? propertyPath.PathParameters[parameter] as DependencyProperty : null;
        }

        var dot = name.LastIndexOf('.');
        return DependencyProperty.FromName(dot < 0 ? name : name[(dot + 1)..], owner.GetType());
    }

    /// <summary>Reads the object a step leads to.</summary>
    /// <param name="owner">The object that holds the property.</param>
    /// <param name="property">The property.</param>
    /// <param name="index">The index into the value, or minus one.</param>
    /// <param name="next">The object the step leads to.</param>
    /// <returns>Whether the step leads to a dependency object.</returns>
    private static bool TryStep(DependencyObject owner, DependencyProperty property, int index, out DependencyObject next)
    {
        var value = owner.GetValue(property);
        if (index >= 0 && value is IList { } list && index < list.Count)
        {
            value = list[index];
        }

        next = value as DependencyObject ?? owner;
        return value is DependencyObject;
    }
}

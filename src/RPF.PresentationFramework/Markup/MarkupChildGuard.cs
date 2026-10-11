// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Validates markup children for elements that accept a single typed child.</summary>
internal static class MarkupChildGuard
{
    /// <summary>Rejects text other than white space for an element that has no text content.</summary>
    /// <param name="owner">The element receiving the text.</param>
    /// <param name="text">The text supplied by markup.</param>
    internal static void ThrowIfNotWhiteSpace(object owner, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character))
            {
                throw new ArgumentException($"'{owner.GetType().Name}' object cannot have text content.", nameof(text));
            }
        }
    }

    /// <summary>Returns a child of the required type or rejects the supplied value.</summary>
    /// <typeparam name="T">The required child type.</typeparam>
    /// <param name="value">The child supplied by markup.</param>
    /// <returns>The typed child.</returns>
    internal static T Require<T>(object value)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(value);
        return value as T
            ?? throw new ArgumentException($"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(T)}'.", nameof(value));
    }

    /// <summary>Rejects a second child for an element that accepts only one.</summary>
    /// <param name="owner">The element receiving the child.</param>
    /// <param name="existing">The child the element already has, if any.</param>
    /// <param name="value">The child supplied by markup.</param>
    internal static void ThrowIfOccupied(object owner, object? existing, object value)
    {
        if (existing is null)
        {
            return;
        }

        throw new ArgumentException($"'{owner.GetType()}' already has a child and cannot add '{value.GetType()}'. '{owner.GetType()}' can accept only one child.", nameof(value));
    }
}

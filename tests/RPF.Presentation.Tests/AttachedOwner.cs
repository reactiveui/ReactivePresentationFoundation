// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>An owner for an attached dependency property with throwing CLR accessors.</summary>
public static class AttachedOwner
{
    /// <summary>Identifies the attached dependency property.</summary>
    public static readonly DependencyProperty AttachedValueProperty = DependencyProperty.RegisterAttached(
        AttachedValueName,
        typeof(string),
        typeof(AttachedOwner),
        new(DefaultAttachedValue));

    /// <summary>The attached dependency property name.</summary>
    internal const string AttachedValueName = "AttachedValue";

    /// <summary>The default value of the attached dependency property.</summary>
    private const string DefaultAttachedValue = WpfSchemaMemberTests.EmptyString;

    /// <summary>Gets the attached value through dependency-object storage.</summary>
    /// <param name="target">The object carrying the value.</param>
    /// <returns>The attached value.</returns>
    public static string GetAttachedValue(DependencyObject target)
    {
        _ = target;
        throw new InvalidOperationException("The attached CLR getter must not be used.");
    }

    /// <summary>Sets the attached value through dependency-object storage.</summary>
    /// <param name="target">The object carrying the value.</param>
    /// <param name="value">The value to assign.</param>
    public static void SetAttachedValue(DependencyObject target, string value)
    {
        _ = target;
        _ = value;
        throw new InvalidOperationException("The attached CLR setter must not be used.");
    }
}

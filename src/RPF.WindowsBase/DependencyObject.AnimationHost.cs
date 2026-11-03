// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the access checks and effective-value entry points that animation layers use.</summary>
public partial class DependencyObject
{
    /// <summary>Begins a write phase on behalf of an animation layer owned by this object.</summary>
    internal virtual void WriteAnimationPreamble() => ReadAnimationPreamble();

    /// <summary>Begins a read phase on behalf of an animation layer owned by this object.</summary>
    internal virtual void ReadAnimationPreamble() => VerifyAccess();

    /// <summary>Completes a write phase on behalf of an animation layer owned by this object.</summary>
    internal virtual void WriteAnimationPostscript() => WriteAnimationPreamble();

    /// <summary>Invalidates the effective value of a property on behalf of an animation layer.</summary>
    /// <param name="property">The property.</param>
    internal void InvalidateAnimatedEffectiveValue(DependencyProperty property) => InvalidateEffectiveValue(property);

    /// <summary>Reads the base value of a property on behalf of an animation layer.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The base value.</returns>
    internal object? GetBaseValueForAnimation(DependencyProperty property) => GetBaseValue(property);
}

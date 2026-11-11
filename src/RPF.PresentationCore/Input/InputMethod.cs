// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides input-method attached-property storage. Native input-method services are not yet implemented.</summary>
public class InputMethod : DispatcherObject
{
    /// <summary>Identifies the input scope attached property.</summary>
    public static readonly DependencyProperty InputScopeProperty = DependencyProperty.RegisterAttached(
        nameof(InputScope),
        typeof(InputScope),
        typeof(InputMethod),
        new(null));

    /// <summary>Identifies the attached property that enables the input method.</summary>
    public static readonly DependencyProperty IsInputMethodEnabledProperty = DependencyProperty.RegisterAttached(
        "IsInputMethodEnabled",
        typeof(bool),
        typeof(InputMethod),
        new(true));

    /// <summary>Initializes a new instance of the <see cref="InputMethod"/> class.</summary>
    internal InputMethod()
    {
    }

    /// <summary>Gets the suggested input scope for a dependency object.</summary>
    /// <param name="target">The input scope owner.</param>
    /// <returns>The effective scope, or null.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static InputScope GetInputScope(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (InputScope)target.GetValue(InputScopeProperty);
    }

    /// <summary>Sets the suggested input scope for a dependency object.</summary>
    /// <param name="target">The input scope owner.</param>
    /// <param name="value">The scope, or null.</param>
    public static void SetInputScope(DependencyObject target, InputScope value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(InputScopeProperty, value);
    }

    /// <summary>Gets whether the input method is enabled for an element.</summary>
    /// <param name="target">The element.</param>
    /// <returns>Whether the input method is enabled.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsInputMethodEnabled(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (bool)target.GetValue(IsInputMethodEnabledProperty);
    }

    /// <summary>Sets whether the input method is enabled for an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="value">Whether the input method is enabled.</param>
    public static void SetIsInputMethodEnabled(DependencyObject target, bool value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(IsInputMethodEnabledProperty, value);
    }
}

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
}

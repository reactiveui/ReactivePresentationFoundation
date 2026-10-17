// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Attaches, retrieves and retires real dependency-property binding expressions.</summary>
public static class BindingOperations
{
    /// <summary>Attaches a supported binding to a dependency-property target.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active expression.</returns>
    public static BindingExpressionBase SetBinding(DependencyObject target, DependencyProperty dp, BindingBase binding)
    {
        ArgumentNullException.ThrowIfNull(dp);
        ArgumentNullException.ThrowIfNull(binding);
        var owner = GetTarget(target);
        if (owner is FrameworkElement element)
        {
            return element.SetBinding(dp, binding);
        }

        if (owner is Freezable || binding is not Binding { Mode: var mode, Source: { } source } single ||
            mode is not (BindingMode.OneTime or BindingMode.OneWay) || !string.IsNullOrEmpty(single.ElementName) || single.RelativeSource is not null)
        {
            throw new NotSupportedException("Nonvisual binding targets currently support a nonnull explicit Source and OneTime or OneWay mode only.");
        }

        var path = single.Path?.Path ?? string.Empty;
        var expression = new BindingExpression(owner, dp, single, source, path, mode);
        owner.AttachLocalExpression(dp, expression);
        return expression;
    }

    /// <summary>Attaches a binding using the named-property RPF extension.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="property">The target CLR property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active single-source expression.</returns>
    public static BindingExpression SetBinding(FrameworkElement target, string property, Binding binding)
    {
        ArgumentNullException.ThrowIfNull(target);
        return target.SetBinding(property, binding);
    }

    /// <summary>Gets the single-source expression installed on a dependency property.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed expression, if present.</returns>
    public static BindingExpression? GetBindingExpression(DependencyObject target, DependencyProperty dp) =>
        GetTarget(target) is FrameworkElement element ? element.GetBindingExpression(dp) : target.GetLocalExpression(dp) as BindingExpression;

    /// <summary>Detaches an expression from a dependency-property target.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    public static void ClearBinding(DependencyObject target, DependencyProperty dp)
    {
        if (GetTarget(target) is FrameworkElement element)
        {
            element.ClearBinding(dp);
        }
        else if (target.GetLocalExpression(dp) is BindingExpressionBase)
        {
            target.ClearLocalExpression(dp);
        }
    }

    /// <summary>Gets the installed expression through its common contract.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed expression, if present.</returns>
    public static BindingExpressionBase? GetBindingExpressionBase(DependencyObject target, DependencyProperty dp) => GetBindingExpression(target, dp);

    /// <summary>Gets the definition retained by an installed expression.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed definition, if present.</returns>
    public static BindingBase? GetBindingBase(DependencyObject target, DependencyProperty dp) => GetBindingExpressionBase(target, dp)?.ParentBindingBase;

    /// <summary>Gets the single-source definition retained by an installed expression.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed single-source definition, if present.</returns>
    public static Binding? GetBinding(DependencyObject target, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        return GetBindingBase(target, dp) as Binding;
    }

    /// <summary>Determines whether a dependency property has an installed binding.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>Whether an installed binding definition is present.</returns>
    public static bool IsDataBound(DependencyObject target, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        return GetBindingBase(target, dp) is not null;
    }

    /// <summary>Resolves the source-context owner supported by this binding engine.</summary>
    /// <param name="target">The target object.</param>
    /// <returns>The target element.</returns>
    private static DependencyObject GetTarget(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.VerifyAccess();
        return target;
    }
}

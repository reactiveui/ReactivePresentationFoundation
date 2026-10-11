// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Exposes dependency-property binding operations for framework content.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Gets the single-source expression installed on the property.</summary>
    /// <param name="dp">The target property.</param>
    /// <returns>The expression, or null when no single-source binding is installed.</returns>
#nullable disable annotations
    public Data.BindingExpression GetBindingExpression(DependencyProperty dp) => Data.BindingOperations.GetBindingExpression(this, dp);

    /// <summary>Attaches a supported binding definition to the property.</summary>
    /// <param name="dp">The target property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The installed expression.</returns>
    public Data.BindingExpressionBase SetBinding(DependencyProperty dp, Data.BindingBase binding) => Data.BindingOperations.SetBinding(this, dp, binding);

    /// <summary>Creates and attaches a single-source binding using a property path.</summary>
    /// <param name="dp">The target property.</param>
    /// <param name="path">The source path, or null to select the source object.</param>
    /// <returns>The installed expression.</returns>
    public Data.BindingExpression SetBinding(DependencyProperty dp, string path)
#nullable restore annotations
        => (Data.BindingExpression)SetBinding(dp, new Data.Binding(path ?? string.Empty));
}

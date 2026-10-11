// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpression.cs.
namespace System.Windows.Data;

/// <content>Provides the single-source expression role owned by a multi-binding.</content>
public sealed partial class BindingExpression
{
    /// <summary>Stores the multi-binding that owns this child; null for every other expression.</summary>
    private readonly MultiBindingExpression? _multiOwner;

    /// <summary>Stores the role that coordinates this child with its multi-binding; null for every other expression and until <see cref="CreateMultiChild"/> runs.</summary>
    private MultiBindingExpression.MultiBindingChild? _multiChild;

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class as a child of a multi-binding.</summary>
    /// <param name="target">The binding target of the multi-binding.</param>
    /// <param name="property">The shared target property.</param>
    /// <param name="binding">The child definition.</param>
    /// <param name="owner">The multi-binding expression that owns the child.</param>
    internal BindingExpression(DependencyObject target, DependencyProperty property, Binding binding, MultiBindingExpression owner)
        : base(target, property, binding)
    {
        var metadata = property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata;
        var defaultMode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        _mode = binding.Mode == BindingMode.Default ? defaultMode : binding.Mode;
        _trigger = ResolveNonvisualTrigger(target, property, binding);
        _multiOwner = owner;
        _source = null!;
    }

    /// <summary>Gets the multi-binding role of this expression, or null when the expression is not a child of a multi-binding.</summary>
    internal MultiBindingExpression.MultiBindingChild? MultiChild => _multiChild;

    /// <summary>Creates the role that coordinates this child with its multi-binding and shares its source observer.</summary>
    /// <returns>The role.</returns>
    internal MultiBindingExpression.MultiBindingChild CreateMultiChild()
    {
        var child = new MultiBindingExpression.MultiBindingChild(_multiOwner!, this, Target, TargetProperty!, ParentBinding);
        _multiChild = child;
        _source = child.Source;
        return child;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <content>Coordinates inherited binding-group ownership and membership.</content>
public partial class FrameworkElement
{
    /// <summary>Reconciles owner identity and local expression membership after an inherited group changes.</summary>
    /// <param name="dependencyObject">The element whose effective group changed.</param>
    /// <param name="args">The effective group change.</param>
    private static void OnBindingGroupChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        var element = (FrameworkElement)dependencyObject;
        if (args.OldValue is Data.BindingGroup previous)
        {
            previous.DetachOwner(element);
        }

        if (element.HasLocalValue(BindingGroupProperty) && args.NewValue is Data.BindingGroup current)
        {
            current.AttachOwner(element);
        }

        element.RefreshBindingGroupMembership();
    }

    /// <summary>Reevaluates every local binding against the element's effective group.</summary>
    private void RefreshBindingGroupMembership()
    {
        if (_bindings.Count == 0)
        {
            return;
        }

        BindingSnapshot local = default;
        Span<Data.BindingExpressionBase?> snapshot = _bindings.Count <= BindingSnapshotCapacity ? local : new Data.BindingExpressionBase?[_bindings.Count];
        var count = 0;
        foreach (var expression in _bindings.Values)
        {
            if (expression is not null)
            {
                snapshot[count] = expression;
                count++;
            }
        }

        foreach (var expression in snapshot[..count])
        {
            expression?.RefreshBindingGroupMembership();
        }
    }
}

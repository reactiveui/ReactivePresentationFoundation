// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Maintains effective Freezable child ownership across reentrant context callbacks.</summary>
public partial class DependencyObject
{
    /// <summary>Reconciles child links with the final value after reentrant callbacks.</summary>
    /// <param name="property">The committed identity.</param>
    /// <param name="publication">The authority retained across the callback-bearing owner getter.</param>
    private void SynchronizeFreezableChild(DependencyProperty property, in ValuePublication publication)
    {
        var value = GetValue(property);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        SynchronizeFreezableChild(property, value);
    }

    /// <summary>Establishes ownership before observers can mutate an already committed child.</summary>
    /// <param name="property">The pending identity.</param>
    /// <param name="value">The value about to become effective.</param>
    private void SynchronizeFreezableChild(DependencyProperty property, object? value)
    {
        RetireAssignedFactoryDefault(property, value);
        var current = value as Freezable;
        var previous = _freezableChildren?.GetValueOrDefault(property);
        if (ReferenceEquals(previous, current))
        {
            return;
        }

        var transfer = new object();
        _freezableChildTransfers ??= [];
        _freezableChildTransfers[property] = transfer;
        StoreFreezableChild(property, current);

        try
        {
            _ = RemoveSelfAsInheritanceContext(previous, property);
            if (ReferenceEquals(_freezableChildTransfers.GetValueOrDefault(property), transfer) && current?.IsFrozen == false)
            {
                _ = ProvideSelfAsInheritanceContext(current, property);
            }
        }
        finally
        {
            if (ReferenceEquals(_freezableChildTransfers.GetValueOrDefault(property), transfer))
            {
                _ = _freezableChildTransfers.Remove(property);
            }
        }
    }

    /// <summary>Records the committed mutable child before context callbacks run.</summary>
    /// <param name="property">The ownership property.</param>
    /// <param name="current">The current effective child.</param>
    private void StoreFreezableChild(DependencyProperty property, Freezable? current)
    {
        if (current?.IsFrozen != false)
        {
            _ = _freezableChildren?.Remove(property);
        }
        else
        {
            _freezableChildren ??= [];
            _freezableChildren[property] = current;
        }
    }
}

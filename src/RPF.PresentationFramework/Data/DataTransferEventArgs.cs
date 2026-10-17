// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Provides data for a binding data transfer event.</summary>
public class DataTransferEventArgs : RoutedEventArgs
{
    /// <summary>Stores the binding target.</summary>
    private readonly DependencyObject _targetObject;

    /// <summary>Stores the binding target property.</summary>
    private readonly DependencyProperty _dp;

    /// <summary>Initializes a new instance of the <see cref="DataTransferEventArgs"/> class.</summary>
    /// <param name="targetObject">The binding target.</param>
    /// <param name="dp">The binding target property.</param>
    internal DataTransferEventArgs(DependencyObject targetObject, DependencyProperty dp)
    {
        _targetObject = targetObject;
        _dp = dp;
    }

    /// <summary>Gets the binding target.</summary>
    public DependencyObject TargetObject => _targetObject;

    /// <summary>Gets the binding target property.</summary>
    public DependencyProperty Property => _dp;

    /// <summary>Invokes the data transfer handler.</summary>
    /// <param name="genericHandler">The handler delegate.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<DataTransferEventArgs>)genericHandler;
        handler(genericTarget, this);
    }
}

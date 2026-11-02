// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes an input item before it is routed, and allows the item to be cancelled.</summary>
public sealed class PreProcessInputEventArgs : ProcessInputEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="PreProcessInputEventArgs"/> class.</summary>
    /// <param name="inputManager">The input manager that is processing the item.</param>
    /// <param name="stagingItem">The staged item being processed.</param>
    internal PreProcessInputEventArgs(InputManager inputManager, StagingAreaInputItem stagingItem)
        : base(inputManager, stagingItem)
    {
    }

    /// <summary>Gets whether the item has been cancelled and will not be routed.</summary>
    public bool Canceled { get; private set; }

    /// <summary>Cancels the item so that it is not routed.</summary>
    public void Cancel() => Canceled = true;
}

/// <summary>Represents a method that receives an input item before it is routed.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The pre-processing data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF PreProcessInputEventHandler delegate name.")]
public delegate void PreProcessInputEventHandler(object sender, PreProcessInputEventArgs e);

#nullable restore annotations

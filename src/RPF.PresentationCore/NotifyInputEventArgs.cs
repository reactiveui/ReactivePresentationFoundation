// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes an input item that the input manager is notifying observers about.</summary>
public class NotifyInputEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="NotifyInputEventArgs"/> class.</summary>
    /// <param name="inputManager">The input manager that is processing the item.</param>
    /// <param name="stagingItem">The staged item being notified.</param>
    internal NotifyInputEventArgs(InputManager inputManager, StagingAreaInputItem stagingItem)
    {
        InputManager = inputManager;
        StagingItem = stagingItem;
    }

    /// <summary>Gets the input manager that is processing the item.</summary>
    public InputManager InputManager { get; }

    /// <summary>Gets the staged item being notified.</summary>
    public StagingAreaInputItem StagingItem { get; }
}

/// <summary>Represents a method that receives input pipeline notifications.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The notification data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF NotifyInputEventHandler delegate name.")]
public delegate void NotifyInputEventHandler(object sender, NotifyInputEventArgs e);

#nullable restore annotations

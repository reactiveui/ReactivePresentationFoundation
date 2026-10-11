// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the common device and timestamp state for routed input.</summary>
public class InputEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="InputEventArgs"/> class.</summary>
    /// <param name="inputDevice">The device that produced the input.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    public InputEventArgs(InputDevice inputDevice, int timestamp)
    {
        ArgumentNullException.ThrowIfNull(inputDevice);
        Device = inputDevice;
        Timestamp = timestamp;
    }

    /// <summary>Gets the device that produced this input.</summary>
    public InputDevice Device { get; }

    /// <summary>Gets the platform input timestamp.</summary>
    public int Timestamp { get; }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is InputEventHandler handler)
        {
            handler(genericTarget, this);
            return;
        }

        base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>Represents a handler for common routed input.</summary>
/// <param name="sender">The current route element.</param>
/// <param name="e">The routed input data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The canonical WPF contract requires the InputEventHandler delegate name.")]
public delegate void InputEventHandler(object sender, InputEventArgs e);

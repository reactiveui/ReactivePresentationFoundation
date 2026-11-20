// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes a button on a stylus device.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "Preserves the canonical public WPF StylusButton.Guid member name.")]
public class StylusButton
{
    /// <summary>Initializes a new instance of the <see cref="StylusButton"/> class.</summary>
    /// <param name="stylusDevice">The stylus that owns the button.</param>
    /// <param name="name">The button name.</param>
    /// <param name="buttonGuid">The button identifier.</param>
    /// <param name="stylusButtonState">The button state.</param>
    internal StylusButton(StylusDevice stylusDevice, string name, Guid buttonGuid, StylusButtonState stylusButtonState)
    {
        StylusDevice = stylusDevice;
        Name = name;
        Guid = buttonGuid;
        StylusButtonState = stylusButtonState;
    }

    /// <summary>Gets the button identifier.</summary>
    public Guid Guid { get; }

    /// <summary>Gets the button name.</summary>
    public string Name { get; }

    /// <summary>Gets the button state.</summary>
    public StylusButtonState StylusButtonState { get; internal set; }

    /// <summary>Gets the stylus that owns the button.</summary>
    public StylusDevice StylusDevice { get; internal set; }

    /// <summary>Returns the button name.</summary>
    /// <returns>The button name.</returns>
    public override string ToString() => Name;
}

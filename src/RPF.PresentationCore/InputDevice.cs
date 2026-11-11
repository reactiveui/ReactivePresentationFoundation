// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the dispatcher-affine base for portable input devices.</summary>
public abstract class InputDevice : Threading.DispatcherObject
{
    /// <summary>Initializes a new instance of the <see cref="InputDevice"/> class.</summary>
    protected InputDevice()
    {
    }

    /// <summary>Gets the input element currently targeted by this device.</summary>
    public abstract IInputElement? Target { get; }

    /// <summary>Gets the presentation source that is currently receiving this device's input.</summary>
    public abstract PresentationSource? ActiveSource { get; }
}

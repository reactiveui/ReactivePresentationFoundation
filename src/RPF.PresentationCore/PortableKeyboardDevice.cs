// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Exposes the managed keyboard state through the WPF device contract.</summary>
internal sealed class PortableKeyboardDevice : KeyboardDevice
{
    /// <inheritdoc/>
    public override IInputElement? Target => FocusedElement;

    /// <inheritdoc/>
    public override IInputElement? FocusedElement
    {
        get
        {
            VerifyAccess();
            return Keyboard.FocusedElement;
        }
    }

    /// <inheritdoc/>
    public override ModifierKeys Modifiers
    {
        get
        {
            VerifyAccess();
            return Keyboard.Modifiers;
        }
    }
}

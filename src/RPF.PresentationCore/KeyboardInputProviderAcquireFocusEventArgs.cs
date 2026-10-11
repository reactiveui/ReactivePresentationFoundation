// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides data for an input provider's keyboard focus acquisition notification.</summary>
public class KeyboardInputProviderAcquireFocusEventArgs : KeyboardEventArgs
{
    /// <summary>Stores whether the input provider acquired keyboard focus.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical WPF mutable private field shape.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical WPF mutable private field shape.")]
    private bool _focusAcquired;

    /// <summary>Initializes a new instance of the <see cref="KeyboardInputProviderAcquireFocusEventArgs"/> class.</summary>
    /// <param name="keyboard">The keyboard device associated with the notification.</param>
    /// <param name="timestamp">The timestamp for the notification.</param>
    /// <param name="focusAcquired">Whether the input provider acquired keyboard focus.</param>
    public KeyboardInputProviderAcquireFocusEventArgs(KeyboardDevice keyboard, int timestamp, bool focusAcquired)
        : base(keyboard, timestamp)
    {
        _focusAcquired = focusAcquired;
    }

    /// <summary>Gets a value indicating whether the input provider acquired keyboard focus.</summary>
    public bool FocusAcquired => _focusAcquired;

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (KeyboardInputProviderAcquireFocusEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations

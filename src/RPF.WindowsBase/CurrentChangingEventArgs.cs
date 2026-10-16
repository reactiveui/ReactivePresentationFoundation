// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.ComponentModel;

/// <summary>Provides the cancellation state for an impending current-item change.</summary>
public class CurrentChangingEventArgs : EventArgs
{
    /// <summary>Whether cancellation is permitted for this event.</summary>
    private readonly bool _isCancelable;

    /// <summary>Whether a handler requested cancellation.</summary>
    private bool _cancel;

    /// <summary>Initializes a new instance of the <see cref="CurrentChangingEventArgs"/> class that permits cancellation.</summary>
    public CurrentChangingEventArgs()
        : this(true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CurrentChangingEventArgs"/> class with the specified cancellation capability.</summary>
    /// <param name="isCancelable">Whether the change can be canceled.</param>
    public CurrentChangingEventArgs(bool isCancelable) => _isCancelable = isCancelable;

    /// <summary>Gets or sets whether the current-item change should be canceled.</summary>
    /// <exception cref="InvalidOperationException">Cancellation is requested for a noncancelable change.</exception>
    [SuppressMessage("Style", "SST2200", Justification = "Preserves the canonical manual accessors and two-field storage without synthesized accessor attributes.")]
    public bool Cancel
    {
        get => _cancel;
        set
        {
            if (value && !_isCancelable)
            {
                throw new InvalidOperationException("The current-item change cannot be canceled.");
            }

            _cancel = value;
        }
    }

    /// <summary>Gets whether this current-item change can be canceled.</summary>
    public bool IsCancelable => _isCancelable;
}

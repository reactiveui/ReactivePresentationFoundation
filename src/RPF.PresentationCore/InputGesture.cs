// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Determines whether input represents a command gesture.</summary>
public abstract class InputGesture
{
    /// <summary>Initializes a new instance of the <see cref="InputGesture"/> class.</summary>
    protected InputGesture()
    {
    }

    /// <summary>Determines whether an input event matches the gesture.</summary>
    /// <param name="targetElement">The target receiving input.</param>
    /// <param name="inputEventArgs">The input event to inspect.</param>
    /// <returns>Whether the input matches this gesture.</returns>
    public abstract bool Matches(object targetElement, InputEventArgs inputEventArgs);
}

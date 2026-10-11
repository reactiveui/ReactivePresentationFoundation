// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes an input source that participates in a manipulation.</summary>
public interface IManipulator
{
    /// <summary>Occurs when the manipulator's position or state changes.</summary>
    event EventHandler Updated;

    /// <summary>Gets the identifier that distinguishes this manipulator from others in the same manipulation.</summary>
    int Id { get; }

    /// <summary>Gets the manipulator position relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    Point GetPosition(IInputElement relativeTo);

    /// <summary>Notifies the manipulator that the manipulation has ended.</summary>
    /// <param name="cancel">Whether the manipulation was cancelled rather than completed.</param>
    void ManipulationEnded(bool cancel);
}

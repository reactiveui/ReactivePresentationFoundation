// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

/// <summary>Attaches manipulation settings and manipulators to elements. No manipulation runs on this platform, so none is ever active.</summary>
public static class Manipulation
{
    /// <summary>Stores the manipulation state of each element, without keeping the elements alive.</summary>
    private static readonly ConditionalWeakTable<UIElement, ManipulationState> States = new();

    /// <summary>Synchronizes access to the manipulation state.</summary>
    private static readonly Lock SyncRoot = new();

    /// <summary>Adds a manipulator to an element. A manipulator that is already added has no effect.</summary>
    /// <param name="element">The element to manipulate.</param>
    /// <param name="manipulator">The manipulator to add.</param>
    public static void AddManipulator(UIElement element, IManipulator manipulator)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(manipulator);
        lock (SyncRoot)
        {
            var state = States.GetOrCreateValue(element);
            if (!state.Manipulators.Contains(manipulator))
            {
                state.Manipulators.Add(manipulator);
            }
        }
    }

    /// <summary>Removes a manipulator from an element.</summary>
    /// <param name="element">The element to manipulate.</param>
    /// <param name="manipulator">The manipulator to remove.</param>
    public static void RemoveManipulator(UIElement element, IManipulator manipulator)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(manipulator);
        lock (SyncRoot)
        {
            if (States.TryGetValue(element, out var state))
            {
                _ = state.Manipulators.Remove(manipulator);
            }
        }
    }

    /// <summary>Ends the manipulation of an element by telling each of its manipulators that it has ended. No manipulation runs on this platform, so this only notifies the manipulators.</summary>
    /// <param name="element">The element whose manipulation ends.</param>
    public static void CompleteManipulation(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        IManipulator[] manipulators;
        lock (SyncRoot)
        {
            manipulators = States.TryGetValue(element, out var state) ? [.. state.Manipulators] : [];
        }

        foreach (var manipulator in manipulators)
        {
            manipulator.ManipulationEnded(cancel: false);
        }
    }

    /// <summary>Starts the inertia of an element's manipulation. Nothing happens, because no manipulation is active.</summary>
    /// <param name="element">The element whose manipulation continues with inertia.</param>
    public static void StartInertia(UIElement element) => ArgumentNullException.ThrowIfNull(element);

    /// <summary>Reports whether a manipulation of an element is active, which none is on this platform.</summary>
    /// <param name="element">The element to check.</param>
    /// <returns>Always false.</returns>
    public static bool IsManipulationActive(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return false;
    }

    /// <summary>Gets the element that receives the manipulation input for an element.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The manipulation container, or null when none is set.</returns>
    public static IInputElement? GetManipulationContainer(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        lock (SyncRoot)
        {
            return States.TryGetValue(element, out var state) ? state.Container : null;
        }
    }

    /// <summary>Sets the element that receives the manipulation input for an element.</summary>
    /// <param name="element">The element to set.</param>
    /// <param name="container">The manipulation container, or null to clear it.</param>
    public static void SetManipulationContainer(UIElement element, IInputElement? container)
    {
        ArgumentNullException.ThrowIfNull(element);
        lock (SyncRoot)
        {
            States.GetOrCreateValue(element).Container = container;
        }
    }

    /// <summary>Gets the modes an element supports for manipulation.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The manipulation modes, which are none when none are set.</returns>
    public static ManipulationModes GetManipulationMode(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        lock (SyncRoot)
        {
            return States.TryGetValue(element, out var state) ? state.Mode : ManipulationModes.None;
        }
    }

    /// <summary>Sets the modes an element supports for manipulation.</summary>
    /// <param name="element">The element to set.</param>
    /// <param name="mode">The manipulation modes.</param>
    public static void SetManipulationMode(UIElement element, ManipulationModes mode)
    {
        ArgumentNullException.ThrowIfNull(element);
        lock (SyncRoot)
        {
            States.GetOrCreateValue(element).Mode = mode;
        }
    }

    /// <summary>Gets the pivot an element's manipulation rotates and scales around.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The pivot, or null when none is set.</returns>
    public static ManipulationPivot? GetManipulationPivot(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        lock (SyncRoot)
        {
            return States.TryGetValue(element, out var state) ? state.Pivot : null;
        }
    }

    /// <summary>Sets the pivot an element's manipulation rotates and scales around.</summary>
    /// <param name="element">The element to set.</param>
    /// <param name="pivot">The pivot, or null to clear it.</param>
    public static void SetManipulationPivot(UIElement element, ManipulationPivot? pivot)
    {
        ArgumentNullException.ThrowIfNull(element);
        lock (SyncRoot)
        {
            States.GetOrCreateValue(element).Pivot = pivot;
        }
    }

    /// <summary>Sets the parameters that tune an element's manipulation.</summary>
    /// <param name="element">The element to set.</param>
    /// <param name="parameter">The parameters, or null to clear them.</param>
    public static void SetManipulationParameter(UIElement element, ManipulationParameters2D? parameter)
    {
        ArgumentNullException.ThrowIfNull(element);
        lock (SyncRoot)
        {
            States.GetOrCreateValue(element).Parameter = parameter;
        }
    }

    /// <summary>Holds the manipulation settings and manipulators of one element.</summary>
    private sealed class ManipulationState
    {
        /// <summary>Gets the manipulators added to the element.</summary>
        public List<IManipulator> Manipulators { get; } = [];

        /// <summary>Gets or sets the element that receives the manipulation input.</summary>
        public IInputElement? Container { get; set; }

        /// <summary>Gets or sets the modes the element supports.</summary>
        public ManipulationModes Mode { get; set; }

        /// <summary>Gets or sets the pivot the manipulation rotates and scales around.</summary>
        public ManipulationPivot? Pivot { get; set; }

        /// <summary>Gets or sets the parameters that tune the manipulation.</summary>
        public ManipulationParameters2D? Parameter { get; set; }
    }
}

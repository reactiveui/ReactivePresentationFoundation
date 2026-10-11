// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Manipulation.cs.
using System.ComponentModel;
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

/// <summary>Provides access to the features and settings of manipulation.</summary>
public static class Manipulation
{
    /// <summary>The message of the exception for an element without an active manipulation.</summary>
    private const string NotActiveMessage = "Manipulation is not active on the specified element.";

    /// <summary>Determines whether a manipulation is active on an element.</summary>
    /// <param name="element">The element that may have a manipulation.</param>
    /// <returns>Whether there is an active manipulation.</returns>
    public static bool IsManipulationActive(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return GetActiveManipulationDevice(element) is not null;
    }

    /// <summary>Forces an active manipulation to proceed to the inertia phase, or restarts the inertia that is already running.</summary>
    /// <param name="element">The element on which there is an active manipulation.</param>
    public static void StartInertia(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ManipulationDevice.GetManipulationDevice(element)?.CompleteManipulation(withInertia: true);
    }

    /// <summary>Forces an active manipulation to complete.</summary>
    /// <param name="element">The element on which there is an active manipulation.</param>
    /// <exception cref="InvalidOperationException">There is no manipulation on the element.</exception>
    public static void CompleteManipulation(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (TryCompleteManipulation(element))
        {
            return;
        }

        throw new InvalidOperationException(NotActiveMessage);
    }

    /// <summary>Changes the manipulation mode of an active manipulation.</summary>
    /// <param name="element">The element on which there is an active manipulation.</param>
    /// <param name="mode">The new manipulation mode.</param>
    /// <exception cref="InvalidOperationException">There is no active manipulation on the element.</exception>
    public static void SetManipulationMode(UIElement element, ManipulationModes mode)
    {
        ArgumentNullException.ThrowIfNull(element);
        GetRequiredActiveDevice(element).ManipulationMode = mode;
    }

    /// <summary>Gets the manipulation mode of an active manipulation.</summary>
    /// <param name="element">The element on which there is an active manipulation.</param>
    /// <returns>The manipulation mode, which is none when there is no manipulation.</returns>
    public static ManipulationModes GetManipulationMode(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return ManipulationDevice.GetManipulationDevice(element)?.ManipulationMode ?? ManipulationModes.None;
    }

    /// <summary>Changes the container that defines the coordinate space of the event data of an active manipulation.</summary>
    /// <param name="element">The element on which there is an active manipulation.</param>
    /// <param name="container">The container that defines the coordinate space.</param>
    /// <exception cref="InvalidOperationException">There is no active manipulation on the element.</exception>
    public static void SetManipulationContainer(UIElement element, IInputElement? container)
    {
        ArgumentNullException.ThrowIfNull(element);
        GetRequiredActiveDevice(element).ManipulationContainer = container!;
    }

    /// <summary>Gets the container that defines the coordinate space of the event data of an active manipulation.</summary>
    /// <param name="element">The element on which there is an active manipulation.</param>
    /// <returns>The container, or null when there is no manipulation.</returns>
    public static IInputElement? GetManipulationContainer(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return ManipulationDevice.GetManipulationDevice(element)?.ManipulationContainer;
    }

    /// <summary>Changes the pivot of single-finger manipulation on an active manipulation.</summary>
    /// <param name="element">The element on which there is an active manipulation.</param>
    /// <param name="pivot">The new pivot.</param>
    /// <exception cref="InvalidOperationException">There is no active manipulation on the element.</exception>
    public static void SetManipulationPivot(UIElement element, ManipulationPivot? pivot)
    {
        ArgumentNullException.ThrowIfNull(element);
        GetRequiredActiveDevice(element).ManipulationPivot = pivot!;
    }

    /// <summary>Gets the pivot of single-finger manipulation on an active manipulation.</summary>
    /// <param name="element">The element on which there is an active manipulation.</param>
    /// <returns>The pivot, or null when there is no manipulation.</returns>
    public static ManipulationPivot? GetManipulationPivot(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return ManipulationDevice.GetManipulationDevice(element)?.ManipulationPivot;
    }

    /// <summary>Associates a manipulator with an element, which starts a manipulation or adds to the one that is active.</summary>
    /// <param name="element">The element to associate the manipulator with.</param>
    /// <param name="manipulator">The manipulator, such as a touch device.</param>
    /// <exception cref="InvalidOperationException">The element does not enable manipulation.</exception>
    public static void AddManipulator(UIElement element, IManipulator manipulator)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(manipulator);
        if (!element.IsManipulationEnabled)
        {
            throw new InvalidOperationException("IsManipulationEnabled is not set to true on the specified element.");
        }

        ManipulationDevice.AddManipulationDevice(element).AddManipulator(manipulator);
    }

    /// <summary>Disassociates a manipulator from an element, which removes it from an active manipulation and can complete it.</summary>
    /// <param name="element">The element the manipulator was associated with.</param>
    /// <param name="manipulator">The manipulator, such as a touch device.</param>
    /// <exception cref="InvalidOperationException">There is no manipulation on the element.</exception>
    public static void RemoveManipulator(UIElement element, IManipulator manipulator)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(manipulator);
        if (TryRemoveManipulator(element, manipulator))
        {
            return;
        }

        throw new InvalidOperationException(NotActiveMessage);
    }

    /// <summary>Adds parameters that tune an active manipulation.</summary>
    /// <param name="element">The element on which there is an active manipulation.</param>
    /// <param name="parameter">The parameters.</param>
    /// <exception cref="InvalidOperationException">There is no active manipulation on the element.</exception>
    [Browsable(false)]
    public static void SetManipulationParameter(UIElement element, ManipulationParameters2D parameter)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(parameter);
        GetRequiredActiveDevice(element).SetManipulationParameters(parameter);
    }

    /// <summary>Completes the manipulation of an element if it has one.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element has a manipulation.</returns>
    internal static bool TryCompleteManipulation(UIElement element)
    {
        var device = ManipulationDevice.GetManipulationDevice(element);
        if (device is null)
        {
            return false;
        }

        device.CompleteManipulation(withInertia: false);
        return true;
    }

    /// <summary>Removes a manipulator from the manipulation of an element if it has one.</summary>
    /// <param name="element">The element.</param>
    /// <param name="manipulator">The manipulator.</param>
    /// <returns>Whether the element has a manipulation.</returns>
    internal static bool TryRemoveManipulator(UIElement element, IManipulator manipulator)
    {
        var device = ManipulationDevice.GetManipulationDevice(element);
        if (device is null)
        {
            return false;
        }

        device.RemoveManipulator(manipulator);
        return true;
    }

    /// <summary>Gets the manipulation device of an element when its manipulation is active.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The device, or null.</returns>
    private static ManipulationDevice? GetActiveManipulationDevice(UIElement element)
    {
        var device = ManipulationDevice.GetManipulationDevice(element);
        return device is { IsManipulationActive: true } ? device : null;
    }

    /// <summary>Gets the manipulation device of an element and requires its manipulation to be active.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The device.</returns>
    /// <exception cref="InvalidOperationException">There is no active manipulation on the element.</exception>
    private static ManipulationDevice GetRequiredActiveDevice(UIElement element) =>
        GetActiveManipulationDevice(element) ?? throw new InvalidOperationException(NotActiveMessage);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationDevice.cs.
using System.Collections.ObjectModel;
using System.Windows.Input.Manipulations;
using System.Windows.Media;
using RPF.Presentation.Input;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Analyzes input events to be processed into manipulation and inertia events.</summary>
internal sealed partial class ManipulationDevice : InputDevice
{
    /// <summary>The number of seconds without an update after which the device stops following the frame rate.</summary>
    private const int ThrottleSeconds = 5;

    /// <summary>The time without an update after which the device stops following the frame rate, in 100 nanosecond units.</summary>
    private const long ThrottleTimeout = TimeSpan.TicksPerSecond * ThrottleSeconds;

    /// <summary>The number of manipulators and devices that are expected at the same time.</summary>
    private const int ExpectedCount = 2;

    /// <summary>Stores the time of the latest manipulator update.</summary>
    [ThreadStatic]
    private static long _lastUpdatedTimestamp;

    /// <summary>Stores the manipulation devices of the thread by the element they manipulate.</summary>
    [ThreadStatic]
    private static Dictionary<UIElement, ManipulationDevice> _manipulationDevices;

    /// <summary>Stores the input manager that the device listens to.</summary>
    private readonly InputManager _inputManager;

    /// <summary>Stores the presentation source of the element.</summary>
    private readonly PresentationSource _activeSource;

    /// <summary>Stores the element that is manipulated.</summary>
    private readonly UIElement _target;

    /// <summary>Stores the logic that turns the manipulator positions into manipulation events.</summary>
    private ManipulationLogic _manipulationLogic;

    /// <summary>Stores the manipulators.</summary>
    private List<IManipulator> _manipulators;

    /// <summary>Stores whether the device follows the frame rate.</summary>
    private bool _ticking;

    /// <summary>Stores whether the device was following the frame rate before it was throttled.</summary>
    private bool _wasTicking;

    /// <summary>Stores the function that compensates the manipulator positions for the boundary feedback.</summary>
    private Func<Point, Point> _compensateForBoundaryFeedback;

    /// <summary>Stores whether the manipulation ended.</summary>
    private bool _manipulationEnded;

    /// <summary>Stores the manipulator that was removed last.</summary>
    private IManipulator _removedManipulator;

    /// <summary>Initializes a new instance of the <see cref="ManipulationDevice"/> class.</summary>
    /// <param name="element">The element that is manipulated.</param>
    private ManipulationDevice(UIElement element)
    {
        _target = element;
        _activeSource = PresentationSource.FromVisual(element);
        _inputManager = InputManager.Current;
    }

    /// <summary>Gets the element that input from this device is sent to.</summary>
    public override IInputElement Target => _target;

    /// <summary>Gets the presentation source of the target.</summary>
    public override PresentationSource ActiveSource => _activeSource;

    /// <summary>Gets whether a manipulation is active.</summary>
    internal bool IsManipulationActive => _manipulationLogic.IsManipulationActive;

    /// <summary>Gets or sets the manipulation mode.</summary>
    internal ManipulationModes ManipulationMode
    {
        get => _manipulationLogic.ManipulationMode;
        set => _manipulationLogic.ManipulationMode = value;
    }

    /// <summary>Gets or sets the pivot of the manipulation.</summary>
    internal ManipulationPivot ManipulationPivot
    {
        get => _manipulationLogic.ManipulationPivot;
        set => _manipulationLogic.ManipulationPivot = value;
    }

    /// <summary>Gets or sets the container that defines the coordinate space of the manipulation.</summary>
    internal IInputElement ManipulationContainer
    {
        get => _manipulationLogic.ManipulationContainer;
        set => _manipulationLogic.ManipulationContainer = value;
    }

    /// <summary>Gets the manipulation device of an element.</summary>
    /// <param name="element">The element that is manipulated.</param>
    /// <returns>The device, or null when the element has none.</returns>
    internal static ManipulationDevice GetManipulationDevice(UIElement element)
    {
        ManipulationDevice device = null;
        _ = _manipulationDevices?.TryGetValue(element, out device);
        return device;
    }

    /// <summary>Gets the manipulation device of an element, and creates it when the element has none.</summary>
    /// <param name="element">The element that is manipulated.</param>
    /// <returns>The device.</returns>
    internal static ManipulationDevice AddManipulationDevice(UIElement element)
    {
        element.VerifyAccess();
        var device = GetManipulationDevice(element);
        if (device is not null)
        {
            return device;
        }

        _manipulationDevices ??= [with(ExpectedCount)];
        device = new(element);
        device.Attach();
        _manipulationDevices[element] = device;
        return device;
    }

    /// <summary>Gets the time of the clock the manipulation processors use.</summary>
    /// <returns>The time in 100 nanosecond units.</returns>
    internal static long GetCurrentTimestamp() => ManipulationClock.GetCurrentTimestamp();

    /// <summary>Reports a frame to the devices of the thread that follow the frame rate, as a rendering notification does, and advances their inertia.</summary>
    internal static void ReportFrameToAll()
    {
        if (_manipulationDevices is null)
        {
            return;
        }

        var devices = new List<ManipulationDevice>(_manipulationDevices.Values);
        for (var index = 0; index < devices.Count; index++)
        {
            devices[index].ReportFrameNow();
        }
    }

    /// <summary>Adds a manipulator, which starts or joins the manipulation.</summary>
    /// <param name="manipulator">The manipulator.</param>
    internal void AddManipulator(IManipulator manipulator)
    {
        VerifyAccess();
        _manipulationEnded = false;
        (_manipulators ??= [with(ExpectedCount)]).Add(manipulator);
        manipulator.Updated += OnManipulatorUpdated;

        // Adding a manipulator counts as an update.
        OnManipulatorUpdated(manipulator, EventArgs.Empty);
    }

    /// <summary>Removes a manipulator, which can complete the manipulation.</summary>
    /// <param name="manipulator">The manipulator.</param>
    internal void RemoveManipulator(IManipulator manipulator)
    {
        VerifyAccess();
        manipulator.Updated -= OnManipulatorUpdated;
        _ = _manipulators?.Remove(manipulator);

        // Removing a manipulator counts as an update.
        OnManipulatorUpdated(manipulator, EventArgs.Empty);
        if (_manipulationEnded)
        {
            return;
        }

        var lastRemoved = _manipulators is null || _manipulators.Count == 0;
        if (lastRemoved)
        {
            // Remember the last removed manipulator so that a cancel reaches it.
            _removedManipulator = manipulator;
        }

        // Report a frame so that the inertia starting or completed event is raised synchronously if needed.
        ReportFrame();
        if (lastRemoved && !_manipulationEnded && !_manipulationLogic.HasStarted)
        {
            // A manipulation that never started has nothing to complete; it ends as cancelled, which hands the contacts back to the mouse promotion.
            OnManipulationCancel();
        }

        _removedManipulator = null;
    }

    /// <summary>Gets the manipulators as a read-only collection.</summary>
    /// <returns>The manipulators.</returns>
    internal IEnumerable<IManipulator> GetManipulatorsReadOnly() =>
        _manipulators is null ? ReadOnlyCollection<IManipulator>.Empty : new ReadOnlyCollection<IManipulator>(_manipulators);

    /// <summary>Notes that a manipulator changed, which makes the device follow the frame rate again.</summary>
    /// <param name="sender">The manipulator.</param>
    /// <param name="e">The event data.</param>
    internal void OnManipulatorUpdated(object sender, EventArgs e)
    {
        _lastUpdatedTimestamp = GetCurrentTimestamp();
        ResumeAllTicking();
        StartTicking();
    }

    /// <summary>Applies the boundary feedback compensation to a manipulator position.</summary>
    /// <param name="point">The position.</param>
    /// <returns>The compensated position.</returns>
    internal Point GetTransformedManipulatorPosition(Point point) => _compensateForBoundaryFeedback is null ? point : _compensateForBoundaryFeedback(point);

    /// <summary>Sets parameters on the running manipulation processor.</summary>
    /// <param name="parameter">The parameters.</param>
    internal void SetManipulationParameters(ManipulationParameters2D parameter) => _manipulationLogic.SetManipulationParameters(parameter);

    /// <summary>Completes the pending manipulation or inertia.</summary>
    /// <param name="withInertia">Whether inertia continues the manipulation.</param>
    internal void CompleteManipulation(bool withInertia)
    {
        _manipulationLogic.Complete(withInertia);
        _manipulationLogic.PushEventsToDevice();
    }

    /// <summary>Routes a manipulation event through the input manager.</summary>
    /// <param name="e">The event.</param>
    internal void ProcessManipulationInput(InputEventArgs e) => _ = _inputManager.ProcessInput(e);

    /// <summary>Starts the frame subscription of every device of the thread that was throttled.</summary>
    private static void ResumeAllTicking()
    {
        if (_manipulationDevices is null)
        {
            return;
        }

        foreach (var device in new List<ManipulationDevice>(_manipulationDevices.Values))
        {
            if (!device._wasTicking)
            {
                continue;
            }

            device.StartTicking();
            device._wasTicking = false;
        }
    }

    /// <summary>Creates the logic and starts listening to the input manager, which cannot happen in the constructor before the device is complete.</summary>
    private void Attach()
    {
        _inputManager.PostProcessInput += PostProcessInput;
        _manipulationLogic = new(this);
    }

    /// <summary>Stops listening to the input manager.</summary>
    private void DetachManipulationDevice() => _inputManager.PostProcessInput -= PostProcessInput;

    /// <summary>Removes the device from the devices of the thread.</summary>
    private void RemoveManipulationDevice()
    {
        _wasTicking = false;
        StopTicking();
        DetachManipulationDevice();
        _compensateForBoundaryFeedback = null;
        RemoveAllManipulators();
        _ = _manipulationDevices?.Remove(_target);
    }

    /// <summary>Stops listening to every manipulator and forgets them.</summary>
    private void RemoveAllManipulators()
    {
        if (_manipulators is null)
        {
            return;
        }

        for (var index = _manipulators.Count - 1; index >= 0; index--)
        {
            _manipulators[index].Updated -= OnManipulatorUpdated;
        }

        _manipulators.Clear();
    }

    /// <summary>Starts following the frame rate.</summary>
    private void StartTicking()
    {
        if (_ticking)
        {
            return;
        }

        _ticking = true;
        CompositionTarget.Rendering += OnRendering;
        _manipulationLogic.ContainerLayoutUpdated += OnContainerLayoutUpdated;
    }

    /// <summary>Stops following the frame rate.</summary>
    private void StopTicking()
    {
        if (!_ticking)
        {
            return;
        }

        CompositionTarget.Rendering -= OnRendering;
        _ticking = false;
        _manipulationLogic.ContainerLayoutUpdated -= OnContainerLayoutUpdated;
    }

    /// <summary>Reports a frame when the layout of the container changed.</summary>
    /// <param name="sender">The logic.</param>
    /// <param name="e">The event data.</param>
    private void OnContainerLayoutUpdated(object sender, EventArgs e) => ReportFrame();

    /// <summary>Reports a frame, and stops following the frame rate when nothing is going on.</summary>
    /// <param name="sender">The sender of the rendering notification.</param>
    /// <param name="e">The event data.</param>
    private void OnRendering(object sender, EventArgs e)
    {
        ReportFrame();

        // Stop ticking when the manipulation did not start or became disabled, or when no manipulator updated for a while.
        if (IsManipulationActive && (GetCurrentTimestamp() - _lastUpdatedTimestamp) <= ThrottleTimeout)
        {
            return;
        }

        _wasTicking = _ticking;
        StopTicking();
    }

    /// <summary>Reports a frame as a rendering notification does and advances the inertia as its timer does.</summary>
    private void ReportFrameNow()
    {
        if (_ticking)
        {
            OnRendering(this, EventArgs.Empty);
        }

        _manipulationLogic.TickInertia();
    }

    /// <summary>Reports the manipulators to the logic.</summary>
    private void ReportFrame()
    {
        if (_manipulationEnded)
        {
            return;
        }

        _manipulationLogic.ReportFrame(_manipulators ?? []);
    }
}

#nullable restore annotations

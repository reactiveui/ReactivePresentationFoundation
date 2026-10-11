// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/EditingCoordinator.cs.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>
/// Decides which device edits an <see cref="InkCanvas"/>: it follows the inverted tip of the stylus, captures the stylus or the mouse
/// that goes down and feeds its points to the canvas until the device lifts or the capture is lost.
/// </summary>
internal sealed class InkCanvasEditingCoordinator
{
    /// <summary>The canvas that is edited.</summary>
    private readonly InkCanvas _inkCanvas;

    /// <summary>The handler of the moves of the captured stylus.</summary>
    private readonly StylusEventHandler _stylusMoveHandler;

    /// <summary>The handler of the loss of the stylus capture.</summary>
    private readonly StylusEventHandler _lostStylusCaptureHandler;

    /// <summary>The handler of the moves of the captured mouse.</summary>
    private readonly MouseEventHandler _mouseMoveHandler;

    /// <summary>The handler of the loss of the mouse capture.</summary>
    private readonly MouseEventHandler _lostMouseCaptureHandler;

    /// <summary>The description that the points of the captured stylus are converted to.</summary>
    private StylusPointDescription? _commonDescription;

    /// <summary>The stylus that edits the canvas, if one does.</summary>
    private StylusDevice? _capturedStylus;

    /// <summary>The mouse that edits the canvas, if it does.</summary>
    private MouseDevice? _capturedMouse;

    /// <summary>Whether the eraser end of the stylus is the active end.</summary>
    private bool _stylusIsInverted;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasEditingCoordinator"/> class.</summary>
    /// <param name="inkCanvas">The canvas to coordinate the editing of.</param>
    internal InkCanvasEditingCoordinator(InkCanvas inkCanvas)
    {
        _inkCanvas = inkCanvas;
        _stylusMoveHandler = OnStylusMove;
        _lostStylusCaptureHandler = OnLostStylusCapture;
        _mouseMoveHandler = OnMouseMove;
        _lostMouseCaptureHandler = OnLostMouseCapture;
        inkCanvas.AddHandler(Stylus.StylusInRangeEvent, new StylusEventHandler(OnStylusInAirOrInRangeMove));
        inkCanvas.AddHandler(Stylus.StylusInAirMoveEvent, new StylusEventHandler(OnStylusInAirOrInRangeMove));
        inkCanvas.AddHandler(Stylus.StylusOutOfRangeEvent, new StylusEventHandler(OnStylusOutOfRange));
    }

    /// <summary>Gets a value indicating whether a stylus or the mouse edits the canvas.</summary>
    internal bool IsInMidStroke => _capturedStylus is not null || _capturedMouse is not null;

    /// <summary>Gets a value indicating whether the eraser end of the stylus is the active end.</summary>
    internal bool IsStylusInverted => _stylusIsInverted;

    /// <summary>Gets the editing mode that applies: the inverted mode while the stylus is inverted, otherwise the normal mode.</summary>
    internal InkCanvasEditingMode ActiveEditingMode => _stylusIsInverted ? _inkCanvas.EditingModeInverted : _inkCanvas.EditingMode;

    /// <summary>Gets a value indicating whether the stylus or the left mouse button is down over the canvas.</summary>
    internal bool StylusOrMouseIsDown
    {
        get
        {
            var stylus = Stylus.CurrentStylusDevice;
            return (stylus is not null && _inkCanvas.IsStylusOver && !stylus.InAir)
                || (_inkCanvas.IsMouseOver && Mouse.PrimaryDevice.LeftButton == MouseButtonState.Pressed);
        }
    }

    /// <summary>Gets the device whose input restarts the dynamic renderer, which is the captured stylus while it is down or the captured mouse while its left button is down.</summary>
    /// <returns>The device, or none.</returns>
    internal InputDevice? GetInputDeviceForReset()
    {
        if (_capturedStylus is { InAir: false })
        {
            return _capturedStylus;
        }

        return _capturedMouse is { LeftButton: MouseButtonState.Pressed } ? _capturedMouse : null;
    }

    /// <summary>Applies the editing mode that applies to the current end of the stylus.</summary>
    internal void UpdateActiveEditingState() => UpdateEditingState(_stylusIsInverted);

    /// <summary>Applies a changed editing mode, unless it is the mode of the end of the stylus that is not active.</summary>
    /// <param name="inverted">Whether the mode that changed is the inverted mode.</param>
    internal void UpdateEditingState(bool inverted)
    {
        if (inverted != _stylusIsInverted)
        {
            return;
        }

        _inkCanvas.RaiseActiveEditingModeChanged();
        if (IsInMidStroke && ActiveEditingMode == InkCanvasEditingMode.None)
        {
            ReleaseCapture(true);
        }

        _inkCanvas.UpdateCursor();
    }

    /// <summary>Starts editing when a stylus or the mouse goes down on the canvas.</summary>
    /// <param name="args">The stylus down or the mouse button down.</param>
    internal void OnDeviceDown(InputEventArgs args)
    {
        var mouseArgs = args as MouseButtonEventArgs;
        if (mouseArgs is not null && !PrepareMouseDown(mouseArgs))
        {
            return;
        }

        if (args is StylusEventArgs stylusArgs)
        {
            _ = UpdateInvertedState(stylusArgs.StylusDevice, stylusArgs.Inverted);
        }

        if (IsInMidStroke || ActiveEditingMode == InkCanvasEditingMode.None)
        {
            return;
        }

        var promotedStylus = mouseArgs?.StylusDevice;
        BeginCapture(promotedStylus ?? args.Device, promotedStylus is not null);
    }

    /// <summary>Ends editing when the captured device lifts.</summary>
    /// <param name="args">The stylus up or the mouse button up.</param>
    internal void OnDeviceUp(InputEventArgs args)
    {
        var mouseArgs = args as MouseButtonEventArgs;
        var promoted = mouseArgs?.StylusDevice;
        if (!IsInputDeviceCaptured(args.Device) && (promoted is null || !IsInputDeviceCaptured(promoted)))
        {
            return;
        }

        if (_capturedMouse is not null && mouseArgs is not null && mouseArgs.ChangedButton != MouseButton.Left)
        {
            return;
        }

        try
        {
            _inkCanvas.CommitSession(true);
        }
        finally
        {
            ReleaseCapture(true);
        }
    }

    /// <summary>Takes the focus for a mouse press, and follows the inverted state of the stylus that the press was promoted from.</summary>
    /// <param name="mouseArgs">The mouse press.</param>
    /// <returns>True when the left button was pressed, which is the only button that edits.</returns>
    private bool PrepareMouseDown(MouseButtonEventArgs mouseArgs)
    {
        if (_inkCanvas.Focus() && ActiveEditingMode != InkCanvasEditingMode.None)
        {
            mouseArgs.Handled = true;
        }

        if (mouseArgs.ChangedButton != MouseButton.Left)
        {
            return false;
        }

        var promoted = mouseArgs.StylusDevice;
        _ = promoted is not null && UpdateInvertedState(promoted, promoted.Inverted);
        return true;
    }

    /// <summary>Captures a device and feeds its first points to the canvas.</summary>
    /// <param name="device">The device that went down.</param>
    /// <param name="resetDynamicRenderer">Whether the dynamic renderer missed the down and has to restart from the first points.</param>
    private void BeginCapture(InputDevice device, bool resetDynamicRenderer)
    {
        var succeeded = false;
        try
        {
            if (device is StylusDevice stylus)
            {
                CaptureStylus(stylus, resetDynamicRenderer);
            }
            else if (device is MouseDevice mouse)
            {
                CaptureMouse(mouse);
            }

            succeeded = true;
        }
        finally
        {
            if (!succeeded)
            {
                _inkCanvas.CommitSession(false);
                ReleaseCapture(IsInMidStroke);
            }
        }
    }

    /// <summary>Lets a stylus edit the canvas.</summary>
    /// <param name="stylus">The stylus.</param>
    /// <param name="resetDynamicRenderer">Whether the dynamic renderer has to restart.</param>
    private void CaptureStylus(StylusDevice stylus, bool resetDynamicRenderer)
    {
        _capturedStylus = stylus;
        _capturedMouse = null;
        var newPoints = stylus.GetStylusPoints(_inkCanvas);
        _commonDescription = StylusPointDescription.GetCommonDescription(_inkCanvas.DefaultStylusPointDescription, newPoints.Description);
        if (resetDynamicRenderer)
        {
            _inkCanvas.FlagDynamicRendererReset();
        }

        _inkCanvas.AddStylusPoints(newPoints.Reformat(_commonDescription), true);
        _ = stylus.Capture(_inkCanvas);
        if (ReferenceEquals(stylus.Captured, _inkCanvas) && ActiveEditingMode != InkCanvasEditingMode.None)
        {
            _inkCanvas.AddHandler(Stylus.StylusMoveEvent, _stylusMoveHandler);
            _inkCanvas.AddHandler(Stylus.LostStylusCaptureEvent, _lostStylusCaptureHandler);
            return;
        }

        _capturedStylus = null;
        _inkCanvas.CommitSession(false);
    }

    /// <summary>Lets the mouse edit the canvas.</summary>
    /// <param name="mouse">The mouse.</param>
    private void CaptureMouse(MouseDevice mouse)
    {
        _capturedMouse = mouse;
        _capturedStylus = null;
        _commonDescription = null;
        _inkCanvas.AddStylusPoints(CreateMousePoints(mouse), false);

        // Capturing the mouse sends a simulated move, so it comes after the first points and the handlers are added once the capture is known.
        _ = _inkCanvas.CaptureMouse();
        if (_inkCanvas.IsMouseCaptured && ActiveEditingMode != InkCanvasEditingMode.None)
        {
            _inkCanvas.AddHandler(Mouse.MouseMoveEvent, _mouseMoveHandler);
            _inkCanvas.AddHandler(Mouse.LostMouseCaptureEvent, _lostMouseCaptureHandler);
            return;
        }

        _capturedMouse = null;
        _inkCanvas.CommitSession(false);
    }

    /// <summary>Gets the position of the mouse relative to the canvas as stylus points.</summary>
    /// <param name="mouse">The mouse.</param>
    /// <returns>The points.</returns>
    private StylusPointCollection CreateMousePoints(MouseDevice mouse)
    {
        List<Point> path = [mouse.GetPosition(_inkCanvas)];
        return new(path);
    }

    /// <summary>Stops listening to the captured device, and releases its capture on request.</summary>
    /// <param name="releaseDevice">Whether to release the capture of the device.</param>
    private void ReleaseCapture(bool releaseDevice)
    {
        if (_capturedStylus is { } stylus)
        {
            _commonDescription = null;
            _inkCanvas.RemoveHandler(Stylus.StylusMoveEvent, _stylusMoveHandler);
            _inkCanvas.RemoveHandler(Stylus.LostStylusCaptureEvent, _lostStylusCaptureHandler);
            _capturedStylus = null;
            if (releaseDevice)
            {
                _ = stylus.Capture(null);
            }
        }
        else if (_capturedMouse is not null)
        {
            _inkCanvas.RemoveHandler(Mouse.MouseMoveEvent, _mouseMoveHandler);
            _inkCanvas.RemoveHandler(Mouse.LostMouseCaptureEvent, _lostMouseCaptureHandler);
            _capturedMouse = null;
            if (releaseDevice)
            {
                _inkCanvas.ReleaseMouseCapture();
            }
        }
    }

    /// <summary>Determines whether a device is the one that edits the canvas and still holds the capture.</summary>
    /// <param name="inputDevice">The device.</param>
    /// <returns>True when the device edits the canvas.</returns>
    private bool IsInputDeviceCaptured(InputDevice? inputDevice) =>
        (inputDevice is not null && ReferenceEquals(inputDevice, _capturedStylus) && ReferenceEquals(_capturedStylus.Captured, _inkCanvas))
        || (inputDevice is not null && ReferenceEquals(inputDevice, _capturedMouse) && ReferenceEquals(_capturedMouse.Captured, _inkCanvas));

    /// <summary>Follows the end of the stylus that is active, unless another device edits the canvas.</summary>
    /// <param name="stylusDevice">The stylus.</param>
    /// <param name="stylusIsInverted">Whether the eraser end is active.</param>
    /// <returns>True when the state changed.</returns>
    private bool UpdateInvertedState(StylusDevice? stylusDevice, bool stylusIsInverted)
    {
        if ((IsInMidStroke && !IsInputDeviceCaptured(stylusDevice)) || stylusIsInverted == _stylusIsInverted)
        {
            return false;
        }

        _stylusIsInverted = stylusIsInverted;
        UpdateActiveEditingState();
        return true;
    }

    /// <summary>Follows the inverted state of a stylus that moves in the air, and takes the editing from the mouse.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="args">The event data.</param>
    private void OnStylusInAirOrInRangeMove(object sender, StylusEventArgs args)
    {
        if (_capturedMouse is not null)
        {
            _inkCanvas.RestartDynamicRenderer();
            _inkCanvas.CommitSession(true);
            ReleaseCapture(true);
        }

        _ = UpdateInvertedState(args.StylusDevice, args.Inverted);
    }

    /// <summary>Resets the inverted state when the stylus leaves the range of the tablet.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="args">The event data.</param>
    private void OnStylusOutOfRange(object sender, StylusEventArgs args) => _ = UpdateInvertedState(args.StylusDevice, false);

    /// <summary>Adds the points of the captured stylus.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="args">The event data.</param>
    private void OnStylusMove(object sender, StylusEventArgs args)
    {
        if (!IsInputDeviceCaptured(args.Device) || _capturedStylus is null || _commonDescription is null)
        {
            return;
        }

        AddPoints(_capturedStylus.GetStylusPoints(_inkCanvas, _commonDescription));
    }

    /// <summary>Adds the position of the captured mouse, but not the moves that a stylus promoted.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="args">The event data.</param>
    private void OnMouseMove(object sender, MouseEventArgs args)
    {
        if (!IsInputDeviceCaptured(args.Device) || _capturedMouse is null || args.StylusDevice is not null)
        {
            return;
        }

        AddPoints(CreateMousePoints(_capturedMouse));
    }

    /// <summary>Feeds points to the canvas, and ends the editing when the canvas fails to take them.</summary>
    /// <param name="points">The points.</param>
    private void AddPoints(StylusPointCollection points)
    {
        var succeeded = false;
        try
        {
            _inkCanvas.AddStylusPoints(points, _capturedStylus is not null);
            succeeded = true;
        }
        finally
        {
            if (!succeeded)
            {
                _inkCanvas.CommitSession(false);
                ReleaseCapture(true);
            }
        }
    }

    /// <summary>Commits what was collected when the stylus capture is lost, and lets go of the mouse capture that followed the stylus capture.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="args">The event data.</param>
    private void OnLostStylusCapture(object sender, StylusEventArgs args)
    {
        CommitOnLostCapture();
        if (!_inkCanvas.IsMouseCaptured || IsInMidStroke)
        {
            return;
        }

        _inkCanvas.ReleaseMouseCapture();
    }

    /// <summary>Commits what was collected when the mouse capture is lost.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="args">The event data.</param>
    private void OnLostMouseCapture(object sender, MouseEventArgs args) => CommitOnLostCapture();

    /// <summary>Ends the editing without releasing a capture that is already gone, and commits what was collected.</summary>
    private void CommitOnLostCapture()
    {
        if (!_inkCanvas.UserIsEditing)
        {
            return;
        }

        ReleaseCapture(false);
        _inkCanvas.RestartDynamicRenderer();
        _inkCanvas.CommitSession(true);
    }
}

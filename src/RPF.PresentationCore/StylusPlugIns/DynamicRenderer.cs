// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Stylus/Common/DynamicRenderer.cs.
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Input.StylusPlugIns;

#nullable disable annotations

/// <summary>
/// Renders ink while the stylus is down, ahead of the strokes that the application adds when the stylus lifts.
/// WPF draws on a separate rendering thread; RPF draws on the application thread, so <see cref="GetDispatcher"/> returns
/// the dispatcher of the element and the transition from the wet ink to the stroke needs no render-complete handshake.
/// </summary>
public class DynamicRenderer : StylusPlugIn
{
    /// <summary>Stores the strokes that are being drawn.</summary>
    private readonly List<DynamicRendererStrokeInfo> _strokeInfoList = [];

    /// <summary>Stores the dispatcher of the element the renderer is attached to.</summary>
    private Dispatcher _applicationDispatcher;

    /// <summary>Stores the visual that hosts the inking visuals.</summary>
    private ContainerVisual _mainContainerVisual;

    /// <summary>Stores the visual that holds the visuals of the strokes.</summary>
    private ContainerVisual _mainRawInkContainerVisual;

    /// <summary>Stores whether the real-time inking visuals were created.</summary>
    private bool _realTimeVisualsCreated;

    /// <summary>Gets the visual that hosts the ink that is being drawn; it is created on first use.</summary>
    public Visual RootVisual
    {
        get
        {
            if (_mainContainerVisual is null)
            {
                CreateInkingVisuals();
            }

            return _mainContainerVisual;
        }
    }

    /// <summary>Gets or sets the drawing attributes used for the ink that is being drawn.</summary>
    public DrawingAttributes DrawingAttributes
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
            OnDrawingAttributesReplaced();
        }
    } = new();

    /// <summary>Discards the ink that is being drawn and restarts it from the supplied points.</summary>
    /// <param name="stylusDevice">The stylus that is pressed, or none for the mouse.</param>
    /// <param name="stylusPoints">The points to draw first.</param>
    /// <exception cref="ArgumentException">The stylus or the left mouse button is not down.</exception>
    public virtual void Reset(StylusDevice stylusDevice, StylusPointCollection stylusPoints)
    {
        if (_mainContainerVisual is null || _applicationDispatcher is null || !IsActiveForInput)
        {
            return;
        }

        _applicationDispatcher.VerifyAccess();
        var inAir = stylusDevice is not null ? stylusDevice.InAir : Mouse.PrimaryDevice.LeftButton == MouseButtonState.Released;
        if (inAir)
        {
            throw new ArgumentException("The stylus must be down to reset the dynamic renderer.", nameof(stylusDevice));
        }

        AbortAllStrokes();
        var strokeInfo = new DynamicRendererStrokeInfo(DrawingAttributes, stylusDevice?.Id ?? 0, Environment.TickCount) { IsReset = true };
        _strokeInfoList.Add(strokeInfo);
        if (stylusPoints is null)
        {
            return;
        }

        RenderPackets(stylusPoints, strokeInfo);
    }

    /// <summary>Gets the dispatcher of the thread that draws the ink, which exists while the renderer is attached to an element that receives input.</summary>
    /// <returns>The dispatcher, or none.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "WPF declares GetDispatcher as a protected method.")]
    protected Dispatcher GetDispatcher() => _realTimeVisualsCreated ? _applicationDispatcher : null;

    /// <summary>Draws a section of ink.</summary>
    /// <param name="drawingContext">The context to draw into.</param>
    /// <param name="stylusPoints">The points of the section.</param>
    /// <param name="geometry">The geometry of the section.</param>
    /// <param name="fillBrush">The brush that fills the section.</param>
    protected virtual void OnDraw(DrawingContext drawingContext, StylusPointCollection stylusPoints, Geometry geometry, Brush fillBrush)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        drawingContext.DrawGeometry(fillBrush, null, geometry);
    }

    /// <summary>Called when <see cref="DrawingAttributes"/> is replaced.</summary>
    protected virtual void OnDrawingAttributesReplaced()
    {
    }

    /// <inheritdoc />
    protected override void OnAdded()
    {
        _applicationDispatcher = Element.Dispatcher;
        if (!IsActiveForInput)
        {
            return;
        }

        CreateRealTimeVisuals();
    }

    /// <inheritdoc />
    protected override void OnRemoved()
    {
        DestroyRealTimeVisuals();
        _applicationDispatcher = null;
    }

    /// <inheritdoc />
    protected override void OnIsActiveForInputChanged()
    {
        if (IsActiveForInput)
        {
            CreateRealTimeVisuals();
        }
        else
        {
            DestroyRealTimeVisuals();
        }
    }

    /// <inheritdoc />
    protected override void OnStylusEnter(RawStylusInput rawStylusInput, bool confirmed) => HandleStylusEnterLeave(rawStylusInput, true, confirmed);

    /// <inheritdoc />
    protected override void OnStylusLeave(RawStylusInput rawStylusInput, bool confirmed) => HandleStylusEnterLeave(rawStylusInput, false, confirmed);

    /// <inheritdoc />
    protected override void OnEnabledChanged()
    {
        if (Enabled)
        {
            return;
        }

        AbortAllStrokes();
    }

    /// <inheritdoc />
    protected override void OnStylusDown(RawStylusInput rawStylusInput)
    {
        if (_mainContainerVisual is null || FindStrokeInfo(rawStylusInput.Timestamp) is not null)
        {
            return;
        }

        var strokeInfo = new DynamicRendererStrokeInfo(DrawingAttributes, rawStylusInput.StylusDeviceId, rawStylusInput.Timestamp);
        _strokeInfoList.Add(strokeInfo);
        rawStylusInput.NotifyWhenProcessed(strokeInfo);
        RenderPackets(rawStylusInput.GetStylusPoints(), strokeInfo);
    }

    /// <inheritdoc />
    protected override void OnStylusMove(RawStylusInput rawStylusInput)
    {
        if (_mainContainerVisual is null)
        {
            return;
        }

        var strokeInfo = FindStrokeInfo(rawStylusInput.Timestamp);
        if (strokeInfo is null || strokeInfo.StylusId != rawStylusInput.StylusDeviceId || !strokeInfo.IsTimestampAfter(rawStylusInput.Timestamp))
        {
            return;
        }

        strokeInfo.LastTime = rawStylusInput.Timestamp;
        RenderPackets(rawStylusInput.GetStylusPoints(), strokeInfo);
    }

    /// <inheritdoc />
    protected override void OnStylusUp(RawStylusInput rawStylusInput)
    {
        if (_mainContainerVisual is null)
        {
            return;
        }

        var strokeInfo = FindStrokeInfo(rawStylusInput.Timestamp);
        if (strokeInfo is null || !EndsStroke(strokeInfo, rawStylusInput))
        {
            return;
        }

        strokeInfo.SeenUp = true;
        strokeInfo.LastTime = rawStylusInput.Timestamp;
        rawStylusInput.NotifyWhenProcessed(strokeInfo);
    }

    /// <inheritdoc />
    protected override void OnStylusDownProcessed(object callbackData, bool targetVerified)
    {
        if (callbackData is not DynamicRendererStrokeInfo strokeInfo || targetVerified)
        {
            return;
        }

        TransitionStrokeVisuals(strokeInfo);
    }

    /// <inheritdoc />
    protected override void OnStylusUpProcessed(object callbackData, bool targetVerified)
    {
        if (callbackData is not DynamicRendererStrokeInfo strokeInfo)
        {
            return;
        }

        TransitionStrokeVisuals(strokeInfo);
    }

    /// <summary>Gets whether a stylus is up, which is also the case when the stylus is not known.</summary>
    /// <param name="stylusId">The identifier of the stylus.</param>
    /// <returns>True when the stylus is in the air or unknown.</returns>
    private static bool IsStylusUp(int stylusId)
    {
        var tabletDevices = Tablet.TabletDevices;
        for (var tabletIndex = 0; tabletIndex < tabletDevices.Count; tabletIndex++)
        {
            var stylusDevices = tabletDevices[tabletIndex].StylusDevices;
            for (var stylusIndex = 0; stylusIndex < stylusDevices.Count; stylusIndex++)
            {
                if (stylusDevices[stylusIndex].Id == stylusId)
                {
                    return stylusDevices[stylusIndex].InAir;
                }
            }
        }

        return true;
    }

    /// <summary>Gets whether a stylus up ends a stroke.</summary>
    /// <param name="strokeInfo">The stroke.</param>
    /// <param name="rawStylusInput">The stylus up.</param>
    /// <returns>True when the input belongs to the stylus that draws the stroke, or is an unattributed up that closes it.</returns>
    private static bool EndsStroke(DynamicRendererStrokeInfo strokeInfo, RawStylusInput rawStylusInput) =>
        strokeInfo.StylusId == rawStylusInput.StylusDeviceId
        || (rawStylusInput.StylusDeviceId == 0
            && (strokeInfo.IsReset || (strokeInfo.IsTimestampAfter(rawStylusInput.Timestamp) && IsStylusUp(strokeInfo.StylusId))));

    /// <summary>Aborts the stroke that a stylus entering or leaving the element interrupts.</summary>
    /// <param name="rawStylusInput">The enter or leave.</param>
    /// <param name="isEnter">Whether the stylus entered; otherwise it left.</param>
    /// <param name="isConfirmed">Whether the change is confirmed.</param>
    private void HandleStylusEnterLeave(RawStylusInput rawStylusInput, bool isEnter, bool isConfirmed)
    {
        if (!isConfirmed)
        {
            return;
        }

        var strokeInfo = FindStrokeInfo(rawStylusInput.Timestamp);
        if (strokeInfo is null || rawStylusInput.StylusDeviceId != strokeInfo.StylusId)
        {
            return;
        }

        var interrupted = isEnter ? rawStylusInput.Timestamp > strokeInfo.StartTime : !strokeInfo.SeenUp;
        if (!interrupted)
        {
            return;
        }

        TransitionStrokeVisuals(strokeInfo);
    }

    /// <summary>Draws the segment that new points add to a stroke.</summary>
    /// <param name="stylusPoints">The new points.</param>
    /// <param name="strokeInfo">The stroke.</param>
    private void RenderPackets(StylusPointCollection stylusPoints, DynamicRendererStrokeInfo strokeInfo)
    {
        if (stylusPoints.Count == 0 || _applicationDispatcher is null || strokeInfo.FillBrush is null)
        {
            return;
        }

        var geometry = StrokeAlgorithms.IncrementalGeometry(strokeInfo.LastPoint, stylusPoints, strokeInfo.DrawingAttributes);
        strokeInfo.LastPoint = stylusPoints[^1];
        if (strokeInfo.StrokeCV is null)
        {
            strokeInfo.StrokeCV = new();
            if (!strokeInfo.DrawingAttributes.IsHighlighter)
            {
                strokeInfo.StrokeCV.Opacity = strokeInfo.Opacity;
            }

            _ = _mainRawInkContainerVisual.Children.Add(strokeInfo.StrokeCV);
        }

        var visual = new DrawingVisual();
        var drawingContext = visual.RenderOpen();
        try
        {
            OnDraw(drawingContext, stylusPoints, geometry, strokeInfo.FillBrush);
        }
        finally
        {
            drawingContext.Close();
        }

        _ = strokeInfo.StrokeCV?.Children.Add(visual);
    }

    /// <summary>Ends all strokes that are being drawn and removes their visuals.</summary>
    private void AbortAllStrokes()
    {
        while (_strokeInfoList.Count > 0)
        {
            TransitionStrokeVisuals(_strokeInfoList[0]);
        }
    }

    /// <summary>Ends a stroke and removes its visuals, which hands the ink over to the stroke that the application adds.</summary>
    /// <param name="strokeInfo">The stroke.</param>
    private void TransitionStrokeVisuals(DynamicRendererStrokeInfo strokeInfo)
    {
        _ = _strokeInfoList.Remove(strokeInfo);
        if (strokeInfo.StrokeCV is not null)
        {
            _mainRawInkContainerVisual?.Children.Remove(strokeInfo.StrokeCV);
            strokeInfo.StrokeCV = null;
        }

        strokeInfo.FillBrush = null;
    }

    /// <summary>Finds the stroke that a time belongs to.</summary>
    /// <param name="timestamp">The time.</param>
    /// <returns>The stroke, or none.</returns>
    private DynamicRendererStrokeInfo FindStrokeInfo(int timestamp)
    {
        for (var index = 0; index < _strokeInfoList.Count; index++)
        {
            if (_strokeInfoList[index].IsTimestampWithin(timestamp))
            {
                return _strokeInfoList[index];
            }
        }

        return null;
    }

    /// <summary>Creates the visuals that host the ink.</summary>
    private void CreateInkingVisuals()
    {
        if (_mainContainerVisual is null)
        {
            _mainContainerVisual = new();
            _mainRawInkContainerVisual = new();
            _ = _mainContainerVisual.Children.Add(_mainRawInkContainerVisual);
        }

        if (!IsActiveForInput)
        {
            return;
        }

        CreateRealTimeVisuals();
    }

    /// <summary>Marks the real-time inking visuals as created once the root visual exists.</summary>
    private void CreateRealTimeVisuals()
    {
        if (_mainContainerVisual is null)
        {
            return;
        }

        _realTimeVisualsCreated = true;
    }

    /// <summary>Releases the real-time inking visuals and ends the strokes that use them.</summary>
    private void DestroyRealTimeVisuals()
    {
        if (!_realTimeVisualsCreated)
        {
            return;
        }

        _realTimeVisualsCreated = false;
        AbortAllStrokes();
    }
}

#nullable restore annotations

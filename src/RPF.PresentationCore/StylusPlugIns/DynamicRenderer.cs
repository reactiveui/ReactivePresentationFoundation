// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Input.StylusPlugIns;

#nullable disable annotations

/// <summary>Renders ink as the stylus moves; no stylus input exists on this platform, so nothing is drawn.</summary>
public class DynamicRenderer : StylusPlugIn
{
    /// <summary>Stores the visual that hosts the inking visuals.</summary>
    private ContainerVisual _rootVisual;

    /// <summary>Gets the visual that hosts the ink that is being drawn.</summary>
    public Visual RootVisual => _rootVisual ??= new ContainerVisual();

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
    public virtual void Reset(StylusDevice stylusDevice, StylusPointCollection stylusPoints)
    {
        if (_rootVisual is null || !IsActiveForInput || !IsInAir(stylusDevice))
        {
            return;
        }

        throw new ArgumentException("The stylus must be down to reset the dynamic renderer.", nameof(stylusDevice));
    }

    /// <summary>Gets the dispatcher of the inking thread, which does not exist on this platform.</summary>
    /// <returns>The dispatcher, or none.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "WPF declares GetDispatcher as a protected method.")]
    protected Dispatcher GetDispatcher() => null;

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
    }

    /// <inheritdoc />
    protected override void OnRemoved()
    {
    }

    /// <inheritdoc />
    protected override void OnIsActiveForInputChanged()
    {
    }

    /// <inheritdoc />
    protected override void OnStylusEnter(RawStylusInput rawStylusInput, bool confirmed)
    {
    }

    /// <inheritdoc />
    protected override void OnStylusLeave(RawStylusInput rawStylusInput, bool confirmed)
    {
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged()
    {
    }

    /// <inheritdoc />
    protected override void OnStylusDown(RawStylusInput rawStylusInput)
    {
    }

    /// <inheritdoc />
    protected override void OnStylusMove(RawStylusInput rawStylusInput)
    {
    }

    /// <inheritdoc />
    protected override void OnStylusUp(RawStylusInput rawStylusInput)
    {
    }

    /// <inheritdoc />
    protected override void OnStylusDownProcessed(object callbackData, bool targetVerified)
    {
    }

    /// <inheritdoc />
    protected override void OnStylusUpProcessed(object callbackData, bool targetVerified)
    {
    }

    /// <summary>Gets whether the stylus that drives a reset is in the air.</summary>
    /// <param name="stylusDevice">The stylus, or none for the mouse.</param>
    /// <returns>True when nothing is pressed.</returns>
    private static bool IsInAir(StylusDevice stylusDevice) =>
        stylusDevice?.InAir ?? (Mouse.PrimaryDevice.LeftButton == MouseButtonState.Released);
}

#nullable restore annotations

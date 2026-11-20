// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <content>Panning by touch: the manipulation handlers that scroll the content, with inertia and boundary feedback.</content>
public partial class ScrollViewer
{
    /// <summary>The distance in device independent pixels a manipulation has to move before it starts panning.</summary>
    private const double PrePanTranslation = 3D;

    /// <summary>The farthest the content may be pulled past its boundary by inertia, in device independent pixels.</summary>
    private const double MaxInertiaBoundaryTranslation = 50D;

    /// <summary>The distance past the horizontal boundary before boundary feedback is reported.</summary>
    private const double PreFeedbackTranslationX = 8D;

    /// <summary>The distance past the vertical boundary before boundary feedback is reported.</summary>
    private const double PreFeedbackTranslationY = 5D;

    /// <summary>The time in milliseconds inertia may pass the boundary before it is stopped.</summary>
    private const int InertiaBoundaryMinimumTicks = 100;

    /// <summary>Stores the state of the panning that is going on, or null when none is.</summary>
    private PanningInfo? _panningInfo;

    /// <summary>Stores whether the input that started the manipulation made a tap, which keeps it from panning.</summary>
    private bool _seenTapGesture;

    /// <summary>Stores whether the manipulation must not be cancelled when it ends without panning, because inertia was forced to end.</summary>
    private bool _forceNextManipulationComplete;

    /// <summary>Stores whether the panning properties were bound to the templated parent.</summary>
    private bool _manipulationBindingsInitialized;

    /// <summary>Stores whether a scroll command asked to complete the manipulation that is in inertia.</summary>
    private bool _completeScrollManipulation;

    /// <summary>Tracks whether the system recognized a tap, which makes the next movement a tap rather than a pan.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnStylusSystemGesture(StylusSystemGestureEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _seenTapGesture = e.SystemGesture == SystemGesture.Tap;
    }

    /// <summary>Sets up the manipulation for panning when panning is on and the input is inside the viewport; otherwise cancels it.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnManipulationStarting(ManipulationStartingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _panningInfo = null;
        _seenTapGesture = false;
        var panningMode = PanningMode;
        if (panningMode == PanningMode.None)
        {
            return;
        }

        _completeScrollManipulation = false;
        var viewport = GetTemplateChild(ScrollContentPresenterTemplateName) as ScrollContentPresenter;
        if (!ShouldManipulateScroll(e, viewport))
        {
            _ = e.Cancel();
            _forceNextManipulationComplete = false;
            e.Handled = true;
            return;
        }

        e.Mode = panningMode switch
        {
            PanningMode.HorizontalOnly => ManipulationModes.TranslateX,
            PanningMode.VerticalOnly => ManipulationModes.TranslateY,
            _ => ManipulationModes.Translate,
        };
        e.ManipulationContainer = this;
        _panningInfo = CreatePanningInfo(panningMode, viewport);
        if (!_manipulationBindingsInitialized)
        {
            BindToTemplatedParent(PanningDecelerationProperty);
            BindToTemplatedParent(PanningRatioProperty);
            _manipulationBindingsInitialized = true;
        }

        e.Handled = true;
    }

    /// <summary>Scrolls the content with the manipulation, once the movement is a pan.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnManipulationDelta(ManipulationDeltaEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (_panningInfo is null)
        {
            return;
        }

        if (e.IsInertial && _completeScrollManipulation)
        {
            e.Complete();
        }
        else if (_seenTapGesture)
        {
            // A tap is not a pan, also when the touch device moved a little during the tap.
            _ = e.Cancel();
            _panningInfo = null;
        }
        else
        {
            PanOrStart(e);
        }

        e.Handled = true;
    }

    /// <summary>Lets the manipulation continue with inertia that decelerates as <see cref="PanningDeceleration"/> says, or cancels it when the content was not panned.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnManipulationInertiaStarting(ManipulationInertiaStartingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (_panningInfo is null)
        {
            return;
        }

        if (!_panningInfo.IsPanning && !_forceNextManipulationComplete)
        {
            // Inertia that starts before the content was panned is cancelled.
            _ = e.Cancel();
            _panningInfo = null;
        }
        else
        {
            e.TranslationBehavior.DesiredDeceleration = PanningDeceleration;
        }

        e.Handled = true;
    }

    /// <summary>Ends the panning, and cancels a manipulation that ended before the content was panned.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnManipulationCompleted(ManipulationCompletedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (_panningInfo is null)
        {
            return;
        }

        if (!(e.IsInertial && _completeScrollManipulation))
        {
            CompletePanning(e);
        }

        _panningInfo = null;
        _completeScrollManipulation = false;
        e.Handled = true;
    }

    /// <summary>Reports the translation past the boundary as boundary feedback once it is large enough, and ends it when the content is back.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="info">The panning state.</param>
    private static void ReportBoundaryFeedback(ManipulationDeltaEventArgs e, PanningInfo info)
    {
        var unusedX = info.UnusedTranslation.X;
        if (!info.InHorizontalFeedback && ScrollDoubleUtil.LessThan(Math.Abs(unusedX), PreFeedbackTranslationX))
        {
            unusedX = 0;
        }

        info.InHorizontalFeedback = !ScrollDoubleUtil.AreClose(unusedX, 0);
        var unusedY = info.UnusedTranslation.Y;
        if (!info.InVerticalFeedback && ScrollDoubleUtil.LessThan(Math.Abs(unusedY), PreFeedbackTranslationY))
        {
            unusedY = 0;
        }

        info.InVerticalFeedback = !ScrollDoubleUtil.AreClose(unusedY, 0);
        if (!info.InHorizontalFeedback && !info.InVerticalFeedback)
        {
            return;
        }

        e.ReportBoundaryFeedback(new(new(unusedX, unusedY), 0.0, new(1.0, 1.0), default));
        if (!e.IsInertial || info.InertiaBoundaryBeginTimestamp != 0)
        {
            return;
        }

        info.InertiaBoundaryBeginTimestamp = Environment.TickCount;
    }

    /// <summary>Splits a delta of the translation into the part that scrolls and the part that is past the boundary.</summary>
    /// <param name="delta">The change of the translation.</param>
    /// <param name="unused">The translation past the boundary so far.</param>
    /// <param name="offset">The current offset.</param>
    /// <param name="scrollableLength">The largest offset.</param>
    /// <returns>The part of the delta that scrolls and the new translation past the boundary.</returns>
    private static (double Delta, double Unused) ApplyBoundary(double delta, double unused, double offset, double scrollableLength)
    {
        if (ScrollDoubleUtil.AreClose(scrollableLength, 0))
        {
            // Nothing scrolls in this direction, so there is no feedback either.
            return (0, 0);
        }

        if ((ScrollDoubleUtil.GreaterThanZero(delta) && ScrollDoubleUtil.IsZero(offset))
            || (ScrollDoubleUtil.LessThan(delta, 0) && ScrollDoubleUtil.AreClose(offset, scrollableLength)))
        {
            // The content is at the boundary and the delta goes on past it.
            return (0, unused + delta);
        }

        if (ScrollDoubleUtil.LessThan(delta, 0) && ScrollDoubleUtil.GreaterThanZero(unused))
        {
            // The content is past the boundary in the positive direction and the delta comes back.
            var newUnused = Math.Max(unused + delta, 0);
            return (delta + unused - newUnused, newUnused);
        }

        if (ScrollDoubleUtil.GreaterThan(delta, 0) && ScrollDoubleUtil.LessThan(unused, 0))
        {
            // The content is past the boundary in the negative direction and the delta comes back.
            var newUnused = Math.Min(unused + delta, 0);
            return (delta + unused - newUnused, newUnused);
        }

        return (delta, unused);
    }

    /// <summary>Checks whether the movement is large enough, and in the right direction for the panning mode, to start panning.</summary>
    /// <param name="panningMode">The panning mode.</param>
    /// <param name="translation">The translation since the manipulation started.</param>
    /// <param name="cancelManipulation">Set to whether the manipulation has to be cancelled because it goes the other way.</param>
    /// <returns>Whether panning starts.</returns>
    private static bool CanStartScrollManipulation(PanningMode panningMode, Vector translation, out bool cancelManipulation)
    {
        cancelManipulation = false;
        if (panningMode == PanningMode.None)
        {
            cancelManipulation = true;
            return false;
        }

        var validX = ScrollDoubleUtil.GreaterThan(Math.Abs(translation.X), PrePanTranslation);
        var validY = ScrollDoubleUtil.GreaterThan(Math.Abs(translation.Y), PrePanTranslation);
        var absoluteX = Math.Abs(translation.X);
        var absoluteY = Math.Abs(translation.Y);
        return panningMode switch
        {
            PanningMode.HorizontalFirst => StartsInFirstDirection(validX, validY, ScrollDoubleUtil.GreaterThanOrClose(absoluteX, absoluteY), out cancelManipulation),
            PanningMode.VerticalFirst => StartsInFirstDirection(validY, validX, ScrollDoubleUtil.GreaterThanOrClose(absoluteY, absoluteX), out cancelManipulation),
            _ => IsDirectionValid(panningMode, validX, validY),
        };
    }

    /// <summary>Checks whether a panning mode that does not prefer a direction starts: the movement has to be large enough in a direction it allows.</summary>
    /// <param name="panningMode">The panning mode.</param>
    /// <param name="validX">Whether the horizontal movement is large enough.</param>
    /// <param name="validY">Whether the vertical movement is large enough.</param>
    /// <returns>Whether panning starts.</returns>
    private static bool IsDirectionValid(PanningMode panningMode, bool validX, bool validY) =>
        (panningMode == PanningMode.Both && (validX || validY))
        || (panningMode == PanningMode.HorizontalOnly && validX)
        || (panningMode == PanningMode.VerticalOnly && validY);

    /// <summary>Decides a first-direction panning mode: it starts in the first direction and is cancelled when the other direction is moved first.</summary>
    /// <param name="validFirst">Whether the movement in the first direction is large enough.</param>
    /// <param name="validOther">Whether the movement in the other direction is large enough.</param>
    /// <param name="firstIsBigger">Whether the movement in the first direction is at least as large as in the other.</param>
    /// <param name="cancelManipulation">Set to whether the manipulation has to be cancelled.</param>
    /// <returns>Whether panning starts.</returns>
    private static bool StartsInFirstDirection(bool validFirst, bool validOther, bool firstIsBigger, out bool cancelManipulation)
    {
        var starts = validFirst && firstIsBigger;
        cancelManipulation = !starts && validOther;
        return starts;
    }

    /// <summary>Creates the panning state from the current offsets and the size of the viewport in pixels for each offset unit.</summary>
    /// <param name="panningMode">The panning mode.</param>
    /// <param name="viewport">The scroll content presenter, or null when the template has none.</param>
    /// <returns>The panning state.</returns>
    private PanningInfo CreatePanningInfo(PanningMode panningMode, ScrollContentPresenter? viewport)
    {
        // The offsets count in pixels or in items; one more than the viewport covers the item that is partly visible.
        var viewportWidth = ViewportWidth + 1D;
        var viewportHeight = ViewportHeight + 1D;
        var width = viewport?.ActualWidth ?? ActualWidth;
        var height = viewport?.ActualHeight ?? ActualHeight;
        return new()
        {
            OriginalHorizontalOffset = HorizontalOffset,
            OriginalVerticalOffset = VerticalOffset,
            PanningMode = panningMode,
            DeltaPerHorizontalOffset = ScrollDoubleUtil.AreClose(viewportWidth, 0) ? 0 : width / viewportWidth,
            DeltaPerVerticalOffset = ScrollDoubleUtil.AreClose(viewportHeight, 0) ? 0 : height / viewportHeight,
        };
    }

    /// <summary>Checks whether the manipulation is from the presentation source of the viewer and all its manipulators are inside the viewport.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="viewport">The scroll content presenter, or null when the template has none.</param>
    /// <returns>Whether the viewer pans with the manipulation.</returns>
    private bool ShouldManipulateScroll(ManipulationStartingEventArgs e, ScrollContentPresenter? viewport)
    {
        if (!IsUnderSamePresentationSource(e.OriginalSource as DependencyObject))
        {
            return false;
        }

        if (viewport is null)
        {
            return true;
        }

        var viewportTransform = TransformToDescendant(viewport);
        var viewportWidth = viewport.ActualWidth;
        var viewportHeight = viewport.ActualHeight;
        foreach (var manipulator in e.Manipulators)
        {
            var position = viewportTransform.Transform(manipulator.GetPosition(this));
            if (ScrollDoubleUtil.LessThan(position.X, 0) || ScrollDoubleUtil.LessThan(position.Y, 0)
                || ScrollDoubleUtil.GreaterThan(position.X, viewportWidth) || ScrollDoubleUtil.GreaterThan(position.Y, viewportHeight))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether an element is presented by the same presentation source as the viewer.</summary>
    /// <param name="element">The element, which is usually the original source of an event.</param>
    /// <returns>Whether both are presented by the same source.</returns>
    private bool IsUnderSamePresentationSource(DependencyObject? element)
    {
        var source = element is Visual visual ? PresentationSource.FromVisual(visual) : null;
        return source is not null && ReferenceEquals(source, PresentationSource.FromVisual(this));
    }

    /// <summary>Scrolls with the manipulation when it is a pan already or becomes one, and cancels it when the movement is in the wrong direction.</summary>
    /// <param name="e">The event data.</param>
    private void PanOrStart(ManipulationDeltaEventArgs e)
    {
        var info = _panningInfo!;
        if (!info.IsPanning)
        {
            if (!CanStartScrollManipulation(info.PanningMode, e.CumulativeManipulation.Translation, out var cancelManipulation))
            {
                if (cancelManipulation)
                {
                    _ = e.Cancel();
                    _panningInfo = null;
                }

                return;
            }

            info.IsPanning = true;
        }

        ManipulateScroll(e);
    }

    /// <summary>Ends a panning that completed: inertia that stopped on its own, forced completion, or no panning at all.</summary>
    /// <param name="e">The event data.</param>
    private void CompletePanning(ManipulationCompletedEventArgs e)
    {
        var info = _panningInfo!;
        if (e.IsInertial && !ScrollDoubleUtil.AreClose(e.FinalVelocities.LinearVelocity, default) && !IsPastInertialLimit())
        {
            // Inertia that ends while it still moves was forced to end by another manipulation, which must not be cancelled.
            _forceNextManipulationComplete = true;
            return;
        }

        if (!e.IsInertial && !info.IsPanning && !_forceNextManipulationComplete)
        {
            // A manipulation that ends before the content was panned is cancelled.
            _ = e.Cancel();
        }

        _forceNextManipulationComplete = false;
    }

    /// <summary>Scrolls the content with a delta of the manipulation, and reports the part of it that went past the boundary.</summary>
    /// <param name="e">The event data.</param>
    private void ManipulateScroll(ManipulationDeltaEventArgs e)
    {
        var info = _panningInfo!;
        var panningMode = info.PanningMode;
        if (panningMode != PanningMode.VerticalOnly)
        {
            ManipulateScroll(e.DeltaManipulation.Translation.X, e.CumulativeManipulation.Translation.X, true);
        }

        if (panningMode != PanningMode.HorizontalOnly)
        {
            ManipulateScroll(e.DeltaManipulation.Translation.Y, e.CumulativeManipulation.Translation.Y, false);
        }

        if (e.IsInertial && IsPastInertialLimit())
        {
            e.Complete();
            return;
        }

        ReportBoundaryFeedback(e, info);
    }

    /// <summary>Scrolls in one direction, or adds the delta to the unused translation when the content is at its boundary.</summary>
    /// <param name="delta">The change of the translation since the previous event.</param>
    /// <param name="cumulativeTranslation">The translation since the manipulation started.</param>
    /// <param name="isHorizontal">Whether the direction is horizontal.</param>
    private void ManipulateScroll(double delta, double cumulativeTranslation, bool isHorizontal)
    {
        var info = _panningInfo!;
        var unused = isHorizontal ? info.UnusedTranslation.X : info.UnusedTranslation.Y;
        var offset = isHorizontal ? HorizontalOffset : VerticalOffset;
        var scrollableLength = isHorizontal ? ScrollableWidth : ScrollableHeight;
        (delta, unused) = ApplyBoundary(delta, unused, offset, scrollableLength);
        if (isHorizontal)
        {
            if (!ScrollDoubleUtil.AreClose(delta, 0))
            {
                ScrollToHorizontalOffset(info.OriginalHorizontalOffset - Math.Round(PanningRatio * cumulativeTranslation / info.DeltaPerHorizontalOffset));
            }

            info.UnusedTranslation = new(unused, info.UnusedTranslation.Y);
            return;
        }

        if (!ScrollDoubleUtil.AreClose(delta, 0))
        {
            ScrollToVerticalOffset(info.OriginalVerticalOffset - Math.Round(PanningRatio * cumulativeTranslation / info.DeltaPerVerticalOffset));
        }

        info.UnusedTranslation = new(info.UnusedTranslation.X, unused);
    }

    /// <summary>Checks whether the translation past the boundary by inertia is beyond what is allowed.</summary>
    /// <returns>Whether inertia has to end.</returns>
    private bool IsPastInertialLimit()
    {
        var info = _panningInfo!;
        if (Math.Abs(Environment.TickCount - info.InertiaBoundaryBeginTimestamp) < InertiaBoundaryMinimumTicks)
        {
            return false;
        }

        return ScrollDoubleUtil.GreaterThanOrClose(Math.Abs(info.UnusedTranslation.X), MaxInertiaBoundaryTranslation)
            || ScrollDoubleUtil.GreaterThanOrClose(Math.Abs(info.UnusedTranslation.Y), MaxInertiaBoundaryTranslation);
    }

    /// <summary>The state of a panning that is going on.</summary>
    private sealed class PanningInfo
    {
        /// <summary>Gets or sets the panning mode.</summary>
        internal PanningMode PanningMode { get; set; }

        /// <summary>Gets or sets the horizontal offset when the manipulation started.</summary>
        internal double OriginalHorizontalOffset { get; set; }

        /// <summary>Gets or sets the vertical offset when the manipulation started.</summary>
        internal double OriginalVerticalOffset { get; set; }

        /// <summary>Gets or sets the pixels for each unit of the horizontal offset.</summary>
        internal double DeltaPerHorizontalOffset { get; set; }

        /// <summary>Gets or sets the pixels for each unit of the vertical offset.</summary>
        internal double DeltaPerVerticalOffset { get; set; }

        /// <summary>Gets or sets whether the content is panned already.</summary>
        internal bool IsPanning { get; set; }

        /// <summary>Gets or sets the translation past the boundary.</summary>
        internal Vector UnusedTranslation { get; set; }

        /// <summary>Gets or sets whether horizontal boundary feedback is going on.</summary>
        internal bool InHorizontalFeedback { get; set; }

        /// <summary>Gets or sets whether vertical boundary feedback is going on.</summary>
        internal bool InVerticalFeedback { get; set; }

        /// <summary>Gets or sets the time inertia first went past the boundary.</summary>
        internal int InertiaBoundaryBeginTimestamp { get; set; }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/ManipulationLogic.cs.
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Follows the position and size of the manipulation container, so that a change of the layout updates the manipulation.</summary>
internal sealed partial class ManipulationLogic
{
    /// <summary>The tolerance of the comparison of the cached container position and size.</summary>
    private const double LayoutTolerance = 1e-6;

    /// <summary>The pivot point that detects a change of the position or size; the odd value makes a coincidence rare.</summary>
    private static readonly Point LayoutUpdateDetectionPivotPoint = new(-10234.1234, -10234.1234);

    /// <summary>Stores the handlers of the container layout notification.</summary>
    private EventHandler<EventArgs> _containerLayoutUpdated;

    /// <summary>Stores the position of the detection pivot point in the container.</summary>
    private Point _containerPivotPoint;

    /// <summary>Stores the size of the container.</summary>
    private Size _containerSize;

    /// <summary>Stores the root of the container.</summary>
    private UIElement _root;

    /// <summary>Occurs when the position or size of the container changed.</summary>
    internal event EventHandler<EventArgs> ContainerLayoutUpdated
    {
        add
        {
            var wasNull = _containerLayoutUpdated is null;
            _containerLayoutUpdated += value;

            // The first handler subscribes to the layout notification.
            if (!wasNull || _containerLayoutUpdated is null)
            {
                return;
            }

            SubscribeToLayoutUpdated();
        }

        remove
        {
            var wasNull = _containerLayoutUpdated is null;
            _containerLayoutUpdated -= value;

            // The last handler unsubscribes from the layout notification.
            if (wasNull || _containerLayoutUpdated is not null)
            {
                return;
            }

            UnsubscribeFromLayoutUpdated();
        }
    }

    /// <summary>Compares two numbers with the tolerance of the layout comparison.</summary>
    /// <param name="left">The first number.</param>
    /// <param name="right">The second number.</param>
    /// <returns>Whether the numbers are close.</returns>
    private static bool AreClose(double left, double right) => Math.Abs(left - right) <= LayoutTolerance;

    /// <summary>Changes the container and the cached values that detect a change of its layout.</summary>
    /// <param name="newContainer">The new container, or null.</param>
    private void SetContainer(IInputElement newContainer)
    {
        UnsubscribeFromLayoutUpdated();
        _containerPivotPoint = default;
        _containerSize = default;
        _root = null;
        _currentContainer = newContainer;
        if (newContainer is null)
        {
            return;
        }

        if (newContainer is Visual visual)
        {
            _root = PresentationSource.FromVisual(visual)?.RootVisual as UIElement;
        }

        if (_containerLayoutUpdated is null)
        {
            return;
        }

        SubscribeToLayoutUpdated();
    }

    /// <summary>Subscribes to the layout notification of the container.</summary>
    private void SubscribeToLayoutUpdated() => (_currentContainer as UIElement)?.LayoutUpdated += OnLayoutUpdated;

    /// <summary>Unsubscribes from the layout notification of the container.</summary>
    private void UnsubscribeFromLayoutUpdated() => (_currentContainer as UIElement)?.LayoutUpdated -= OnLayoutUpdated;

    /// <summary>Raises the container layout notification when the position or size of the container changed since the previous layout.</summary>
    /// <param name="sender">The container.</param>
    /// <param name="e">The event data.</param>
    private void OnLayoutUpdated(object sender, EventArgs e)
    {
        if (!UpdateCachedPositionAndSize())
        {
            return;
        }

        _containerLayoutUpdated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Updates the cached position and size of the container.</summary>
    /// <returns>Whether the position or size changed.</returns>
    private bool UpdateCachedPositionAndSize()
    {
        // A change of the size shows in the render size. A change of the position shows in the position of a point far outside of the window in the container,
        // which does not notice a rotation about that point, but that is rare.
        if (_root is null || _currentContainer is not UIElement container)
        {
            return false;
        }

        var renderSize = container.RenderSize;
        var translatedPivotPoint = _root.TranslatePoint(LayoutUpdateDetectionPivotPoint, container);
        var changed = !AreClose(renderSize.Width, _containerSize.Width)
            || !AreClose(renderSize.Height, _containerSize.Height)
            || !AreClose(translatedPivotPoint.X, _containerPivotPoint.X)
            || !AreClose(translatedPivotPoint.Y, _containerPivotPoint.Y);
        if (changed)
        {
            _containerSize = renderSize;
            _containerPivotPoint = translatedPivotPoint;
        }

        return changed;
    }
}

#nullable restore annotations

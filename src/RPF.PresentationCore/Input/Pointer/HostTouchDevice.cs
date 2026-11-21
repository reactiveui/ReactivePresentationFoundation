// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>A touch device that reports the contacts a host delivers, and is backed by the stylus device of the contact.</summary>
internal sealed class HostTouchDevice : TouchDevice
{
    /// <summary>The factor that turns the size of the contact into the distance from its center to its edge.</summary>
    private const double Half = 0.5;

    /// <summary>Stores the number of touch devices that are active, the first of which is the primary one.</summary>
    [ThreadStatic]
    private static int _activeCount;

    /// <summary>Stores the root element that is hit tested to find the element under the contact.</summary>
    private readonly UIElement _root;

    /// <summary>Stores the action that the latest report described.</summary>
    private TouchAction _lastAction = TouchAction.Move;

    /// <summary>Initializes a new instance of the <see cref="HostTouchDevice"/> class.</summary>
    /// <param name="id">The contact identifier.</param>
    /// <param name="stylus">The stylus device of the contact.</param>
    /// <param name="root">The root element that receives the input.</param>
    internal HostTouchDevice(int id, StylusDevice stylus, UIElement root)
        : base(id)
    {
        Stylus = stylus;
        _root = root;
    }

    /// <summary>Gets whether this is the first contact that is down, which is the one that is promoted to the mouse.</summary>
    internal bool IsPrimary { get; private set; }

    /// <summary>Gets or sets the size of the contact area in device independent pixels relative to the root element, which is empty when the host reports none.</summary>
    internal Size ContactSize { get; set; }

    /// <summary>Gets or sets the action that runs when the manipulation of the contact ended as cancelled, which hands the contact back to the mouse promotion.</summary>
    internal Action<HostTouchDevice>? ManipulationCancelled { get; set; }

    /// <summary>Gets whether a handler of the touch down handled it.</summary>
    internal bool DownHandled { get; private set; }

    /// <summary>Gets whether the contact is promoted to the mouse rather than to a manipulation.</summary>
    internal bool PromotingToOther { get; private set; } = true;

    /// <summary>Gets the stylus device of the contact.</summary>
    internal StylusDevice Stylus { get; }

    /// <summary>Gets the points of the contact since its last report.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The points.</returns>
    public override TouchPointCollection GetIntermediateTouchPoints(IInputElement relativeTo)
    {
        var result = new TouchPointCollection();
        var points = Stylus.GetStylusPoints(relativeTo);
        var rootPoints = Stylus.RootPoints;
        for (var index = 0; index < points.Count; index++)
        {
            var position = new Point(points[index].X, points[index].Y);
            result.Add(new(this, position, GetBounds(relativeTo, new(rootPoints[index].X, rootPoints[index].Y), position), _lastAction));
        }

        return result;
    }

    /// <summary>Gets the current point of the contact.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The point.</returns>
    public override TouchPoint GetTouchPoint(IInputElement relativeTo)
    {
        var position = Stylus.GetPosition(relativeTo);
        return new(this, position, GetBounds(relativeTo, Stylus.RootPosition, position), _lastAction);
    }

    /// <summary>Begins the contact and makes it the primary contact when no other contact is down.</summary>
    internal void Begin()
    {
        Activate();
        _activeCount++;
        IsPrimary = _activeCount == 1;
        PromotingToOther = true;
    }

    /// <summary>Ends the contact.</summary>
    internal void End()
    {
        if (!IsActive)
        {
            return;
        }

        Deactivate();
        _activeCount--;
        IsPrimary = false;
        DownHandled = false;
        PromotingToOther = true;
        MousePromotionSuspended = false;
    }

    /// <summary>Reports that the contact went down.</summary>
    /// <returns>Whether a handler handled the touch down.</returns>
    internal bool Down()
    {
        _lastAction = TouchAction.Down;
        DownHandled = ReportDown();
        return DownHandled;
    }

    /// <summary>Reports that the contact moved.</summary>
    /// <returns>Whether a handler handled the touch move.</returns>
    internal bool Move()
    {
        _lastAction = TouchAction.Move;
        return ReportMove();
    }

    /// <summary>Reports that the contact went up.</summary>
    /// <returns>Whether a handler handled the touch up.</returns>
    internal bool Up()
    {
        _lastAction = TouchAction.Up;
        return ReportUp();
    }

    /// <inheritdoc />
    internal override UIElement GetHitTestRoot() => _root;

    /// <inheritdoc />
    protected override void OnManipulationEnded(bool cancel)
    {
        base.OnManipulationEnded(cancel);
        PromotingToOther = cancel;
        if (!cancel)
        {
            return;
        }

        ManipulationCancelled?.Invoke(this);
    }

    /// <inheritdoc />
    protected override void OnManipulationStarted()
    {
        base.OnManipulationStarted();
        PromotingToOther = false;
    }

    /// <summary>Gets the area of the contact: a rectangle of the contact size centered on the contact, in the coordinates of an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <param name="rootPosition">The position of the contact relative to the root element.</param>
    /// <param name="position">The position of the contact relative to the element.</param>
    /// <returns>The bounds, which are empty at the position when the host reports no contact size.</returns>
    private Rect GetBounds(IInputElement relativeTo, Point rootPosition, Point position)
    {
        var size = ContactSize;
        if (size.IsEmpty || size.Width <= 0 || size.Height <= 0)
        {
            return new(position, default(Size));
        }

        var corner = PointerGeometry.FromRoot(new(rootPosition.X - (size.Width * Half), rootPosition.Y - (size.Height * Half)), relativeTo);
        var opposite = PointerGeometry.FromRoot(new(rootPosition.X + (size.Width * Half), rootPosition.Y + (size.Height * Half)), relativeTo);
        return new(corner, opposite);
    }
}

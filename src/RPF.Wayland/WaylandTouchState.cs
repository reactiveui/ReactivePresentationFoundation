// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;

namespace RPF.Wayland;

/// <summary>Collects the events of the touch contacts until the compositor ends a frame, and turns each frame into host touch samples that carry the shape.</summary>
/// <param name="emit">Receives the samples in order.</param>
internal sealed class WaylandTouchState(Action<WaylandTouchSample> emit)
{
    /// <summary>The number of degrees in half a turn, which converts the orientation to radians.</summary>
    private const double DegreesPerHalfTurn = 180;

    /// <summary>The contacts that are down, by contact id.</summary>
    private readonly Dictionary<int, Contact> _contacts = [];

    /// <summary>Gets the number of contacts that are down.</summary>
    internal int Count => _contacts.Count;

    /// <summary>Calculates the extent of the contact ellipse along the two axes of the surface.</summary>
    /// <param name="major">The major diameter.</param>
    /// <param name="minor">The minor diameter.</param>
    /// <param name="orientation">The angle in degrees between the major axis and the vertical axis of the surface.</param>
    /// <returns>The width and the height of the rectangle that surrounds the ellipse.</returns>
    internal static (float Width, float Height) BoundingSize(double major, double minor, double orientation)
    {
        if (major <= 0 || minor <= 0)
        {
            return (0F, 0F);
        }

        var angle = orientation * Math.PI / DegreesPerHalfTurn;
        var sine = Math.Sin(angle);
        var cosine = Math.Cos(angle);
        var width = Math.Sqrt((major * major * sine * sine) + (minor * minor * cosine * cosine));
        var height = Math.Sqrt((major * major * cosine * cosine) + (minor * minor * sine * sine));
        return ((float)width, (float)height);
    }

    /// <summary>Starts a contact.</summary>
    /// <param name="id">The contact id.</param>
    /// <param name="surface">The surface id.</param>
    /// <param name="x">The x position in surface units.</param>
    /// <param name="y">The y position in surface units.</param>
    internal void Down(int id, uint surface, double x, double y) =>
        _contacts[id] = new() { Surface = surface, X = x, Y = y, Pending = InputPacket.PointerPressed };

    /// <summary>Moves a contact.</summary>
    /// <param name="id">The contact id.</param>
    /// <param name="x">The x position in surface units.</param>
    /// <param name="y">The y position in surface units.</param>
    internal void Motion(int id, double x, double y)
    {
        if (!_contacts.TryGetValue(id, out var contact))
        {
            return;
        }

        contact.X = x;
        contact.Y = y;
        contact.MarkMoved();
    }

    /// <summary>Records the shape of a contact, which applies to the sample of the frame.</summary>
    /// <param name="id">The contact id.</param>
    /// <param name="major">The major diameter in surface units.</param>
    /// <param name="minor">The minor diameter in surface units.</param>
    internal void Shape(int id, double major, double minor)
    {
        if (!_contacts.TryGetValue(id, out var contact))
        {
            return;
        }

        contact.Major = major;
        contact.Minor = minor;
        contact.MarkMoved();
    }

    /// <summary>Records the orientation of a contact, which applies to the sample of the frame.</summary>
    /// <param name="id">The contact id.</param>
    /// <param name="degrees">The angle in degrees between the major axis and the vertical axis.</param>
    internal void Orientation(int id, double degrees)
    {
        if (!_contacts.TryGetValue(id, out var contact))
        {
            return;
        }

        contact.Orientation = degrees;
        contact.MarkMoved();
    }

    /// <summary>Ends a contact, after the changes the contact had in this frame.</summary>
    /// <param name="id">The contact id.</param>
    internal void Up(int id)
    {
        if (!_contacts.Remove(id, out var contact))
        {
            return;
        }

        Emit(id, contact);
        contact.Pending = InputPacket.PointerReleased;
        Emit(id, contact);
    }

    /// <summary>Ends a frame: every contact that changed becomes a sample.</summary>
    internal void Frame()
    {
        foreach (var pair in _contacts)
        {
            Emit(pair.Key, pair.Value);
        }
    }

    /// <summary>Cancels every contact.</summary>
    internal void Cancel()
    {
        foreach (var pair in _contacts)
        {
            pair.Value.Pending = InputPacket.PointerCanceled;
            Emit(pair.Key, pair.Value);
        }

        _contacts.Clear();
    }

    /// <summary>Hands the pending change of a contact on.</summary>
    /// <param name="id">The contact id.</param>
    /// <param name="contact">The contact.</param>
    private void Emit(int id, Contact contact)
    {
        if (contact.Pending == 0)
        {
            return;
        }

        var (width, height) = BoundingSize(contact.Major, contact.Minor, contact.Orientation);
        emit(new(contact.Pending, id, contact.Surface, contact.X, contact.Y, width, height));
        contact.Pending = 0;
    }

    /// <summary>The state of one contact.</summary>
    private sealed class Contact
    {
        /// <summary>Gets or sets the surface the contact started on.</summary>
        internal uint Surface { get; set; }

        /// <summary>Gets or sets the x position in surface units.</summary>
        internal double X { get; set; }

        /// <summary>Gets or sets the y position in surface units.</summary>
        internal double Y { get; set; }

        /// <summary>Gets or sets the major diameter of the contact ellipse.</summary>
        internal double Major { get; set; }

        /// <summary>Gets or sets the minor diameter of the contact ellipse.</summary>
        internal double Minor { get; set; }

        /// <summary>Gets or sets the angle between the major axis and the vertical axis in degrees.</summary>
        internal double Orientation { get; set; }

        /// <summary>Gets or sets the pointer kind that the next sample has, or 0 when nothing changed.</summary>
        internal uint Pending { get; set; }

        /// <summary>Makes the next sample a motion, unless a press is still waiting for its frame.</summary>
        internal void MarkMoved() => Pending = Pending == 0 ? InputPacket.PointerMoved : Pending;
    }
}

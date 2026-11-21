// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace RPF.Presentation.Input;

/// <summary>
/// Turns the pen and touch reports of a host window into the WPF stylus and touch pipeline: tablet and stylus devices, the stylus and touch
/// routed events, stylus plug-ins, system gestures, manipulations and the promotion to the mouse. This type is an RPF addition that has no
/// WPF counterpart; WPF feeds the same pipeline from window messages.
/// </summary>
public sealed partial class HostPointerProcessor : IDisposable
{
    /// <summary>The interval of the timer that detects holds.</summary>
    private const int HoldTimerInterval = 100;

    /// <summary>The highest pressure a stylus point reports, which a pressure of 1 maps to.</summary>
    private const float MaximumPressure = 1F;

    /// <summary>The number of tenths of a degree in a full turn, which maps a signed tilt to the unsigned tilt orientation of a stylus point.</summary>
    private const int TiltOffsetTenths = 3600;

    /// <summary>The factor that converts degrees to the tenths of a degree a stylus point stores.</summary>
    private const float TenthsPerDegree = 10F;

    /// <summary>The root element that receives the input.</summary>
    private readonly UIElement _root;

    /// <summary>Receives the mouse input that unhandled pen and touch input is promoted to.</summary>
    private readonly IHostPointerPromotion? _promotion;

    /// <summary>The contacts that are in range or down.</summary>
    private readonly Dictionary<(HostPointerDevice Kind, int Id), PointerContact> _contacts = [];

    /// <summary>The timer that detects holds while a contact is down.</summary>
    private DispatcherTimer? _holdTimer;

    /// <summary>Whether the processor was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="HostPointerProcessor"/> class that does not promote input to the mouse.</summary>
    /// <param name="root">The root element that receives the input; the positions of the reports are relative to it.</param>
    public HostPointerProcessor(UIElement root)
        : this(root, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HostPointerProcessor"/> class.</summary>
    /// <param name="root">The root element that receives the input; the positions of the reports are relative to it.</param>
    /// <param name="promotion">Receives the mouse input that unhandled input is promoted to, or null to not promote.</param>
    public HostPointerProcessor(UIElement root, IHostPointerPromotion? promotion)
    {
        ArgumentNullException.ThrowIfNull(root);
        _root = root;
        _promotion = promotion;
        StylusInputRegistry.Acquire();
    }

    /// <summary>Processes one pen or touch report of the host.</summary>
    /// <param name="report">The report. Reports of the mouse are ignored; the host delivers them through its mouse path.</param>
    /// <exception cref="ObjectDisposedException">The processor was disposed.</exception>
    /// <exception cref="InvalidOperationException">The position of the report is not finite.</exception>
    public void Process(in HostPointerReport report)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _root.VerifyAccess();
        if (report.Device == HostPointerDevice.Mouse)
        {
            return;
        }

        if (!double.IsFinite(report.Position.X) || !double.IsFinite(report.Position.Y))
        {
            throw new InvalidOperationException("The position of a pen or touch report must be finite.");
        }

        if (report.Device == HostPointerDevice.Touch)
        {
            ProcessTouch(report);
            return;
        }

        ProcessPen(report);
    }

    /// <summary>Advances the clock of the gesture detection, which raises the hold gesture of a contact that stayed down and still.</summary>
    /// <param name="timestamp">The current time in milliseconds, on the clock of the report timestamps.</param>
    public void AdvanceTime(int timestamp)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (var contact in SnapshotContacts())
        {
            DetectHold(contact, timestamp);
        }
    }

    /// <summary>Releases the contacts of the processor and removes the devices that no processor uses any more.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _holdTimer?.Stop();
        foreach (var contact in SnapshotContacts())
        {
            CancelContact(contact, Environment.TickCount);
        }

        _contacts.Clear();
        StylusInputRegistry.Release();
    }

    /// <summary>Creates the stylus point of a report, relative to the root element.</summary>
    /// <param name="stylus">The stylus device the point is for.</param>
    /// <param name="report">The report.</param>
    /// <returns>The stylus point collection that holds the point.</returns>
    private static StylusPointCollection CreatePoints(StylusDevice stylus, in HostPointerReport report)
    {
        var pressure = Math.Clamp(report.Pressure, 0F, MaximumPressure);
        var description = stylus.PointDescription;
        int[]? extra = null;
        if (report.Device == HostPointerDevice.Pen)
        {
            extra = [ToTiltOrientation(report.TiltX), ToTiltOrientation(report.TiltY)];
        }

        var point = new StylusPoint(report.Position.X, report.Position.Y, pressure, description, extra);
        return new(description) { point };
    }

    /// <summary>Converts a signed tilt in degrees to the unsigned orientation in tenths of a degree that a stylus point stores.</summary>
    /// <param name="degrees">The tilt in degrees.</param>
    /// <returns>The orientation from 0 to 3599.</returns>
    private static int ToTiltOrientation(float degrees)
    {
        var tenths = (int)Math.Round(degrees * TenthsPerDegree);
        return ((tenths % TiltOffsetTenths) + TiltOffsetTenths) % TiltOffsetTenths;
    }

    /// <summary>Raises a preview event and, when it is not handled, its bubbling event on the target of a stylus.</summary>
    /// <param name="stylus">The stylus device.</param>
    /// <param name="preview">The data of the tunneling event.</param>
    /// <param name="main">The data of the bubbling event.</param>
    /// <returns>Whether a handler handled the event.</returns>
    private static bool RaisePair(StylusDevice stylus, StylusEventArgs preview, StylusEventArgs main)
    {
        var target = stylus.Target;
        if (target is null)
        {
            return false;
        }

        return StylusDevice.Stage(preview, target) || StylusDevice.Stage(main, target);
    }

    /// <summary>Copies the contacts so a handler that ends a contact cannot change the collection that is enumerated.</summary>
    /// <returns>The contacts.</returns>
    private List<PointerContact> SnapshotContacts() => new(_contacts.Values);

    /// <summary>Gets or creates the contact of a report.</summary>
    /// <param name="report">The report.</param>
    /// <returns>The contact.</returns>
    private PointerContact GetContact(in HostPointerReport report)
    {
        if (_contacts.TryGetValue((report.Device, report.PointerId), out var existing))
        {
            return existing;
        }

        var stylus = StylusInputRegistry.GetDevice(report.Device, report.PointerId);
        var touch = report.Device == HostPointerDevice.Touch ? new HostTouchDevice(report.PointerId, stylus, _root) : null;
        var contact = new PointerContact(stylus, touch);
        if (touch is not null)
        {
            touch.ManipulationCancelled = _ => OnManipulationCancelled(contact);
        }

        _contacts[(report.Device, report.PointerId)] = contact;
        return contact;
    }

    /// <summary>Records a report on its stylus device: the position, the points, the pressure and the pen state.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    private void Apply(PointerContact contact, in HostPointerReport report)
    {
        contact.Stylus.Update(_root, report.Position, CreatePoints(contact.Stylus, report), (report.PenState & HostPenState.Inverted) != 0);
        if (contact.Touch is not { } touch)
        {
            return;
        }

        touch.ContactSize = new(Math.Max(report.ContactWidth, 0F), Math.Max(report.ContactHeight, 0F));
    }

    /// <summary>Finds the element under the stylus again, unless the stylus is captured, and publishes a change.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="timestamp">The time of the report.</param>
    private void UpdateOver(PointerContact contact, int timestamp)
    {
        var stylus = contact.Stylus;
        if (stylus.Captured is null)
        {
            stylus.ChangeOver(_root.InputHitTest(stylus.RootPosition) ?? _root, timestamp);
        }

        UpdatePlugInEnterLeave(contact, timestamp);
    }
}

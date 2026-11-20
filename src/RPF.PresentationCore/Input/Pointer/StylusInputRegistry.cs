// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation.Input;

namespace System.Windows.Input;

/// <summary>Creates and tracks the tablet and stylus devices that host pen and touch input reaches, for as long as a host processor uses them.</summary>
internal static class StylusInputRegistry
{
    /// <summary>The identifier of the tablet that provides pens.</summary>
    private const int PenTabletId = 1;

    /// <summary>The identifier of the tablet that provides touch contacts.</summary>
    private const int TouchTabletId = 2;

    /// <summary>The name of the tablet that provides pens.</summary>
    private const string PenTabletName = "Pen";

    /// <summary>The name of the tablet that provides touch contacts.</summary>
    private const string TouchTabletName = "Touch";

    /// <summary>The name of the stylus button that reports the tip.</summary>
    private const string TipButtonName = "Tip";

    /// <summary>The name of the stylus button that reports the barrel button.</summary>
    private const string BarrelButtonName = "Barrel";

    /// <summary>The name of the stylus button that reports the eraser.</summary>
    private const string EraserButtonName = "Eraser";

    /// <summary>Stores the lock that guards the registry.</summary>
    private static readonly Lock SyncRoot = new();

    /// <summary>Stores the stylus devices by device kind and pointer identifier.</summary>
    private static readonly Dictionary<(HostPointerDevice Kind, int Id), StylusDevice> Devices = [];

    /// <summary>Stores the description of the points a pen reports.</summary>
    private static readonly StylusPointDescription PenDescription = new(
    [
        StylusPointPropertyInfoDefaults.X,
        StylusPointPropertyInfoDefaults.Y,
        StylusPointPropertyInfoDefaults.NormalPressure,
        StylusPointPropertyInfoDefaults.XTiltOrientation,
        StylusPointPropertyInfoDefaults.YTiltOrientation,
    ]);

    /// <summary>Stores the description of the points a touch contact reports.</summary>
    private static readonly StylusPointDescription TouchDescription = new(
    [
        StylusPointPropertyInfoDefaults.X,
        StylusPointPropertyInfoDefaults.Y,
        StylusPointPropertyInfoDefaults.NormalPressure,
    ]);

    /// <summary>Stores the number of host processors that use the registry.</summary>
    private static int _users;

    /// <summary>Stores the tablet that provides pens.</summary>
    private static TabletDevice? _penTablet;

    /// <summary>Stores the tablet that provides touch contacts.</summary>
    private static TabletDevice? _touchTablet;

    /// <summary>Gets whether a host reports pen or touch input, which is when stylus plug-ins are active.</summary>
    internal static bool IsActive => Volatile.Read(ref _users) > 0;

    /// <summary>Registers a host processor as a user of the registry.</summary>
    internal static void Acquire()
    {
        lock (SyncRoot)
        {
            _users++;
        }
    }

    /// <summary>Unregisters a host processor and removes every device when the last user is gone.</summary>
    internal static void Release()
    {
        lock (SyncRoot)
        {
            if (_users > 0)
            {
                _users--;
            }

            if (_users > 0)
            {
                return;
            }

            foreach (var device in Devices.Values)
            {
                device.Retire();
            }

            Devices.Clear();
            RemoveTablet(ref _penTablet);
            RemoveTablet(ref _touchTablet);
        }
    }

    /// <summary>Gets the stylus device of a pen or touch contact, creating it and its tablet when they do not exist.</summary>
    /// <param name="kind">The device kind, which is pen or touch.</param>
    /// <param name="pointerId">The pen or contact identifier.</param>
    /// <returns>The stylus device.</returns>
    internal static StylusDevice GetDevice(HostPointerDevice kind, int pointerId)
    {
        lock (SyncRoot)
        {
            if (Devices.TryGetValue((kind, pointerId), out var existing))
            {
                return existing;
            }

            var tablet = GetTablet(kind);
            var buttons = new List<StylusButton>
            {
                new(null!, TipButtonName, StylusPointPropertyIds.TipButton, StylusButtonState.Up),
                new(null!, BarrelButtonName, StylusPointPropertyIds.BarrelButton, StylusButtonState.Up),
                new(null!, EraserButtonName, StylusPointPropertyIds.SecondaryTipButton, StylusButtonState.Up),
            };
            var device = new StylusDevice(tablet, pointerId, tablet.Name, buttons)
            {
                PointDescription = kind == HostPointerDevice.Pen ? PenDescription : TouchDescription,
            };
            foreach (var button in buttons)
            {
                button.StylusDevice = device;
            }

            tablet.AddStylusDevice(device);
            Devices[(kind, pointerId)] = device;
            return device;
        }
    }

    /// <summary>Removes the stylus device of a touch contact that ended.</summary>
    /// <param name="device">The stylus device.</param>
    internal static void RemoveDevice(StylusDevice device)
    {
        lock (SyncRoot)
        {
            var kind = device.TabletDevice.Type == TabletDeviceType.Touch ? HostPointerDevice.Touch : HostPointerDevice.Pen;
            if (Devices.Remove((kind, device.Id)))
            {
                _ = device.TabletDevice.RemoveStylusDevice(device);
                device.Retire();
            }
        }
    }

    /// <summary>Gets a tablet and adds it to the system tablet collection the first time it is needed.</summary>
    /// <param name="kind">The device kind.</param>
    /// <returns>The tablet.</returns>
    private static TabletDevice GetTablet(HostPointerDevice kind) =>
        kind == HostPointerDevice.Pen ? _penTablet ??= CreatePenTablet() : _touchTablet ??= CreateTouchTablet();

    /// <summary>Creates the tablet that provides pens.</summary>
    /// <returns>The tablet.</returns>
    private static TabletDevice CreatePenTablet() =>
        AddTablet(PenTabletId, PenTabletName, TabletDeviceType.Stylus, TabletHardwareCapabilities.SupportsPressure | TabletHardwareCapabilities.HardProximity, PenDescription);

    /// <summary>Creates the tablet that provides touch contacts.</summary>
    /// <returns>The tablet.</returns>
    private static TabletDevice CreateTouchTablet() =>
        AddTablet(TouchTabletId, TouchTabletName, TabletDeviceType.Touch, TabletHardwareCapabilities.Integrated | TabletHardwareCapabilities.StylusMustTouch, TouchDescription);

    /// <summary>Creates a tablet and adds it to the system tablet collection.</summary>
    /// <param name="id">The tablet identifier.</param>
    /// <param name="name">The tablet name.</param>
    /// <param name="type">The tablet type.</param>
    /// <param name="capabilities">The tablet capabilities.</param>
    /// <param name="description">The description of the points the tablet reports.</param>
    /// <returns>The tablet.</returns>
    private static TabletDevice AddTablet(int id, string name, TabletDeviceType type, TabletHardwareCapabilities capabilities, StylusPointDescription description)
    {
        var properties = new List<StylusPointProperty>(description.GetStylusPointProperties());
        var tablet = new TabletDevice(id, name, $"RPF:{name}", type, capabilities, properties);
        Tablet.TabletDevices.Add(tablet);
        return tablet;
    }

    /// <summary>Removes a tablet from the system tablet collection.</summary>
    /// <param name="tablet">The tablet, which is cleared.</param>
    private static void RemoveTablet(ref TabletDevice? tablet)
    {
        if (tablet is not null)
        {
            _ = Tablet.TabletDevices.Remove(tablet);
        }

        tablet = null;
    }
}

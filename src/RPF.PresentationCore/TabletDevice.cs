// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a tablet device and the stylus devices it provides.</summary>
public sealed class TabletDevice : InputDevice
{
    /// <summary>Stores the stylus devices that the tablet currently provides.</summary>
    private readonly List<StylusDevice> _stylusDevices = [];

    /// <summary>Initializes a new instance of the <see cref="TabletDevice"/> class.</summary>
    /// <param name="id">The device identifier.</param>
    /// <param name="name">The device name.</param>
    /// <param name="productId">The device product identifier.</param>
    /// <param name="type">The device type.</param>
    /// <param name="hardwareCapabilities">The device capabilities.</param>
    /// <param name="supportedStylusPointProperties">The stylus point properties the device reports.</param>
    internal TabletDevice(int id, string name, string productId, TabletDeviceType type, TabletHardwareCapabilities hardwareCapabilities, IList<StylusPointProperty> supportedStylusPointProperties)
    {
        Id = id;
        Name = name;
        ProductId = productId;
        Type = type;
        TabletHardwareCapabilities = hardwareCapabilities;
        SupportedStylusPointProperties = new(supportedStylusPointProperties);
        StylusDevices = new(_stylusDevices);
    }

    /// <summary>Gets the presentation source that receives this device's input, when it has one.</summary>
    public override PresentationSource ActiveSource => StylusDevice.Current is { } current && ReferenceEquals(current.TabletDevice, this) ? current.ActiveSource : null;

    /// <summary>Gets the device identifier.</summary>
    public int Id { get; }

    /// <summary>Gets the device name.</summary>
    public string Name { get; }

    /// <summary>Gets the device product identifier.</summary>
    public string ProductId { get; }

    /// <summary>Gets the stylus devices provided by this tablet.</summary>
    public StylusDeviceCollection StylusDevices { get; }

    /// <summary>Gets the stylus point properties the device reports.</summary>
    public ReadOnlyCollection<StylusPointProperty> SupportedStylusPointProperties { get; }

    /// <summary>Gets the hardware capabilities of the device.</summary>
    public TabletHardwareCapabilities TabletHardwareCapabilities { get; }

    /// <summary>Gets the type of the device.</summary>
    public TabletDeviceType Type { get; }

    /// <summary>Gets the element targeted by this device, which is none for a tablet.</summary>
    public override IInputElement Target => null;

    /// <summary>Returns the device name.</summary>
    /// <returns>The device name.</returns>
    public override string ToString() => Name;

    /// <summary>Adds a stylus device to the tablet.</summary>
    /// <param name="stylusDevice">The stylus device.</param>
    internal void AddStylusDevice(StylusDevice stylusDevice) => _stylusDevices.Add(stylusDevice);

    /// <summary>Removes a stylus device from the tablet.</summary>
    /// <param name="stylusDevice">The stylus device.</param>
    /// <returns>Whether the device was part of the tablet.</returns>
    internal bool RemoveStylusDevice(StylusDevice stylusDevice) => _stylusDevices.Remove(stylusDevice);
}

#nullable restore annotations

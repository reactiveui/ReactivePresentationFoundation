// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input.StylusPlugIns;

#nullable disable annotations

/// <summary>Carries raw stylus input to the plug-ins attached to an element.</summary>
public class RawStylusInput
{
    /// <summary>Stores the stylus points that were reported by the device.</summary>
    private StylusPointCollection _stylusPoints;

    /// <summary>Initializes a new instance of the <see cref="RawStylusInput"/> class.</summary>
    /// <param name="stylusDeviceId">The stylus identifier.</param>
    /// <param name="tabletDeviceId">The tablet identifier.</param>
    /// <param name="timestamp">The input timestamp.</param>
    /// <param name="stylusPoints">The points that were reported.</param>
    /// <param name="target">The plug-in collection that receives the input.</param>
    internal RawStylusInput(int stylusDeviceId, int tabletDeviceId, int timestamp, StylusPointCollection stylusPoints, StylusPlugInCollection target)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        ArgumentNullException.ThrowIfNull(target);
        StylusDeviceId = stylusDeviceId;
        TabletDeviceId = tabletDeviceId;
        Timestamp = timestamp;
        _stylusPoints = stylusPoints.Clone();
        Target = target;
    }

    /// <summary>Gets the stylus identifier.</summary>
    public int StylusDeviceId { get; }

    /// <summary>Gets the tablet identifier.</summary>
    public int TabletDeviceId { get; }

    /// <summary>Gets the input timestamp.</summary>
    public int Timestamp { get; }

    /// <summary>Gets the plug-in collection that receives the input.</summary>
    internal StylusPlugInCollection Target { get; }

    /// <summary>Gets whether a plug-in replaced the stylus points.</summary>
    internal bool StylusPointsModified { get; private set; }

    /// <summary>Gets or sets the plug-in that currently handles the input, which is set while a plug-in callback runs.</summary>
    internal StylusPlugIn CurrentNotifyPlugIn { get; set; }

    /// <summary>Gets the callbacks registered through <see cref="NotifyWhenProcessed"/>.</summary>
    internal List<(StylusPlugIn PlugIn, object Data)> CustomData { get; } = [];

    /// <summary>Gets a copy of the stylus points.</summary>
    /// <returns>The stylus points.</returns>
    public StylusPointCollection GetStylusPoints() => _stylusPoints.Clone();

    /// <summary>Replaces the stylus points that continue down the input pipeline.</summary>
    /// <param name="stylusPoints">The replacement points.</param>
    public void SetStylusPoints(StylusPointCollection stylusPoints)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        if (!StylusPointDescription.AreCompatible(stylusPoints.Description, _stylusPoints.Description))
        {
            throw new ArgumentException("The stylus point descriptions are not compatible.", nameof(stylusPoints));
        }

        if (stylusPoints.Count == 0)
        {
            throw new ArgumentException("The stylus points cannot be empty.", nameof(stylusPoints));
        }

        _stylusPoints = stylusPoints.Clone();
        StylusPointsModified = true;
    }

    /// <summary>Requests a callback on the application thread once the input is processed.</summary>
    /// <param name="callbackData">The data passed to the callback.</param>
    public void NotifyWhenProcessed(object callbackData)
    {
        if (CurrentNotifyPlugIn is null)
        {
            throw new InvalidOperationException("NotifyWhenProcessed can only be called from a stylus down, move or up handler.");
        }

        CustomData.Add((CurrentNotifyPlugIn, callbackData));
    }
}

#nullable restore annotations

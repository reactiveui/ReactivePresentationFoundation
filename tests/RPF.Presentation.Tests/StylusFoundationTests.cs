// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the stylus point collection and the stylus device surface that has no hardware behind it.</summary>
public sealed class StylusFoundationTests
{
    /// <summary>The identifier given to the tablet under test.</summary>
    private const int TabletId = 7;

    /// <summary>The name given to the tablet under test.</summary>
    private const string TabletName = "Tablet";

    /// <summary>The name given to the stylus under test.</summary>
    private const string StylusName = "Pen";

    /// <summary>The name given to the button under test.</summary>
    private const string ButtonName = "Barrel";

    /// <summary>The number of positions in the collection under test.</summary>
    private const int PositionCount = 2;

    /// <summary>The number of packet values that carry the X and Y coordinates.</summary>
    private const int CoordinateCount = 2;

    /// <summary>The first point position used by the collection checks.</summary>
    private static readonly Point FirstPosition = new(10, 20);

    /// <summary>The second point position used by the collection checks.</summary>
    private static readonly Point SecondPosition = new(30, 40);

    /// <summary>The guid assigned to the button under test.</summary>
    private static readonly Guid ButtonGuid = new("3B9C4F0E-2F6A-4C1B-8E47-2A5D9C7B1F10");

    /// <summary>The guid of a button the stylus does not have.</summary>
    private static readonly Guid MissingGuid = new("9A1D2E3F-4B5C-4D6E-8F70-1A2B3C4D5E6F");

    /// <summary>The empty collection raises change notifications when points are added.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyPointCollectionRaisesChangesWhenPointsAreAdded()
    {
        var points = new StylusPointCollection();
        var changes = 0;
        EventHandler handler = (_, _) => changes++;
        points.Changed += handler;
        points.Add(new StylusPoint(FirstPosition.X, FirstPosition.Y));
        await Assert.That(points.Count).IsEqualTo(1);
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(points.Description).IsNotNull();
        points.Changed -= handler;
        GC.KeepAlive(handler);
    }

    /// <summary>Positions create points with the default description, and clones keep the description.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionsCreatePointsAndCloneKeepsDescription()
    {
        var points = new StylusPointCollection([FirstPosition, SecondPosition]);
        await Assert.That(points.Count).IsEqualTo(PositionCount);
        await Assert.That(points[0].X).IsEqualTo(FirstPosition.X);
        await Assert.That(points[1].Y).IsEqualTo(SecondPosition.Y);
        var clone = points.Clone();
        await Assert.That(clone).IsNotSameReferenceAs(points);
        await Assert.That(clone.Count).IsEqualTo(points.Count);
        await Assert.That(clone.Description).IsSameReferenceAs(points.Description);
    }

    /// <summary>The packet values start with the X and Y coordinates of the first point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiMetricArrayStartsWithFirstPointCoordinates()
    {
        var points = new StylusPointCollection([FirstPosition]);
        var values = points.ToHiMetricArray();
        await Assert.That(values.Length).IsGreaterThanOrEqualTo(CoordinateCount);
        await Assert.That(values[0]).IsEqualTo((int)FirstPosition.X);
        await Assert.That(values[1]).IsEqualTo((int)FirstPosition.Y);
    }

    /// <summary>Reformatting to a description that is not a subset is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReformatRejectsDescriptionThatIsNotASubset()
    {
        var points = new StylusPointCollection([FirstPosition]);
        var wider = new StylusPointDescription(
        [
            new StylusPointPropertyInfo(StylusPointProperties.X),
            new StylusPointPropertyInfo(StylusPointProperties.Y),
            new StylusPointPropertyInfo(StylusPointProperties.NormalPressure),
            new StylusPointPropertyInfo(StylusPointProperties.Z),
        ]);
        await Assert.That(() => points.Reformat(wider)).Throws<ArgumentException>();
    }

    /// <summary>A point whose description differs from the collection is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IncompatiblePointDescriptionIsRejected()
    {
        var points = new StylusPointCollection([FirstPosition]);
        var other = new StylusPointDescription(
        [
            new StylusPointPropertyInfo(StylusPointProperties.X),
            new StylusPointPropertyInfo(StylusPointProperties.Y),
            new StylusPointPropertyInfo(StylusPointProperties.NormalPressure),
            new StylusPointPropertyInfo(StylusPointProperties.Z),
        ]);
        var collection = new StylusPointCollection(other);
        await Assert.That(() => collection.Add(new StylusPoint(SecondPosition.X, SecondPosition.Y))).Throws<ArgumentException>();
        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(points.Count).IsEqualTo(1);
    }

    /// <summary>The tablet device collection is empty and rejects out-of-range indexes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabletDeviceCollectionIsEmptyByDefault()
    {
        var devices = new TabletDeviceCollection();
        await Assert.That(devices.Count).IsEqualTo(0);
        await Assert.That(devices.IsSynchronized).IsFalse();
        await Assert.That(devices.SyncRoot).IsNotNull();
        await Assert.That(((IEnumerable)devices).GetEnumerator().MoveNext()).IsFalse();
        await Assert.That(() => devices[0]).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>A stylus device reports no active input and cannot capture, and its name is its string form.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StylusDeviceReportsNoActiveInput()
    {
        var device = (StylusDevice)Activator.CreateInstance(
            typeof(StylusDevice),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [null, TabletId, StylusName, new List<StylusButton>()],
            null)!;
        await Assert.That(device.Name).IsEqualTo(StylusName);
        await Assert.That(device.Id).IsEqualTo(TabletId);
        await Assert.That(device.ToString()).IsEqualTo(StylusName);
        await Assert.That(device.Target).IsNull();
        await Assert.That(device.InRange).IsFalse();
        await Assert.That(device.Capture(null)).IsFalse();
        await Assert.That(() => device.GetPosition(null)).Throws<InvalidOperationException>();
        await Assert.That(() => device.GetStylusPoints(null)).Throws<InvalidOperationException>();
        device.Synchronize();
    }

    /// <summary>A tablet device exposes the identity it was created with and provides no stylus devices yet.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabletDeviceExposesIdentity()
    {
        var tablet = (TabletDevice)Activator.CreateInstance(
            typeof(TabletDevice),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [TabletId, TabletName, "PID-7", default(TabletDeviceType), default(TabletHardwareCapabilities), new List<StylusPointProperty>()],
            null)!;
        await Assert.That(tablet.Id).IsEqualTo(TabletId);
        await Assert.That(tablet.Name).IsEqualTo(TabletName);
        await Assert.That(tablet.ProductId).IsEqualTo("PID-7");
        await Assert.That(tablet.StylusDevices.Count).IsEqualTo(0);
        await Assert.That(tablet.SupportedStylusPointProperties.Count).IsEqualTo(0);
        await Assert.That(tablet.ActiveSource).IsNull();
        await Assert.That(tablet.Target).IsNull();
        await Assert.That(tablet.ToString()).IsEqualTo(TabletName);
    }

    /// <summary>A button collection finds buttons by guid and returns null for unknown guids.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonCollectionFindsButtonsByGuid()
    {
        var button = (StylusButton)Activator.CreateInstance(
            typeof(StylusButton),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [null, ButtonName, ButtonGuid, default(StylusButtonState)],
            null)!;
        var buttons = (StylusButtonCollection)Activator.CreateInstance(
            typeof(StylusButtonCollection),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [new List<StylusButton> { button }],
            null)!;
        await Assert.That(buttons.Count).IsEqualTo(1);
        await Assert.That(buttons.GetStylusButtonByGuid(ButtonGuid)).IsSameReferenceAs(button);
        await Assert.That(buttons.GetStylusButtonByGuid(MissingGuid)).IsNull();
        await Assert.That(button.Name).IsEqualTo(ButtonName);
        await Assert.That(button.ToString()).IsEqualTo(ButtonName);
    }
}

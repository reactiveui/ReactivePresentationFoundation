// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.IndexedProperties;

namespace RPF.Printing.Tests;

/// <summary>Tests the base class of the print system objects and the simple objects built on it.</summary>
public sealed class PrintSystemObjectTests
{
    /// <summary>The name of the name property.</summary>
    private const string NameProperty = "Name";

    /// <summary>A name of a print system object.</summary>
    private const string ObjectName = "Office printer";

    /// <summary>Another name of a print system object.</summary>
    private const string OtherName = "Lab printer";

    /// <summary>The width of the media, in device-independent units.</summary>
    private const double MediaWidth = 816;

    /// <summary>The height of the media, in device-independent units.</summary>
    private const double MediaHeight = 1056;

    /// <summary>The distance from the left edge of the media to the printable area.</summary>
    private const double OriginLeft = 12;

    /// <summary>The distance from the top of the media to the printable area.</summary>
    private const double OriginTop = 16;

    /// <summary>The width of the printable area.</summary>
    private const double ExtentWidth = 792;

    /// <summary>The height of the printable area.</summary>
    private const double ExtentHeight = 1024;

    /// <summary>A number of copies.</summary>
    private const int Copies = 2;

    /// <summary>The values both names report, in order.</summary>
    private static readonly object?[] BothNames = [ObjectName, OtherName];

    /// <summary>The sizes of an imageable area nothing was stored in.</summary>
    private static readonly double[] EmptyArea = [0, 0, 0, 0, 0, 0];

    /// <summary>The sizes stored in an imageable area: origin, extent and media.</summary>
    private static readonly double[] FilledArea = [OriginLeft, OriginTop, ExtentWidth, ExtentHeight, MediaWidth, MediaHeight];

    /// <summary>Verifies a print system object starts with a name property and no name.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ObjectStartsWithNameProperty()
    {
        using var target = new ProbeObject();

        await Assert.That(target.Name).IsNull();
        await Assert.That(target.Parent).IsNull();
        await Assert.That(target.PropertiesCollection.Count).IsEqualTo(1);
        await Assert.That(target.PropertiesCollection.GetProperty(NameProperty)).IsTypeOf<PrintStringProperty>();
        await Assert.That(ProbeObject.BaseNames).IsEquivalentTo([NameProperty]);
    }

    /// <summary>Verifies a value stored in the name property becomes the name of the object.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NamePropertyReportsToObject()
    {
        using var target = new ProbeObject();

        target.PropertiesCollection.GetProperty(NameProperty).Value = ObjectName;
        var first = target.Name;
        using var replacement = new PrintStringProperty(NameProperty, OtherName);
        target.PropertiesCollection.SetProperty(NameProperty, replacement);

        await Assert.That(first).IsEqualTo(ObjectName);
        await Assert.That(target.Name).IsEqualTo(OtherName);
    }

    /// <summary>Verifies an object created uninitialized has no properties until it is initialized.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UninitializedObjectHasNoPropertiesUntilInitialized()
    {
        using var target = new ProbeObject(PrintSystemObjectLoadMode.LoadUninitialized);
        using var none = new ProbeObject(PrintSystemObjectLoadMode.None);
        using var loaded = new ProbeObject(PrintSystemObjectLoadMode.LoadInitialized);
        var before = target.PropertiesCollection;

        target.AddBaseProperties();

        await Assert.That(before).IsNull();
        await Assert.That(none.PropertiesCollection).IsNull();
        await Assert.That(loaded.PropertiesCollection.Count).IsEqualTo(1);
        await Assert.That(target.PropertiesCollection.GetProperty(NameProperty)).IsNotNull();
        await Assert.That(target.AddBaseProperties).Throws<ArgumentException>();
    }

    /// <summary>Verifies disposal releases the properties once and marks the object disposed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisposeReleasesPropertiesOnce()
    {
        var target = new ProbeObject();
        var before = target.Disposed;

        target.Dispose();
        target.Dispose();

        await Assert.That(before).IsFalse();
        await Assert.That(target.Disposed).IsTrue();
        await Assert.That(target.PropertiesCollection).IsNull();
        await Assert.That(target.DisposeCalls).IsEquivalentTo([true, true]);
    }

    /// <summary>Verifies a property tells a value the caller stored apart from a value the print system supplied.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertyTracksWhoStoredItsValue()
    {
        using var property = new PrintStringProperty(NameProperty);
        var reported = new List<object?>();
        property.ValueChanged = reported.Add;
        var linked = property.IsLinked;

        property.Load(ObjectName);
        var loadedDirty = property.IsDirty;
        var loadedInitialized = property.IsInitialized;
        property.Value = ObjectName;
        var unchangedDirty = property.IsDirty;
        property.Value = OtherName;

        await Assert.That(linked).IsTrue();
        await Assert.That(loadedDirty).IsFalse();
        await Assert.That(loadedInitialized).IsTrue();
        await Assert.That(unchangedDirty).IsFalse();
        await Assert.That(property.IsDirty).IsTrue();
        await Assert.That(property.IsInternallyInitialized).IsFalse();
        await Assert.That(reported).IsEquivalentTo(BothNames);
    }

    /// <summary>Verifies a value equal to the default still counts as supplied by the print system.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LoadingTheDefaultValueInitializesTheProperty()
    {
        using var flag = new PrintBooleanProperty(NameProperty);
        using var fresh = new PrintInt32Property(NameProperty, 1);

        flag.Load(false);

        await Assert.That(flag.IsInitialized).IsTrue();
        await Assert.That(flag.IsDirty).IsFalse();
        await Assert.That(flag.IsInternallyInitialized).IsFalse();
        await Assert.That(fresh.IsDirty).IsTrue();
        await Assert.That(fresh.IsInitialized).IsFalse();
        await Assert.That(fresh.IsLinked).IsFalse();
    }

    /// <summary>Verifies a byte array property reports only the values the print system supplies, as in WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ByteArrayPropertyReportsOnlyLoadedValues()
    {
        using var property = new PrintByteArrayProperty(NameProperty);
        var reported = new List<object?>();
        property.ValueChanged = reported.Add;
        byte[] loaded = [1, 2];
        byte[] stored = [3];

        property.Load(loaded);
        property.Value = stored;

        await Assert.That(reported.Count).IsEqualTo(1);
        await Assert.That(reported[0]).IsSameReferenceAs(loaded);
        await Assert.That(property.Value).IsSameReferenceAs(stored);
        await Assert.That(property.IsDirty).IsTrue();
    }

    /// <summary>Verifies deserialization clears the link and the state of a property.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DeserializationClearsThePropertyState()
    {
        using var property = new PrintStringProperty(NameProperty, ObjectName) { ValueChanged = static _ => { } };

        property.OnDeserialization(null);

        await Assert.That(property.IsDirty).IsFalse();
        await Assert.That(property.IsLinked).IsFalse();
        await Assert.That(property.IsInitialized).IsFalse();
    }

    /// <summary>Verifies a driver, a port and a print processor carry their names and their base properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DriverPortAndProcessorCarryTheirNames()
    {
        using var driver = new PrintDriver(ObjectName);
        using var port = new PrintPort(OtherName);
        using var processor = new PrintProcessor(NameProperty);
        driver.Commit();
        driver.Refresh();
        port.Commit();
        port.Refresh();
        processor.Commit();
        processor.Refresh();
        PrintSystemObject[] objects = [driver, port, processor];
        var propertyCounts = new List<int>();
        foreach (var item in objects)
        {
            propertyCounts.Add(item.PropertiesCollection.Count);
        }

        await Assert.That(driver.Name).IsEqualTo(ObjectName);
        await Assert.That(port.Name).IsEqualTo(OtherName);
        await Assert.That(processor.Name).IsEqualTo(NameProperty);
        await Assert.That(driver is PrintFilter).IsTrue();
        await Assert.That(propertyCounts).IsEquivalentTo([1, 1, 1]);
    }

    /// <summary>Verifies the simple print system objects release their properties when disposed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DriverPortAndProcessorReleaseTheirProperties()
    {
        var driver = new PrintDriver(ObjectName);
        var port = new PrintPort(ObjectName);
        var processor = new PrintProcessor(ObjectName);

        driver.Dispose();
        port.Dispose();
        processor.Dispose();
        processor.Dispose();

        await Assert.That(driver.PropertiesCollection).IsNull();
        await Assert.That(port.PropertiesCollection).IsNull();
        await Assert.That(processor.PropertiesCollection).IsNull();
        await Assert.That(driver.Name).IsEqualTo(ObjectName);
    }

    /// <summary>Verifies the thread-bound objects reject a call from another thread.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThreadBoundObjectsRejectOtherThreads()
    {
        using var driver = new PrintDriver(ObjectName);
        using var port = new PrintPort(ObjectName);
        using var processor = new PrintProcessor(ObjectName);
        var settings = new PrintJobSettings(new());
        var area = new PrintDocumentImageableArea();
        Action[] calls =
        [
            driver.Commit,
            driver.Refresh,
            port.Commit,
            port.Refresh,
            processor.Commit,
            processor.Refresh,
            () => _ = settings.CurrentPrintTicket,
            () => settings.CurrentPrintTicket = null,
            () => _ = settings.Description,
            () => settings.Description = ObjectName,
            () => _ = area.ExtentWidth,
            () => area.MediaSizeHeight = MediaHeight,
        ];

        var failures = RunOnOtherThread(calls);

        await Assert.That(failures.Count).IsEqualTo(calls.Length);
        await Assert.That(failures.TrueForAll(static failure => failure is InvalidOperationException)).IsTrue();
    }

    /// <summary>Verifies the job settings hold the print ticket and the description they are given.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobSettingsHoldTicketAndDescription()
    {
        var ticket = new PrintTicket { CopyCount = Copies };
        var other = new PrintTicket();
        var settings = new PrintJobSettings(ticket);
        var initialTicket = settings.CurrentPrintTicket;
        var initialDescription = settings.Description;

        settings.CurrentPrintTicket = other;
        settings.Description = ObjectName;
        var storedTicket = settings.CurrentPrintTicket;
        var storedDescription = settings.Description;

        await Assert.That(initialTicket).IsSameReferenceAs(ticket);
        await Assert.That(initialDescription).IsNull();
        await Assert.That(storedTicket).IsSameReferenceAs(other);
        await Assert.That(storedDescription).IsEqualTo(ObjectName);
    }

    /// <summary>Verifies an imageable area starts empty and keeps the sizes the print system stores in it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ImageableAreaKeepsItsSizes()
    {
        var area = new PrintDocumentImageableArea();
        double[] initial = [area.OriginWidth, area.OriginHeight, area.ExtentWidth, area.ExtentHeight, area.MediaSizeWidth, area.MediaSizeHeight];

        area.OriginWidth = OriginLeft;
        area.OriginHeight = OriginTop;
        area.ExtentWidth = ExtentWidth;
        area.ExtentHeight = ExtentHeight;
        area.MediaSizeWidth = MediaWidth;
        area.MediaSizeHeight = MediaHeight;
        double[] stored = [area.OriginWidth, area.OriginHeight, area.ExtentWidth, area.ExtentHeight, area.MediaSizeWidth, area.MediaSizeHeight];

        await Assert.That(initial).IsEquivalentTo(EmptyArea);
        await Assert.That(stored).IsEquivalentTo(FilledArea);
    }

    /// <summary>Verifies a print queue string property holds its text and its kind, and a collection of objects disposes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StringPropertyAndObjectCollectionHoldTheirState()
    {
        var property = new PrintQueueStringProperty { Name = ObjectName, Type = PrintQueueStringPropertyType.ShareName };
        var objects = new ProbeObjects();

        objects.Dispose();

        await Assert.That(property.Name).IsEqualTo(ObjectName);
        await Assert.That(property.Type).IsEqualTo(PrintQueueStringPropertyType.ShareName);
        await Assert.That(new PrintQueueStringProperty().Type).IsEqualTo(PrintQueueStringPropertyType.Location);
        await Assert.That(objects.DisposeCalls).IsEquivalentTo([true]);
    }

    /// <summary>Runs calls on a thread other than the calling one and collects what each throws.</summary>
    /// <param name="calls">The calls to run.</param>
    /// <returns>The exception of every call that failed.</returns>
    private static List<Exception> RunOnOtherThread(Action[] calls)
    {
        var failures = new List<Exception>();
        var thread = new Thread(() =>
        {
            foreach (var call in calls)
            {
                try
                {
                    call();
                }
                catch (InvalidOperationException failure)
                {
                    failures.Add(failure);
                }
            }
        });
        thread.Start();
        thread.Join();
        return failures;
    }

    /// <summary>A print system object that exposes the protected members of its base class.</summary>
    private sealed class ProbeObject : PrintSystemObject
    {
        /// <summary>Initializes a new instance of the <see cref="ProbeObject"/> class with its base properties.</summary>
        public ProbeObject()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ProbeObject"/> class.</summary>
        /// <param name="mode">Whether the object gets its base properties.</param>
        public ProbeObject(PrintSystemObjectLoadMode mode)
            : base(mode)
        {
        }

        /// <summary>Gets the names of the base properties.</summary>
        public static string[] BaseNames => BaseAttributeNames();

        /// <summary>Gets a value indicating whether the object is disposed.</summary>
        public bool Disposed => IsDisposed;

        /// <summary>Gets the arguments of the disposal calls.</summary>
        public List<bool> DisposeCalls { get; } = [];

        /// <summary>Adds the base properties.</summary>
        public void AddBaseProperties() => Initialize();

        /// <inheritdoc/>
        public override void Commit()
        {
        }

        /// <inheritdoc/>
        public override void Refresh()
        {
        }

        /// <inheritdoc/>
        protected override void InternalDispose(bool disposing)
        {
            DisposeCalls.Add(disposing);
            base.InternalDispose(disposing);
        }
    }

    /// <summary>A collection of print system objects that records its disposal.</summary>
    private sealed class ProbeObjects : PrintSystemObjects
    {
        /// <summary>Gets the arguments of the disposal calls.</summary>
        public List<bool> DisposeCalls { get; } = [];

        /// <inheritdoc/>
        protected override void Dispose(bool argument0)
        {
            DisposeCalls.Add(argument0);
            base.Dispose(argument0);
        }
    }
}

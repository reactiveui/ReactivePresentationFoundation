// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.IndexedProperties;

namespace RPF.Printing.Tests;

/// <summary>Tests the indexed print properties and their dictionary.</summary>
public sealed class PrintPropertyTests
{
    /// <summary>An attribute name.</summary>
    private const string Name = "Comment";

    /// <summary>Another attribute name.</summary>
    private const string OtherName = "Location";

    /// <summary>A string value.</summary>
    private const string Text = "Second floor";

    /// <summary>An integer value.</summary>
    private const int Number = 42;

    /// <summary>The year of the date used as a value.</summary>
    private const int Year = 2026;

    /// <summary>The month of the date used as a value.</summary>
    private const int Month = 11;

    /// <summary>The day of the date used as a value.</summary>
    private const int Day = 13;

    /// <summary>Verifies a property keeps its name and takes its initial value through the value setter.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertyKeepsNameAndInitialValue()
    {
        using var empty = new PrintStringProperty(Name);
        using var filled = new PrintStringProperty(Name, Text);
        using var number = new PrintInt32Property(OtherName, Number);

        await Assert.That(empty.Name).IsEqualTo(Name);
        await Assert.That(empty.Value).IsNull();
        await Assert.That(filled.Value).IsEqualTo(Text);
        await Assert.That((string)filled).IsEqualTo(Text);
        await Assert.That(number.Name).IsEqualTo(OtherName);
        await Assert.That((int)number).IsEqualTo(Number);
        await Assert.That(static () => new PrintStringProperty(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the simple value properties ignore null and reject values of another type.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SimpleValuePropertiesIgnoreNullAndRejectOtherTypes()
    {
        using var number = new PrintInt32Property(Name, Number);
        using var flag = new PrintBooleanProperty(Name, true);
        using var priority = new PrintThreadPriorityProperty(Name, ThreadPriority.Highest);
        using var logging = new PrintServerLoggingProperty(Name, PrintServerEventLoggingTypes.LogPrintingErrorEvents);
        using var type = new PrintSystemTypeProperty(Name, typeof(PrintTicket));
        number.Value = null!;
        flag.Value = null!;
        type.Value = null!;

        await Assert.That(number.Value).IsEqualTo(Number);
        await Assert.That((bool)flag).IsTrue();
        await Assert.That((ThreadPriority)priority).IsEqualTo(ThreadPriority.Highest);
        await Assert.That((PrintServerEventLoggingTypes)logging).IsEqualTo(PrintServerEventLoggingTypes.LogPrintingErrorEvents);
        await Assert.That((Type)type).IsEqualTo(typeof(PrintTicket));
        await Assert.That(() => number.Value = Text).Throws<InvalidCastException>();
        await Assert.That(() => flag.Value = Number).Throws<InvalidCastException>();
        await Assert.That(() => type.Value = Text).Throws<InvalidCastException>();
        await Assert.That(new PrintInt32Property(Name).Value).IsEqualTo(0);
    }

    /// <summary>Verifies the enumeration and date properties require a value and ignore values of another type.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnumerationAndDatePropertiesIgnoreOtherTypes()
    {
        var date = new DateTime(Year, Month, Day, 0, 0, 0, DateTimeKind.Utc);
        using var status = new PrintQueueStatusProperty(Name, PrintQueueStatus.PaperJam);
        using var attributes = new PrintQueueAttributeProperty(Name, PrintQueueAttributes.Shared);
        using var jobPriority = new PrintJobPriorityProperty(Name, PrintJobPriority.Maximum);
        using var jobStatus = new PrintJobStatusProperty(Name, PrintJobStatus.Printing);
        using var time = new PrintDateTimeProperty(Name, date);
        status.Value = Number;
        time.Value = Text;

        await Assert.That((PrintQueueStatus)status).IsEqualTo(PrintQueueStatus.PaperJam);
        await Assert.That((PrintQueueAttributes)attributes).IsEqualTo(PrintQueueAttributes.Shared);
        await Assert.That((PrintJobPriority)jobPriority).IsEqualTo(PrintJobPriority.Maximum);
        await Assert.That((PrintJobStatus)jobStatus).IsEqualTo(PrintJobStatus.Printing);
        await Assert.That((ValueType)time).IsEqualTo(date);
        await Assert.That(() => status.Value = null!).Throws<ArgumentNullException>();
        await Assert.That(() => time.Value = null!).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the string, byte array and stream properties accept null and filter other types as WPF does.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReferenceValuePropertiesFilterTypes()
    {
        byte[] bytes = [1, 2];
        await using var stream = new MemoryStream(bytes);
        using var text = new PrintStringProperty(Name, Text);
        using var data = new PrintByteArrayProperty(Name, bytes);
        using var content = new PrintStreamProperty(Name, stream);
        text.Value = Number;
        data.Value = new sbyte[1];
        data.Value = Text;

        await Assert.That(text.Value).IsEqualTo(Text);
        await Assert.That((byte[])data).IsSameReferenceAs(bytes);
        await Assert.That((Stream)content).IsSameReferenceAs(stream);
        await Assert.That(() => content.Value = Text).Throws<InvalidCastException>();

        text.Value = null!;
        data.Value = null!;
        content.Value = null!;

        await Assert.That(text.Value).IsNull();
        await Assert.That(data.Value).IsNull();
        await Assert.That(content.Value).IsNull();
    }

    /// <summary>Verifies the print system object properties store only their own type and the server property cannot be assigned.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ObjectPropertiesStoreOnlyTheirOwnType()
    {
        var ticket = new PrintTicket();
        using var ticketProperty = new PrintTicketProperty(Name, ticket);
        using var server = new PrintServerProperty(Name);
        PrintProperty[] objects = [new PrintQueueProperty(Name), new PrintDriverProperty(Name), new PrintPortProperty(Name), new PrintProcessorProperty(Name), ticketProperty];
        foreach (var property in objects)
        {
            property.Value = Text;
        }

        await Assert.That((PrintTicket)ticketProperty).IsSameReferenceAs(ticket);
        await Assert.That(objects[0].Value).IsNull();
        await Assert.That(objects[1].Value).IsNull();
        await Assert.That(() => objects[0].Value = null!).Throws<ArgumentNullException>();
        await Assert.That(() => ticketProperty.Value = null!).Throws<ArgumentNullException>();
        await Assert.That(server.Value).IsNull();
        await Assert.That(() => server.Value = Text).Throws<InvalidOperationException>();
        await Assert.That(static () => new PrintServerProperty(Name, Text)).Throws<InvalidOperationException>();
        foreach (var property in objects)
        {
            property.Dispose();
        }
    }

    /// <summary>Verifies disposing releases the name and the value, and the deserialization callback clears the disposed state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisposeReleasesNameAndValue()
    {
        var text = new PrintStringProperty(Name, Text);
        var number = new PrintInt32Property(Name, Number);
        using var probe = new ProbeProperty(Name);
        text.Dispose();
        text.Dispose();
        number.Dispose();
        var initialized = probe.Initialized;
        probe.Dispose();
        var disposed = probe.Disposed;
        probe.OnDeserialization(this);

        await Assert.That(text.Name).IsNull();
        await Assert.That(text.Value).IsNull();
        await Assert.That(number.Value).IsEqualTo(0);
        await Assert.That(initialized).IsFalse();
        await Assert.That(disposed).IsTrue();
        await Assert.That(probe.Disposed).IsFalse();
    }

    /// <summary>Verifies the dictionary stores properties by name and copies values between properties of the same name.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DictionaryStoresPropertiesByName()
    {
        using var dictionary = new PrintPropertyDictionary();
        using var stored = new PrintStringProperty(Name, Text);
        using var update = new PrintStringProperty(Name, OtherName);
        using var stranger = new PrintStringProperty(OtherName, Text);
        dictionary.Add(stored);
        dictionary.SetProperty(Name, stranger);
        var afterMismatch = stored.Value;
        dictionary.SetProperty(Name, update);

        await Assert.That(dictionary.GetProperty(Name)).IsSameReferenceAs(stored);
        await Assert.That(dictionary.GetProperty(OtherName)).IsNull();
        await Assert.That(dictionary.Count).IsEqualTo(1);
        await Assert.That(afterMismatch).IsEqualTo(Text);
        await Assert.That(stored.Value).IsEqualTo(OtherName);
        await Assert.That(() => dictionary.SetProperty(OtherName, stranger)).Throws<ArgumentException>();
        await Assert.That(() => dictionary.Add(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Exposes the protected state of a print property.</summary>
    /// <param name="name">The name of the attribute.</param>
    private sealed class ProbeProperty(string name) : PrintProperty(name)
    {
        /// <inheritdoc/>
        public override object Value { get; set; } = string.Empty;

        /// <summary>Gets a value indicating whether the print system has supplied the value.</summary>
        public bool Initialized => IsInitialized;

        /// <summary>Gets a value indicating whether the property is disposed.</summary>
        public bool Disposed => IsDisposed;
    }
}

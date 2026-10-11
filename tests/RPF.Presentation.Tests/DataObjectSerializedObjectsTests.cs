// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Drawing;
using System.Text;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the serialized .NET objects of a data object: the persistent object format, JSON data and the checks of the typed requests, as in WPF.</summary>
public sealed class DataObjectSerializedObjectsTests
{
    /// <summary>A format that an application defines.</summary>
    private const string Format = "application/x-rpf-test";

    /// <summary>The length of the identifier that precedes a serialized object.</summary>
    private const int IdentifierLength = 16;

    /// <summary>The number of bytes of the header of the binary records.</summary>
    private const int HeaderLength = 17;

    /// <summary>The value of the integer member of the custom class.</summary>
    private const int MemberValue = 7;

    /// <summary>The binary format record type of a class of the core library with its member types.</summary>
    private const byte SystemClassRecord = 4;

    /// <summary>The binary format record type that ends the stream.</summary>
    private const byte EndRecord = 11;

    /// <summary>The binary format primitive type of a 32 bit integer.</summary>
    private const byte Int32Primitive = 8;

    /// <summary>The first number of the lists.</summary>
    private const int First = 10;

    /// <summary>The second number of the lists.</summary>
    private const int Second = 20;

    /// <summary>A number with a fraction, which is exact in binary.</summary>
    private const float Fraction = 1.5F;

    /// <summary>The number of entries of the hash table.</summary>
    private const int Entries = 3;

    /// <summary>The name of the class that no reader knows.</summary>
    private const string CustomClass = "Contoso.Custom";

    /// <summary>The message of the exception when BinaryFormatter is not enabled for the clipboard.</summary>
    private const string NotInClipboard = "BinaryFormatter is not supported in clipboard or drag-and-drop operations.";

    /// <summary>The key of the tests that change the switches, which are global to the process.</summary>
    private const string SwitchLock = "BinaryFormatterSwitches";

    /// <summary>The name of the switch that enables BinaryFormatter in the process.</summary>
    private const string ProcessSwitch = "System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization";

    /// <summary>The name of the switch that enables BinaryFormatter for the clipboard and drag and drop.</summary>
    private const string ClipboardSwitch = "Windows.ClipboardDragDrop.EnableUnsafeBinaryFormatterSerialization";

    /// <summary>The identifier that precedes a serialized object in the data of a format.</summary>
    private static readonly byte[] Identifier = new Guid(0xFD9EA796, 0x3B13, 0x4370, 0xA6, 0x79, 0x56, 0x10, 0x6B, 0xB2, 0x88, 0xFB).ToByteArray();

    /// <summary>The numbers of the arrays and lists.</summary>
    private static readonly int[] Pair = [First, Second];

    /// <summary>The header of the binary records: record type, root id, header id, major and minor version.</summary>
    private static readonly byte[] Header = [0, 1, 0, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF, 1, 0, 0, 0, 0, 0, 0, 0];

    /// <summary>The bytes of an integer list written as the data of a format starts with the identifier and the header of the binary records.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WireStartsWithTheIdentifierAndTheHeader()
    {
        var wire = Encode(new List<int> { First, Second });
        await Assert.That(wire.AsSpan(0, IdentifierLength).SequenceEqual(Identifier)).IsTrue();
        await Assert.That(wire.AsSpan(IdentifierLength, HeaderLength).SequenceEqual(Header)).IsTrue();
        await Assert.That(wire[^1]).IsEqualTo(EndRecord);
    }

    /// <summary>Numbers survive a trip through the bytes and the typed request.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task NumbersRoundTrip()
    {
        await Assert.That(RoundTrip(MemberValue)).IsEqualTo(MemberValue);
        await Assert.That(RoundTrip(decimal.MaxValue / Second)).IsEqualTo(decimal.MaxValue / Second);
    }

    /// <summary>Dates and time spans survive a trip through the bytes and the typed request.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TimesRoundTrip()
    {
        var stamp = DateTime.SpecifyKind(DateTime.UnixEpoch.AddDays(Second), DateTimeKind.Utc);
        await Assert.That(RoundTrip(stamp)).IsEqualTo(stamp);
        await Assert.That(RoundTrip(stamp).Kind).IsEqualTo(DateTimeKind.Utc);
        await Assert.That(RoundTrip(TimeSpan.FromSeconds(First))).IsEqualTo(TimeSpan.FromSeconds(First));
    }

    /// <summary>Drawing structures survive a trip through the bytes and the typed request.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DrawingStructuresRoundTrip()
    {
        System.Drawing.Point point = new(First, Second);
        RectangleF rectangle = new(Fraction, Fraction, Fraction, Fraction);
        await Assert.That(RoundTrip(point)).IsEqualTo(point);
        await Assert.That(RoundTrip(rectangle)).IsEqualTo(rectangle);
    }

    /// <summary>Arrays and lists of primitives and strings survive a trip through the bytes and the typed request.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ArraysAndListsRoundTrip()
    {
        await Assert.That(RoundTrip<int[]>([.. Pair]).AsSpan().SequenceEqual(Pair)).IsTrue();
        await Assert.That(RoundTrip(new List<int> { First, Second }).SequenceEqual(Pair)).IsTrue();
        await Assert.That(RoundTrip(new List<string> { "x", "y" }).Count).IsEqualTo(Pair.Length);
    }

    /// <summary>Hash tables and array lists of primitives and strings round trip.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CollectionsOfPrimitivesRoundTrip()
    {
        var table = RoundTrip(new Hashtable { ["one"] = 1, ["two"] = "2", [Second] = null });
        var list = RoundTrip(new ArrayList { 1, "two", null, Fraction });
        await Assert.That(table.Count).IsEqualTo(Entries);
        await Assert.That(table["one"]).IsEqualTo(1);
        await Assert.That(table["two"]).IsEqualTo("2");
        await Assert.That(table.ContainsKey(Second)).IsTrue();
        await Assert.That(list.Count).IsEqualTo(Entries + 1);
        await Assert.That(list[1]).IsEqualTo("two");
        await Assert.That(list[2]).IsNull();
        await Assert.That(list[Entries]).IsEqualTo(Fraction);
    }

    /// <summary>The untyped request reads the supported objects without any switch.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task UntypedRequestReadsSupportedObjects()
    {
        var received = Receive(new List<int> { First });
        await Assert.That(received.GetData(Format) is List<int> { Count: 1 }).IsTrue();
        await Assert.That(received.GetDataPresent(Format)).IsTrue();
    }

    /// <summary>A class that no reader knows is not read until a consumer asks, and then the typed API without a resolver names itself.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task UnknownClassNeedsAResolverForTheTypedApi()
    {
        var received = ReceiveWire(CustomClassWire());
        var present = received.GetDataPresent(Format);
        var failure = Capture(() => received.TryGetData<CustomType>(Format, out _));
        await Assert.That(present).IsTrue();
        await Assert.That(failure).IsTypeOf<NotSupportedException>();
        await Assert.That(failure!.Message.Contains("'resolver'", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>The untyped request for a class that only BinaryFormatter reads raises what WPF raises when the application did not opt in.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [NotInParallel(SwitchLock)]
    public async Task UnknownClassRaisesTheBinaryFormatterSwitchMessage()
    {
        var received = ReceiveWire(CustomClassWire());
        Exception? untyped = null;
        Exception? withResolver = null;
        Exception? disabled = null;
        WithSwitches(
            true,
            false,
            () =>
            {
                untyped = Capture(() => received.GetData(Format));
                withResolver = Capture(() => received.TryGetData<CustomType>(Format, static _ => typeof(CustomType), true, out _));
            });
        WithSwitches(false, false, () => disabled = Capture(() => received.GetData(Format)));
        await Assert.That(untyped).IsTypeOf<NotSupportedException>();
        await Assert.That(untyped!.Message).IsEqualTo(NotInClipboard);
        await Assert.That(withResolver!.Message).IsEqualTo(NotInClipboard);
        await Assert.That(disabled!.Message.StartsWith("BinaryFormatter serialization and deserialization are disabled", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A predefined format that holds a class that only BinaryFormatter reads is refused with the restricted type message once the switches are on.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [NotInParallel(SwitchLock)]
    public async Task PredefinedFormatsRaiseTheRestrictedTypeMessage()
    {
        var received = new DataObject();
        _ = DataObjectSerialization.TryDecode(DataFormats.Dib, CustomClassWire(), out var payload);
        received.SetData(DataFormats.Dib, payload!, false);
        object? untyped = null;
        Exception? typed = null;
        WithSwitches(
            true,
            true,
            () =>
            {
                untyped = received.GetData(DataFormats.Dib);
                typed = Capture(() => received.TryGetData<byte[]>(DataFormats.Dib, out _));
            });
        await Assert.That(untyped).IsNull();
        await Assert.That(typed).IsTypeOf<NotSupportedException>();
        await Assert.That(typed!.Message).IsEqualTo("Clipboard contains an unexpected type.");
    }

    /// <summary>JSON data is read as the type that was stored, in the same process and through the bytes, and carries the JSON class of WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task JsonDataRoundTrips()
    {
        DataObject source = new();
        JsonPoint expected = new(First, Second);
        source.SetDataAsJson(Format, expected);
        var inProcess = source.TryGetData<JsonPoint>(Format, out var same);
        _ = DataObjectSerialization.TryEncode(source, Format, out var wire);
        var received = ReceiveWire(wire);
        var viaBytes = received.TryGetData<JsonPoint>(Format, out var other);
        await Assert.That(inProcess).IsTrue();
        await Assert.That(same).IsEqualTo(expected);
        await Assert.That(viaBytes).IsTrue();
        await Assert.That(other).IsEqualTo(expected);
        await Assert.That(Encoding.ASCII.GetString(wire).Contains("System.Private.Windows.VirtualJson", StringComparison.Ordinal)).IsTrue();
        await Assert.That(Encoding.UTF8.GetString(wire).Contains("\"X\":10", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>JSON data is read as <see cref="object"/> when the resolver names the stored type, and a request for <see cref="object"/> without a resolver is refused.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task JsonDataIsReadAsObjectThroughAResolver()
    {
        DataObject source = new();
        JsonPoint expected = new(First, Second);
        source.SetDataAsJson(Format, expected);
        _ = DataObjectSerialization.TryEncode(source, Format, out var wire);
        var received = ReceiveWire(wire);
        var read = received.TryGetData<object>(Format, static name => name.Name == nameof(JsonPoint) ? typeof(JsonPoint) : null, false, out var value);
        var inProcess = source.TryGetData<object>(Format, static name => name.Name == nameof(JsonPoint) ? typeof(JsonPoint) : null, false, out var same);
        var withoutResolver = Capture(() => received.TryGetData<object>(Format, out _));
        await Assert.That(read).IsTrue();
        await Assert.That(value).IsEqualTo(expected);
        await Assert.That(inProcess).IsTrue();
        await Assert.That(same).IsEqualTo(expected);
        await Assert.That(withoutResolver).IsTypeOf<NotSupportedException>();
    }

    /// <summary>SetDataAsJson refuses what WPF refuses.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SetDataAsJsonValidatesItsArguments()
    {
        var data = new DataObject();
        await Assert.That(Capture(() => data.SetDataAsJson(" ", new JsonPoint(1, 1)))).IsTypeOf<ArgumentException>();
        await Assert.That(Capture(() => data.SetDataAsJson<JsonPoint?>(Format, null))).IsTypeOf<ArgumentNullException>();
        await Assert.That(Capture(() => data.SetDataAsJson(DataFormats.UnicodeText, "text"))).IsTypeOf<ArgumentException>();
        await Assert.That(Capture(() => data.SetDataAsJson(Format, new DataObject()))).IsTypeOf<ArgumentException>();
    }

    /// <summary>The typed request checks the format against the type, and an unbounded type needs a resolver.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TypedRequestsValidateFormatAndType()
    {
        var data = new DataObject(DataFormats.UnicodeText, "text");
        data.SetData(Format, "custom");
        await Assert.That(Capture(() => data.TryGetData<int>(DataFormats.UnicodeText, out _))).IsTypeOf<NotSupportedException>();
        await Assert.That(Capture(() => data.TryGetData<object>(Format, out _))).IsTypeOf<NotSupportedException>();
        await Assert.That(Capture(() => data.TryGetData<string>(" ", out _))).IsTypeOf<ArgumentException>();
        await Assert.That(Capture(() => data.TryGetData<string>(Format, null!, true, out _))).IsTypeOf<ArgumentNullException>();
        await Assert.That(data.TryGetData<string>(Format, out var text)).IsTrue();
        await Assert.That(text).IsEqualTo("custom");
    }

    /// <summary>Encodes an object as the data of a format.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The data of the format.</returns>
    private static byte[] Encode(object value)
    {
        DataObject data = new();
        data.SetData(Format, value);
        _ = DataObjectSerialization.TryEncode(data, Format, out var wire);
        return wire;
    }

    /// <summary>Takes the data of a format as another process would put it in a data object.</summary>
    /// <param name="wire">The data of the format.</param>
    /// <returns>The data object.</returns>
    private static DataObject ReceiveWire(byte[] wire)
    {
        DataObject data = new();
        _ = DataObjectSerialization.TryDecode(Format, wire, out var payload);
        data.SetData(Format, payload!, false);
        return data;
    }

    /// <summary>Sends an object through the bytes into a new data object.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The data object.</returns>
    private static DataObject Receive(object value) => ReceiveWire(Encode(value));

    /// <summary>Sends an object through the bytes and reads it back as its own type.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <param name="value">The object.</param>
    /// <returns>The object that was read.</returns>
    private static T RoundTrip<T>(T value)
    {
        var received = Receive(value!);
        _ = received.TryGetData<T>(Format, out var read);
        return read;
    }

    /// <summary>Runs an action with the BinaryFormatter switches set, and sets them back afterwards.</summary>
    /// <param name="process">The value of the switch of the process.</param>
    /// <param name="clipboard">The value of the switch of the clipboard and drag and drop.</param>
    /// <param name="action">The action.</param>
    private static void WithSwitches(bool process, bool clipboard, Action action)
    {
        _ = AppContext.TryGetSwitch(ProcessSwitch, out var previousProcess);
        _ = AppContext.TryGetSwitch(ClipboardSwitch, out var previousClipboard);
        ReflectionFallbackCacheIsolation.SetSwitch(ProcessSwitch, process);
        ReflectionFallbackCacheIsolation.SetSwitch(ClipboardSwitch, clipboard);
        try
        {
            action();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ProcessSwitch, previousProcess);
            ReflectionFallbackCacheIsolation.SetSwitch(ClipboardSwitch, previousClipboard);
        }
    }

    /// <summary>Gets the exception that an action raises.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return exception;
        }
    }

    /// <summary>Writes the data of a format that holds an object of a class that no reader knows.</summary>
    /// <returns>The identifier and the binary records.</returns>
    private static byte[] CustomClassWire()
    {
        using MemoryStream stream = new();
        using (BinaryWriter writer = new(stream, new UTF8Encoding(false), leaveOpen: true))
        {
            writer.Write(Identifier);
            writer.Write(Header);
            writer.Write(SystemClassRecord);
            writer.Write(1);
            writer.Write(CustomClass);
            writer.Write(1);
            writer.Write("a");
            writer.Write((byte)0);
            writer.Write(Int32Primitive);
            writer.Write(MemberValue);
            writer.Write(EndRecord);
        }

        return stream.ToArray();
    }

    /// <summary>A class that only BinaryFormatter reads.</summary>
    public sealed class CustomType
    {
        /// <summary>Gets or sets a number.</summary>
        public int A { get; set; }
    }

    /// <summary>A value that is stored as JSON.</summary>
    /// <param name="X">The horizontal coordinate.</param>
    /// <param name="Y">The vertical coordinate.</param>
    internal sealed record JsonPoint(int X, int Y);
}

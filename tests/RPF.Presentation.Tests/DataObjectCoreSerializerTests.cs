// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Formats.Nrbf;
using System.Runtime.Serialization;
using DrawingColor = System.Drawing.Color;
using KnownColor = System.Drawing.KnownColor;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the cases that WPF 11 hands to the serializer of System.Private.Windows.Core: <see cref="DrawingColor"/> in the binary format,
/// JSON data read as <see cref="object"/> without a resolver, <c>BinaryFormatter</c> under its two switches, and the exception that
/// takes the place of an object that cannot be written.
/// </summary>
public sealed class DataObjectCoreSerializerTests
{
    /// <summary>A format that an application defines.</summary>
    private const string Format = "application/x-rpf-core-serializer-test";

    /// <summary>The length of the identifier that precedes a serialized object.</summary>
    private const int IdentifierLength = 16;

    /// <summary>The library of the drawing types, as the writer of System.Private.Windows.Core names it.</summary>
    private const string DrawingLibrary = "System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a";

    /// <summary>The state of a color that has an ARGB value.</summary>
    private const short ArgbValidState = 2;

    /// <summary>The ARGB value of the test color.</summary>
    private const int Argb = 0x0A141E28;

    /// <summary>The key of the tests that change the switches, which are global to the process.</summary>
    private const string SwitchLock = "BinaryFormatterSwitches";

    /// <summary>The name of the switch that enables BinaryFormatter in the process.</summary>
    private const string ProcessSwitch = "System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization";

    /// <summary>The name of the switch that enables BinaryFormatter for the clipboard and drag and drop.</summary>
    private const string ClipboardSwitch = "Windows.ClipboardDragDrop.EnableUnsafeBinaryFormatterSerialization";

    /// <summary>The message of the exception when BinaryFormatter is disabled in the process.</summary>
    private const string Disabled =
        "BinaryFormatter serialization and deserialization are disabled within this application. See https://aka.ms/binaryformatter for more information.";

    /// <summary>The message of the exception when BinaryFormatter is not enabled for the clipboard.</summary>
    private const string NotInClipboard = "BinaryFormatter is not supported in clipboard or drag-and-drop operations.";

    /// <summary>The message of the in-box BinaryFormatter, which has no implementation.</summary>
    private const string Removed = "BinaryFormatter serialization and deserialization have been removed. See https://aka.ms/binaryformatter for more information.";

    /// <summary>The message for a predefined format that holds an object of an unexpected type.</summary>
    private const string Unexpected = "Clipboard contains an unexpected type.";

    /// <summary>The <c>DV_E_TYMED</c> result, which WPF returns for an object that is neither serializable nor written by the serializer.</summary>
    private const int InvalidMedium = unchecked((int)0x80040069);

    /// <summary>The first number of the stored values.</summary>
    private const int First = 3;

    /// <summary>The second number of the stored values.</summary>
    private const int Second = 4;

    /// <summary>The record type of a system class with members and types.</summary>
    private const byte SystemClassWithMembersAndTypes = 4;

    /// <summary>The primitive type of a 32-bit integer.</summary>
    private const byte Int32Type = 8;

    /// <summary>The record type that ends the records.</summary>
    private const byte MessageEnd = 11;

    /// <summary>The record type of a string object.</summary>
    private const byte BinaryObjectString = 6;

    /// <summary>The object id that the writer of System.Private.Windows.Core gives the name of a color, which is also the id of the drawing library.</summary>
    private const byte ColorNameId = 2;

    /// <summary>A color name that is not the name of a known color.</summary>
    private const string CustomName = "Custom";

    /// <summary>The colors that round trip, of every kind the color structure has.</summary>
    private static readonly DrawingColor[] Colors =
    [
        DrawingColor.Red,
        DrawingColor.FromKnownColor(KnownColor.ControlText),
        DrawingColor.FromArgb(Argb),
        DrawingColor.FromName("Blue"),
        DrawingColor.Empty,
    ];

    /// <summary>
    /// A color is written as the class of System.Drawing with the four members of the writer of System.Private.Windows.Core.
    /// That writer gives the name of a color the object id 2, which the drawing library already has, so the decoder of the runtime refuses a color with its own name.
    /// </summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ColorIsWrittenAsTheDrawingClass()
    {
        var argb = Records(DrawingColor.FromArgb(Argb));
        var known = Records(DrawingColor.FromKnownColor(KnownColor.ControlText));
        var named = Encode(DrawingColor.FromName(CustomName));
        byte[] nameRecord = [BinaryObjectString, ColorNameId, 0, 0, 0, (byte)CustomName.Length, .. "Custom"u8];

        await Assert.That(argb.TypeName.FullName).IsEqualTo("System.Drawing.Color");
        await Assert.That(argb.TypeName.AssemblyName!.FullName).IsEqualTo(DrawingLibrary);
        await Assert.That(argb.GetString("name")).IsNull();
        await Assert.That(argb.GetInt64("value")).IsEqualTo((long)Argb);
        await Assert.That(argb.GetInt16("knownColor")).IsEqualTo((short)0);
        await Assert.That(argb.GetInt16("state")).IsEqualTo(ArgbValidState);
        await Assert.That(known.GetInt16("knownColor")).IsEqualTo((short)KnownColor.ControlText);
        await Assert.That(named.AsSpan().IndexOf(nameRecord)).IsGreaterThan(0);
        await Assert.That(static () => Records(DrawingColor.FromName(CustomName))).Throws<SerializationException>();
    }

    /// <summary>Every kind of color comes back equal, by the typed and the untyped requests.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ColorsRoundTrip()
    {
        foreach (var color in Colors)
        {
            var received = Receive(color);
            var typed = received.TryGetData<DrawingColor>(Format, out var read);
            await Assert.That(typed).IsTrue();
            await Assert.That(read).IsEqualTo(color);
            await Assert.That(received.GetData(Format)).IsEqualTo(color);
        }
    }

    /// <summary>A color with its own name, which the decoder refuses, raises the exception of the decoder when it is read from another process.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ColorsWithTheirOwnNameAreNotReadBack()
    {
        var received = Receive(DrawingColor.FromName(CustomName));
        await Assert.That(() => received.TryGetData<DrawingColor>(Format, out _)).Throws<SerializationException>();
    }

    /// <summary>JSON data that another process wrote is read by the untyped request as the type it names, as WPF binds it with <c>Type.GetType</c>.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task JsonDataIsReadAsObjectWithoutAResolver()
    {
        DataObjectSerializedObjectsTests.JsonPoint expected = new(First, Second);
        var received = ReceiveJson(expected);

        await Assert.That(received.GetData(Format)).IsEqualTo(expected);
    }

    /// <summary>A resolver that binds the stored type to <see cref="object"/> reads the JSON data as the stored type.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task JsonDataBoundToObjectIsReadAsTheStoredType()
    {
        DataObjectSerializedObjectsTests.JsonPoint expected = new(First, Second);
        var received = ReceiveJson(expected);
        var read = received.TryGetData<object>(Format, static _ => typeof(object), false, out var value);

        await Assert.That(read).IsTrue();
        await Assert.That(value).IsEqualTo(expected);
    }

    /// <summary>With both switches on, a class that only BinaryFormatter reads goes to BinaryFormatter, whose in-box implementation raises its own exception.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [NotInParallel(SwitchLock)]
    public async Task BothSwitchesHandTheReadToBinaryFormatter()
    {
        var received = ReceiveWire(SerializedClassWire());
        Exception? untyped = null;
        Exception? typed = null;
        WithSwitches(
            true,
            true,
            () =>
            {
                untyped = Capture(() => received.GetData(Format));
                typed = Capture(() => received.TryGetData<SerializableThing>(Format, static _ => typeof(SerializableThing), true, out _));
            });

        await Assert.That(untyped).IsTypeOf<PlatformNotSupportedException>();
        await Assert.That(untyped!.Message).IsEqualTo(Removed);
        await Assert.That(typed).IsTypeOf<PlatformNotSupportedException>();
        await Assert.That(typed!.Message).IsEqualTo(Removed);
    }

    /// <summary>
    /// A serializable object that the serializer does not write is replaced, as WPF does when it renders the format, by the exception that
    /// the checks of the switches raise; with both switches on BinaryFormatter is asked, and its in-box implementation raises its own exception.
    /// </summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [NotInParallel(SwitchLock)]
    public async Task UnsupportedSerializableObjectsAreWrittenAsTheException()
    {
        DataObject source = new();
        source.SetData(Format, new SerializableThing());
        string? disabled = null;
        string? notInClipboard = null;
        string? removed = null;
        var encoded = false;
        WithSwitches(false, false, () => disabled = WrittenMessage(source, out encoded));
        WithSwitches(true, false, () => notInClipboard = WrittenMessage(source, out _));
        WithSwitches(true, true, () => removed = WrittenMessage(source, out _));

        await Assert.That(encoded).IsTrue();
        await Assert.That(disabled).IsEqualTo(Disabled);
        await Assert.That(notInClipboard).IsEqualTo(NotInClipboard);
        await Assert.That(removed).IsEqualTo(Removed);
    }

    /// <summary>With both switches on, a predefined format that holds such an object fails to render with the restricted type exception, and nothing is written for it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [NotInParallel(SwitchLock)]
    public async Task PredefinedFormatsRefuseToWriteUnsupportedObjects()
    {
        DataObject source = new();
        source.SetData(DataFormats.Dib, new SerializableThing(), false);
        Exception? failure = null;
        var encoded = true;
        var unsupported = false;
        WithSwitches(
            true,
            true,
            () =>
            {
                encoded = DataObjectSerialization.TryEncode(source, DataFormats.Dib, out _);
                unsupported = DataObjectSerialization.IsUnsupported(source, DataFormats.Dib);
                failure = Capture(() => DataObjectSerialization.Encode(source, DataFormats.Dib));
            });

        await Assert.That(encoded).IsFalse();
        await Assert.That(unsupported).IsTrue();
        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.Message).IsEqualTo(Unexpected);
    }

    /// <summary>An object that is neither serializable nor written by the serializer is not rendered: the format fails with <c>DV_E_TYMED</c>, as in WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PlainObjectsAreNotRendered()
    {
        DataObject source = new();
        source.SetData(Format, new PlainThing());
        var encoded = DataObjectSerialization.TryEncode(source, Format, out _);
        var unsupported = DataObjectSerialization.IsUnsupported(source, Format);
        var failure = Capture(() => DataObjectSerialization.Encode(source, Format));

        await Assert.That(encoded).IsFalse();
        await Assert.That(unsupported).IsTrue();
        await Assert.That(failure).IsAssignableTo<NotSupportedException>();
        await Assert.That(failure!.HResult).IsEqualTo(InvalidMedium);
    }

    /// <summary>Storing a serializable object without a format also stores it as the persistent object format, once, as WPF does.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SerializableObjectsAlsoGoToThePersistentObjectFormat()
    {
        DataObject data = new();
        NotSupportedException first = new("first");
        InvalidOperationException second = new("second");
        data.SetData(first);
        data.SetData(second);
        data.SetData(new PlainThing());

        await Assert.That(data.GetDataPresent(typeof(NotSupportedException))).IsTrue();
        await Assert.That(data.GetData(DataFormats.Serializable)).IsSameReferenceAs(first);
        await Assert.That(data.GetDataPresent(typeof(PlainThing))).IsTrue();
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

    /// <summary>Encodes an object and decodes the root record of its data.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The root record.</returns>
    private static ClassRecord Records(object value)
    {
        var wire = Encode(value);
        using MemoryStream stream = new(wire, IdentifierLength, wire.Length - IdentifierLength, false);
        return (ClassRecord)NrbfDecoder.Decode(stream);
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

    /// <summary>Sends a value stored as JSON through the bytes into a new data object.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The data object.</returns>
    private static DataObject ReceiveJson<T>(T value)
    {
        DataObject source = new();
        source.SetDataAsJson(Format, value);
        _ = DataObjectSerialization.TryEncode(source, Format, out var wire);
        return ReceiveWire(wire);
    }

    /// <summary>Writes the data of a format and reads back the message of the exception that takes the place of the object.</summary>
    /// <param name="source">The data object.</param>
    /// <param name="encoded">Receives whether the eager encoder wrote the data.</param>
    /// <returns>The message, or null when the data is not an exception.</returns>
    private static string? WrittenMessage(DataObject source, out bool encoded)
    {
        encoded = DataObjectSerialization.TryEncode(source, Format, out _);
        var wire = DataObjectSerialization.Encode(source, Format);
        return ReceiveWire(wire).GetData(Format) is NotSupportedException written ? written.Message : null;
    }

    /// <summary>Writes the data of a format that holds an object of a serializable class that no reader knows.</summary>
    /// <returns>The identifier and the binary records.</returns>
    private static byte[] SerializedClassWire()
    {
        using MemoryStream stream = new();
        using (BinaryWriter writer = new(stream, new System.Text.UTF8Encoding(false), leaveOpen: true))
        {
            writer.Write(new Guid(0xFD9EA796, 0x3B13, 0x4370, 0xA6, 0x79, 0x56, 0x10, 0x6B, 0xB2, 0x88, 0xFB).ToByteArray());
            writer.Write((byte)0);
            writer.Write(1);
            writer.Write(-1);
            writer.Write(1);
            writer.Write(0);
            writer.Write(SystemClassWithMembersAndTypes);
            writer.Write(1);
            writer.Write(typeof(SerializableThing).FullName!);
            writer.Write(1);
            writer.Write("Number");
            writer.Write((byte)0);
            writer.Write(Int32Type);
            writer.Write(First);
            writer.Write(MessageEnd);
        }

        return stream.ToArray();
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

    /// <summary>A serializable class that the serializer does not write, so that only BinaryFormatter writes it.</summary>
    [Serializable]
    public sealed class SerializableThing
    {
        /// <summary>Gets or sets a number.</summary>
        public int Number { get; set; } = First;
    }

    /// <summary>A class that is not serializable.</summary>
    public sealed class PlainThing
    {
        /// <summary>Gets or sets a number.</summary>
        public int Number { get; set; } = Second;
    }
}

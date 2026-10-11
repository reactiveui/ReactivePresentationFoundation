// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using MS.Internal.Ink.GestureRecognition;

namespace RPF.Media.Tests;

/// <summary>Verifies how the Tablet PC gesture recognizer is driven and how its results are read, with a stand-in for the library so it runs on every system.</summary>
public sealed class NativeGestureContextTests
{
    /// <summary>The HRESULT of a failure.</summary>
    private const int Failure = unchecked((int)0x8000_4005);

    /// <summary>The number of ranges that are expected for two gestures.</summary>
    private const int TwoRanges = 2;

    /// <summary>The number of lattice results that the test expects.</summary>
    private const int FourResults = 4;

    /// <summary>The number of integers of a range of results.</summary>
    private const int RangeInts = 2;

    /// <summary>The number of floats of a transform.</summary>
    private const int TransformFloats = 6;

    /// <summary>The number of integers of the metrics of a property.</summary>
    private const int MetricsInts = 4;

    /// <summary>The number of machine words of the properties of a lattice element or column.</summary>
    private const int PropertiesWords = 2;

    /// <summary>The number of machine words of a lattice or a lattice column.</summary>
    private const int LatticeWords = 7;

    /// <summary>The index of the machine word of the best result columns of a lattice.</summary>
    private const int BestColumnsWord = 5;

    /// <summary>The index of the machine word of the elements of a lattice column.</summary>
    private const int ElementsWord = 6;

    /// <summary>The offset in bytes of the data of a lattice element, after the score and the type.</summary>
    private const int DataOffset = 8;

    /// <summary>The first value of the range of gestures.</summary>
    private const ushort GestureNull = 0xF000;

    /// <summary>The number of gestures in the range of all gestures.</summary>
    private const ushort AllCount = 256;

    /// <summary>The number of values of a packet.</summary>
    private const int PacketLength = 3;

    /// <summary>The horizontal position of the second point.</summary>
    private const double SecondX = 100;

    /// <summary>The vertical position of the second point.</summary>
    private const double SecondY = 50;

    /// <summary>The number of HIMETRIC units of one hundred device independent units.</summary>
    private const int HundredUnits = 2646;

    /// <summary>The number of HIMETRIC units of fifty device independent units.</summary>
    private const int FiftyUnits = 1323;

    /// <summary>The number of alternates that the stand-in lists.</summary>
    private const int ThreeAlternates = 3;

    /// <summary>The confidence level of an intermediate result.</summary>
    private const uint IntermediateLevel = 1;

    /// <summary>A confidence level that is not defined.</summary>
    private const uint UnknownLevel = 9;

    /// <summary>Without a library or when the recognizer cannot be created there is no engine.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoEngineWithoutALibraryOrARecognizer()
    {
        var failing = new FakeMshwgstApi { CreateRecognizerResult = Failure };

        await Assert.That(NativeGestureEngine.TryCreate(null)).IsNull();
        await Assert.That(NativeGestureEngine.TryCreate(failing)).IsNull();
        await Assert.That(NativeGestureEngine.TryCreate(new FakeMshwgstApi())).IsNotNull();
    }

    /// <summary>A context that cannot be created is an error, and the recognizer of the engine is what it creates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContextThatCannotBeCreatedIsAnError()
    {
        var api = new FakeMshwgstApi { CreateContextResult = Failure };
        var engine = NativeGestureEngine.TryCreate(api)!;
        Guid expected = new("BED9A940-7D48-48E3-9A68-F4887A5A1B2E");

        await Assert.That(() => engine.CreateContext()).Throws<InvalidOperationException>();
        await Assert.That(NativeGestureEngine.GestureRecognizerClass).IsEqualTo(expected);
    }

    /// <summary>All gestures are one range of 256 characters from the first gesture, and a list is one range per gesture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnabledGesturesAreUnicodeRanges()
    {
        var api = new FakeMshwgstApi();
        using var recognizer = CreateRecognizer(api);
        await Assert.That(api.Ranges.Count).IsEqualTo(1);
        await Assert.That(api.Ranges[0].Low).IsEqualTo(GestureNull);
        await Assert.That(api.Ranges[0].Count).IsEqualTo(AllCount);

        recognizer.SetEnabledGestures([ApplicationGesture.Tap, ApplicationGesture.Circle]);
        await Assert.That(api.Ranges.Count).IsEqualTo(TwoRanges);
        await Assert.That((int)api.Ranges[0].Low).IsEqualTo((int)ApplicationGesture.Tap);
        await Assert.That(api.Ranges[0].Count).IsEqualTo((ushort)1);
        await Assert.That((int)api.Ranges[1].Low).IsEqualTo((int)ApplicationGesture.Circle);
    }

    /// <summary>A failure to enable the gestures is an error and the enabled gestures stay as they were.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFailureToEnableKeepsTheGestures()
    {
        var api = new FakeMshwgstApi();
        using var recognizer = CreateRecognizer(api);
        api.SetRangesResult = Failure;

        await Assert.That(() => recognizer.SetEnabledGestures([ApplicationGesture.Tap])).Throws<InvalidOperationException>();
        await Assert.That(recognizer.GetEnabledGestures()[0]).IsEqualTo(ApplicationGesture.AllGestures);
    }

    /// <summary>The strokes are handed over with positions in HIMETRIC units, the pressure and an identity transform, between a reset and the end of the input.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokesAreHandedOverInHimetricUnits()
    {
        var api = new FakeMshwgstApi { HasGetAlternateList = true };
        using var recognizer = CreateRecognizer(api);
        _ = recognizer.Recognize(CreateStrokes());

        await Assert.That(api.Calls.IndexOf("ResetContext")).IsLessThan(api.Calls.IndexOf("AddStroke"));
        await Assert.That(api.Calls.IndexOf("AddStroke")).IsLessThan(api.Calls.IndexOf("EndInkInput"));
        await Assert.That(api.Calls.IndexOf("EndInkInput")).IsLessThan(api.Calls.IndexOf("Process"));
        await Assert.That(api.StrokePackets[0].Length).IsEqualTo(PacketLength * TwoRanges);
        await Assert.That(api.StrokePackets[0][0]).IsEqualTo(0);
        await Assert.That(api.StrokePackets[0][PacketLength]).IsEqualTo(HundredUnits);
        await Assert.That(api.StrokePackets[0][PacketLength + 1]).IsEqualTo(FiftyUnits);
        await Assert.That(api.StrokeProperties[0].Length).IsEqualTo(PacketLength);
        await Assert.That(api.StrokeProperties[0][0].Id).IsEqualTo(StylusPointPropertyIds.X);
        await Assert.That(api.StrokeProperties[0][1].Id).IsEqualTo(StylusPointPropertyIds.Y);
        await Assert.That(api.StrokeProperties[0][TwoRanges].Id).IsEqualTo(StylusPointPropertyIds.NormalPressure);
        await Assert.That(api.Transforms[0].M11).IsEqualTo(1F);
        await Assert.That(api.Transforms[0].M22).IsEqualTo(1F);
        await Assert.That(api.Transforms[0].OffsetX).IsEqualTo(0F);
    }

    /// <summary>The alternates are read with their confidence and destroyed, and a gesture that is not defined is left out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlternatesAreReadAndDestroyed()
    {
        var api = new FakeMshwgstApi { HasGetAlternateList = true };
        api.Alternates.Add(((char)ApplicationGesture.Circle, 0));
        api.Alternates.Add(((char)ApplicationGesture.Square, (int)IntermediateLevel));
        api.Alternates.Add(('a', 0));
        using var recognizer = CreateRecognizer(api);
        var results = recognizer.Recognize(CreateStrokes());

        await Assert.That(results.Count).IsEqualTo(TwoRanges);
        await Assert.That(results[0].ApplicationGesture).IsEqualTo(ApplicationGesture.Circle);
        await Assert.That(results[0].RecognitionConfidence).IsEqualTo(RecognitionConfidence.Strong);
        await Assert.That(results[1].ApplicationGesture).IsEqualTo(ApplicationGesture.Square);
        await Assert.That(results[1].RecognitionConfidence).IsEqualTo(RecognitionConfidence.Intermediate);
        await Assert.That(api.DestroyedAlternates.Count).IsEqualTo(ThreeAlternates);
    }

    /// <summary>The best result of the lattice is read from its columns, and only characters with a gesture count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheLatticeIsReadAtItsOffsets()
    {
        using var memory = new GestureLatticeMemory();
        GestureLatticeElement[][] columns =
        [
            [memory.Element((char)ApplicationGesture.Triangle, 0)],
            [
                memory.Element((char)ApplicationGesture.Circle, 0),
                memory.Element((char)ApplicationGesture.Square, IntermediateLevel),
                memory.Element((char)ApplicationGesture.Star, null),
                memory.Element((char)ApplicationGesture.Check, UnknownLevel),
                memory.Element('a', 0),
                memory.Element((char)ApplicationGesture.Up, 0, 0),
            ],
        ];
        var api = new FakeMshwgstApi { Lattice = memory.Lattice(columns, [1]) };
        using var recognizer = CreateRecognizer(api);
        var results = recognizer.Recognize(CreateStrokes());

        await Assert.That(results.Count).IsEqualTo(FourResults);
        await Assert.That(results[0].ApplicationGesture).IsEqualTo(ApplicationGesture.Circle);
        await Assert.That(results[0].RecognitionConfidence).IsEqualTo(RecognitionConfidence.Strong);
        await Assert.That(results[1].ApplicationGesture).IsEqualTo(ApplicationGesture.Square);
        await Assert.That(results[1].RecognitionConfidence).IsEqualTo(RecognitionConfidence.Intermediate);
        await Assert.That(results[TwoRanges].ApplicationGesture).IsEqualTo(ApplicationGesture.Star);
        await Assert.That(results[TwoRanges].RecognitionConfidence).IsEqualTo(RecognitionConfidence.Poor);
        await Assert.That(results[ThreeAlternates].ApplicationGesture).IsEqualTo(ApplicationGesture.Check);
        await Assert.That(results[ThreeAlternates].RecognitionConfidence).IsEqualTo(RecognitionConfidence.Poor);
    }

    /// <summary>A lattice that is missing or empty gives no results.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEmptyLatticeGivesNoResults()
    {
        var api = new FakeMshwgstApi();
        using var recognizer = CreateRecognizer(api);

        await Assert.That(recognizer.Recognize(CreateStrokes()).Count).IsEqualTo(0);
    }

    /// <summary>A failure to add a stroke or to process is an error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailuresAreErrors()
    {
        var api = new FakeMshwgstApi { HasGetAlternateList = true };
        using var recognizer = CreateRecognizer(api);
        api.AddStrokeResult = Failure;
        await Assert.That(() => recognizer.Recognize(CreateStrokes())).Throws<InvalidOperationException>();

        api.AddStrokeResult = 0;
        api.ProcessResult = Failure;
        await Assert.That(() => recognizer.Recognize(CreateStrokes())).Throws<InvalidOperationException>();
    }

    /// <summary>The context is destroyed once when the recognizer is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheContextIsDestroyedOnce()
    {
        var api = new FakeMshwgstApi();
        var recognizer = CreateRecognizer(api);
        recognizer.Dispose();
        recognizer.Dispose();

        await Assert.That(api.Calls.FindAll(static call => call == "DestroyContext").Count).IsEqualTo(1);
    }

    /// <summary>The structures have the size and the offsets of the structures of the library.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StructuresHaveTheNativeLayout()
    {
        var word = nint.Size;
        await Assert.That(Marshal.SizeOf<GestureCharacterRange>()).IsEqualTo(sizeof(int));
        await Assert.That(Marshal.SizeOf<GestureRecoRange>()).IsEqualTo(RangeInts * sizeof(int));
        await Assert.That(Marshal.SizeOf<GestureTransform>()).IsEqualTo(TransformFloats * sizeof(float));
        await Assert.That(Marshal.SizeOf<GesturePropertyMetrics>()).IsEqualTo(MetricsInts * sizeof(int));
        await Assert.That(Marshal.SizeOf<GestureLatticeProperties>()).IsEqualTo(PropertiesWords * word);
        await Assert.That(Marshal.SizeOf<GestureLatticeColumn>()).IsEqualTo(LatticeWords * word);
        await Assert.That(Marshal.SizeOf<GestureLattice>()).IsEqualTo(LatticeWords * word);
        await Assert.That(Marshal.OffsetOf<GestureLattice>("<Columns>k__BackingField")).IsEqualTo((nint)word);
        await Assert.That(Marshal.OffsetOf<GestureLattice>("<BestResultColumns>k__BackingField")).IsEqualTo((nint)(BestColumnsWord * word));
        await Assert.That(Marshal.OffsetOf<GestureLatticeColumn>("<Elements>k__BackingField")).IsEqualTo((nint)(ElementsWord * word));
        await Assert.That(Marshal.OffsetOf<GestureLatticeElement>("<Data>k__BackingField")).IsEqualTo((nint)DataOffset);
    }

    /// <summary>Creates a recognizer with the stand-in as its engine.</summary>
    /// <param name="api">The stand-in.</param>
    /// <returns>The recognizer.</returns>
    private static GestureRecognizer CreateRecognizer(FakeMshwgstApi api) => new(NativeGestureEngine.TryCreate(api)!, [ApplicationGesture.AllGestures]);

    /// <summary>Creates a stroke from the origin to a second point.</summary>
    /// <returns>The strokes.</returns>
    private static StrokeCollection CreateStrokes() => [new Stroke(new StylusPointCollection([new Point(0, 0), new Point(SecondX, SecondY)]))];
}

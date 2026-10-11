// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks converter line-info services against pinned WPF source.</summary>
/// <remarks>
/// Expectations derive from ServiceProviderContext and ObjectWriterContext at dotnet/wpf
/// commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d; these are not native WPF receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The initial value line.</summary>
    private const int LineServiceInitialLine = 41;

    /// <summary>The initial value position.</summary>
    private const int LineServiceInitialPosition = 13;

    /// <summary>The later live value line.</summary>
    private const int LineServiceLaterLine = 70;

    /// <summary>The later live value position.</summary>
    private const int LineServiceLaterPosition = 5;

    /// <summary>The initial, later live and saved-replay callback count.</summary>
    private const int LineServiceReplayCount = 3;

    /// <summary>The name left unresolved until final replay.</summary>
    private const string LineServiceMissingName = "lineServiceMissing";

    /// <summary>Live converter services expose current coordinates and their availability.</summary>
    /// <param name="line">The current line number.</param>
    /// <param name="position">The current line position.</param>
    /// <param name="hasLineInfo">Whether either coordinate is nonzero.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, 0, false)]
    [Arguments(LineServiceInitialLine, 0, true)]
    [Arguments(0, LineServiceInitialPosition, true)]
    [Arguments(LineServiceInitialLine, LineServiceInitialPosition, true)]
    public async Task ConverterLineInfoServiceUsesLiveCoordinates(int line, int position, bool hasLineInfo)
    {
        var state = new LineServiceState();
        var root = new LineServiceRoot(state);
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            var type = schema.GetXamlType(typeof(LineServiceRoot));
            writer.WriteStartObject(type);
            writer.SetLineInfo(line, position);
            WriteLineServiceValue(writer, type.GetMember(nameof(LineServiceRoot.Value)), new(state, defer: false));
            writer.WriteEndObject();
            await Assert.That(state.Snapshots.Count).IsEqualTo(1);
            await AssertLineServiceSnapshot(state.Snapshots[0], line, position, hasLineInfo);
            await Assert.That(state.ValueCalls).IsEqualTo(1);
            await Assert.That(state.Value).IsSameReferenceAs(state.Result);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A saved non-direct reparse has its own zeroed line-info service context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterSavedReplayLineInfoIsIndependentOfLiveCoordinates()
    {
        var state = new LineServiceState();
        var root = new LineServiceRoot(state);
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            var type = schema.GetXamlType(typeof(LineServiceRoot));
            var deferred = new LineServiceInput(state, defer: true);
            writer.WriteStartObject(type);
            writer.SetLineInfo(LineServiceInitialLine, LineServiceInitialPosition);
            WriteLineServiceValue(writer, type.GetMember(nameof(LineServiceRoot.Value)), deferred);
            await Assert.That(state.Snapshots.Count).IsEqualTo(1);
            await Assert.That(state.ValueCalls).IsEqualTo(0);
            writer.SetLineInfo(LineServiceLaterLine, LineServiceLaterPosition);
            WriteLineServiceValue(writer, type.GetMember(nameof(LineServiceRoot.Observation)), new(state, defer: false));
            writer.WriteEndObject();
            await Assert.That(state.Snapshots.Count).IsEqualTo(LineServiceReplayCount);
            await AssertLineServiceSnapshot(state.Snapshots[0], LineServiceInitialLine, LineServiceInitialPosition, hasLineInfo: true);
            await AssertLineServiceSnapshot(state.Snapshots[1], LineServiceLaterLine, LineServiceLaterPosition, hasLineInfo: true);
            await AssertLineServiceSnapshot(state.Snapshots[2], 0, 0, hasLineInfo: false);
            await Assert.That(state.Snapshots[0].Input).IsSameReferenceAs(deferred);
            await Assert.That(state.Snapshots[2].Input).IsSameReferenceAs(deferred);
            await Assert.That(state.Snapshots[2].Context).IsNotSameReferenceAs(state.Snapshots[0].Context);
            await Assert.That(state.ValueCalls).IsEqualTo(1);
            await Assert.That(state.ObservationCalls).IsEqualTo(1);
            await Assert.That(state.Value).IsSameReferenceAs(state.Result);
            await Assert.That(state.Observation).IsSameReferenceAs(state.Result);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes one converter input to the selected member.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="input">The original converter input.</param>
    private static void WriteLineServiceValue(XamlObjectWriter writer, XamlMember member, LineServiceInput input)
    {
        writer.WriteStartMember(member);
        writer.WriteValue(input);
        writer.WriteEndMember();
    }

    /// <summary>Checks the service identity and captured line coordinates.</summary>
    /// <param name="snapshot">The per-conversion observations.</param>
    /// <param name="line">The expected line number.</param>
    /// <param name="position">The expected line position.</param>
    /// <param name="hasLineInfo">The expected availability.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertLineServiceSnapshot(LineServiceSnapshot snapshot, int line, int position, bool hasLineInfo)
    {
        await Assert.That(snapshot.Context).IsNotNull();
        await Assert.That(snapshot.Service).IsNotNull();
        await Assert.That(snapshot.Service).IsSameReferenceAs(snapshot.Context);
        await Assert.That(snapshot.HasLineInfo).IsEqualTo(hasLineInfo);
        await Assert.That(snapshot.LineNumber).IsEqualTo(line);
        await Assert.That(snapshot.LinePosition).IsEqualTo(position);
    }

    /// <summary>Stores one line-info scenario's observations.</summary>
    public sealed class LineServiceState
    {
        /// <summary>Gets the conversion snapshots.</summary>
        public List<LineServiceSnapshot> Snapshots { get; } = [];

        /// <summary>Gets the shared converted result.</summary>
        public LineServiceResult Result { get; } = new();

        /// <summary>Gets or sets the main converted value.</summary>
        public LineServiceResult? Value { get; set; }

        /// <summary>Gets or sets the later converted value.</summary>
        public LineServiceResult? Observation { get; set; }

        /// <summary>Gets or sets the main setter count.</summary>
        public int ValueCalls { get; set; }

        /// <summary>Gets or sets the later setter count.</summary>
        public int ObservationCalls { get; set; }
    }

    /// <summary>Carries per-test state and the replay request through conversion.</summary>
    /// <param name="state">The per-test observations.</param>
    /// <param name="defer">Whether the first conversion requests replay.</param>
    public sealed class LineServiceInput(LineServiceState state, bool defer)
    {
        /// <summary>Gets the per-test observations.</summary>
        public LineServiceState State { get; } = state;

        /// <summary>Gets whether the first conversion requests replay.</summary>
        public bool Defer { get; } = defer;
    }

    /// <summary>Identifies the result of a line-info conversion.</summary>
    public sealed class LineServiceResult
    {
        /// <summary>Gets or sets a result marker.</summary>
        public object? Marker { get; set; }
    }

    /// <summary>Records one converter callback's line-info service values.</summary>
    public sealed class LineServiceSnapshot
    {
        /// <summary>Gets or sets the converter context.</summary>
        public ITypeDescriptorContext? Context { get; set; }

        /// <summary>Gets or sets the original converter input.</summary>
        public object? Input { get; set; }

        /// <summary>Gets or sets the line-info service.</summary>
        public IXamlLineInfo? Service { get; set; }

        /// <summary>Gets or sets the captured availability.</summary>
        public bool? HasLineInfo { get; set; }

        /// <summary>Gets or sets the captured line number.</summary>
        public int? LineNumber { get; set; }

        /// <summary>Gets or sets the captured line position.</summary>
        public int? LinePosition { get; set; }
    }

    /// <summary>Provides two converter-backed members on a supplied root.</summary>
    /// <param name="state">The per-test observations.</param>
    public sealed class LineServiceRoot(LineServiceState state)
    {
        /// <summary>Gets the per-test observations.</summary>
        public LineServiceState State { get; } = state;

        /// <summary>Gets or sets the main converted value.</summary>
        [TypeConverter(typeof(LineServiceConverter))]
        public LineServiceResult? Value
        {
            get => State.Value;
            set
            {
                State.ValueCalls++;
                State.Value = value;
            }
        }

        /// <summary>Gets or sets the later converted value.</summary>
        [TypeConverter(typeof(LineServiceConverter))]
        public LineServiceResult? Observation
        {
            get => State.Observation;
            set
            {
                State.ObservationCalls++;
                State.Observation = value;
            }
        }
    }

    /// <summary>Records line-info services and can request one non-direct fixup.</summary>
    public sealed class LineServiceConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(LineServiceInput);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var input = (LineServiceInput)value;
            var service = (IXamlLineInfo?)context!.GetService(typeof(IXamlLineInfo));
            input.State.Snapshots.Add(new()
            {
                Context = context,
                Input = input,
                Service = service,
                HasLineInfo = service?.HasLineInfo,
                LineNumber = service?.LineNumber,
                LinePosition = service?.LinePosition,
            });
            if (input.Defer && input.State.Snapshots.Count == 1)
            {
                var resolver = (IXamlNameResolver)context.GetService(typeof(IXamlNameResolver))!;
                return resolver.GetFixupToken([LineServiceMissingName], false);
            }

            return input.State.Result;
        }
    }
}

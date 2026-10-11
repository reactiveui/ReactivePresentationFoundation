// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks converter service contexts against pinned WPF source.</summary>
/// <remarks>
/// Expectations derive from ServiceProviderContext and ObjectWriterContext at dotnet/wpf
/// commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d. These are not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The base URI assigned to the root.</summary>
    private const string ServiceContextUri = "https://example.test/service-root/";

    /// <summary>The unrelated URI used when probing the service setter.</summary>
    private const string ServiceContextOtherUri = "https://example.test/other/";

    /// <summary>The requested name deliberately left unresolved for final replay.</summary>
    private const string ServiceContextMissingName = "serviceContextMissing";

    /// <summary>The native error emitted by the service URI setter.</summary>
    private const string ServiceContextSetterError = "This setter is not intended to be used directly from your code. Do not call this setter.";

    /// <summary>The number of URI setter inputs: null, current, and different.</summary>
    private const int ServiceContextSetterAttempts = 3;

    /// <summary>The number of contexts recorded across an initial conversion, live conversion, and replay.</summary>
    private const int ServiceContextReplaySnapshots = 3;

    /// <summary>A live converter context exposes WPF descriptor, target and read-only URI services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterServiceContextExposesNativeServices()
    {
        var state = new ServiceContextState();
        var root = new ServiceContextRoot(state);
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            var type = schema.GetXamlType(typeof(ServiceContextRoot));
            var member = type.GetMember(nameof(ServiceContextRoot.Value));
            writer.WriteStartObject(type);
            WriteServiceContextBase(writer);
            WriteServiceContextValue(writer, member, new(state, defer: false));
            writer.WriteEndObject();
            await Assert.That(state.Snapshots.Count).IsEqualTo(1);
            await AssertServiceContextSnapshot(state.Snapshots[0], root, member, new(ServiceContextUri));
            await Assert.That(state.ValueCalls).IsEqualTo(1);
            await Assert.That(state.Value).IsSameReferenceAs(state.Result);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A saved reparse retains its base URI after a later root base directive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterSavedContextRetainsBaseUriAndNativeServices()
    {
        var state = new ServiceContextState();
        var root = new ServiceContextRoot(state);
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            var type = schema.GetXamlType(typeof(ServiceContextRoot));
            var deferredMember = type.GetMember(nameof(ServiceContextRoot.Value));
            var liveMember = type.GetMember(nameof(ServiceContextRoot.Observation));
            var deferred = new ServiceContextInput(state, defer: true);
            writer.WriteStartObject(type);
            WriteServiceContextValue(writer, deferredMember, deferred);
            await Assert.That(state.Snapshots.Count).IsEqualTo(1);
            await Assert.That(state.ValueCalls).IsEqualTo(0);
            WriteServiceContextBase(writer);
            WriteServiceContextValue(writer, liveMember, new(state, defer: false));
            writer.WriteEndObject();
            await Assert.That(state.Snapshots.Count).IsEqualTo(ServiceContextReplaySnapshots);
            await AssertServiceContextSnapshot(state.Snapshots[0], root, deferredMember, expectedBase: null);
            await AssertServiceContextSnapshot(state.Snapshots[1], root, liveMember, new(ServiceContextUri));
            await AssertServiceContextSnapshot(state.Snapshots[2], root, deferredMember, expectedBase: null);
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

    /// <summary>Writes the root base directive.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    private static void WriteServiceContextBase(XamlObjectWriter writer)
    {
        writer.WriteStartMember(XamlLanguage.Base);
        writer.WriteValue(ServiceContextUri);
        writer.WriteEndMember();
    }

    /// <summary>Writes one converter input to the selected property.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="input">The original converter input.</param>
    private static void WriteServiceContextValue(XamlObjectWriter writer, XamlMember member, ServiceContextInput input)
    {
        writer.WriteStartMember(member);
        writer.WriteValue(input);
        writer.WriteEndMember();
    }

    /// <summary>Checks one captured converter service context.</summary>
    /// <param name="snapshot">The captured observations.</param>
    /// <param name="root">The receiving root.</param>
    /// <param name="member">The receiving member.</param>
    /// <param name="expectedBase">The expected base URI.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertServiceContextSnapshot(ServiceContextSnapshot snapshot, ServiceContextRoot root, XamlMember member, Uri? expectedBase)
    {
        await Assert.That(snapshot.DescriptorInstance).IsNull();
        await Assert.That(snapshot.DescriptorProperty).IsNull();
        await Assert.That(snapshot.Container).IsNull();
        await Assert.That(snapshot.Changing).IsFalse();
        await Assert.That(snapshot.ChangedCalled).IsTrue();
        await Assert.That(snapshot.TargetObject).IsSameReferenceAs(root);
        await Assert.That(snapshot.TargetProperty).IsSameReferenceAs(member.UnderlyingMember);
        await Assert.That(snapshot.InitialBase).IsEqualTo(expectedBase);
        await Assert.That(snapshot.SetterErrors.Count).IsEqualTo(ServiceContextSetterAttempts);
        await Assert.That(snapshot.AfterSetter.Count).IsEqualTo(ServiceContextSetterAttempts);
        foreach (var error in snapshot.SetterErrors)
        {
            await Assert.That(error).IsTypeOf<InvalidOperationException>();
            await Assert.That(error.Message).IsEqualTo(ServiceContextSetterError);
            await Assert.That(error.InnerException).IsNull();
        }

        foreach (var after in snapshot.AfterSetter)
        {
            await Assert.That(after).IsSameReferenceAs(snapshot.InitialBase);
        }
    }

    /// <summary>Holds observations for one converter service scenario.</summary>
    public sealed class ServiceContextState
    {
        /// <summary>Gets the snapshots captured by conversion callbacks.</summary>
        public List<ServiceContextSnapshot> Snapshots { get; } = [];

        /// <summary>Gets the converted result shared by both properties.</summary>
        public ServiceContextResult Result { get; } = new();

        /// <summary>Gets or sets the main converted value.</summary>
        public ServiceContextResult? Value { get; set; }

        /// <summary>Gets or sets the later live converted value.</summary>
        public ServiceContextResult? Observation { get; set; }

        /// <summary>Gets or sets the main setter count.</summary>
        public int ValueCalls { get; set; }

        /// <summary>Gets or sets the later live setter count.</summary>
        public int ObservationCalls { get; set; }
    }

    /// <summary>Carries per-test state into conversion and optional replay.</summary>
    /// <param name="state">The per-test observations.</param>
    /// <param name="defer">Whether the initial conversion requests replay.</param>
    public sealed class ServiceContextInput(ServiceContextState state, bool defer)
    {
        /// <summary>Gets the per-test observations.</summary>
        public ServiceContextState State { get; } = state;

        /// <summary>Gets whether initial conversion requests replay.</summary>
        public bool Defer { get; } = defer;
    }

    /// <summary>Identifies a successfully converted value.</summary>
    public sealed class ServiceContextResult
    {
        /// <summary>Gets or sets a marker for the converted value.</summary>
        public object? Marker { get; set; }
    }

    /// <summary>Captures the service values and URI setter results from one conversion.</summary>
    public sealed class ServiceContextSnapshot
    {
        /// <summary>Gets or sets the original converter context.</summary>
        public ITypeDescriptorContext? Context { get; set; }

        /// <summary>Gets or sets the original converter input.</summary>
        public object? Input { get; set; }

        /// <summary>Gets or sets the descriptor context instance.</summary>
        public object? DescriptorInstance { get; set; }

        /// <summary>Gets or sets the descriptor context property.</summary>
        public PropertyDescriptor? DescriptorProperty { get; set; }

        /// <summary>Gets or sets the descriptor context container.</summary>
        public IContainer? Container { get; set; }

        /// <summary>Gets or sets whether component changing was allowed.</summary>
        public bool Changing { get; set; }

        /// <summary>Gets or sets whether component changed completed.</summary>
        public bool ChangedCalled { get; set; }

        /// <summary>Gets or sets the target object service result.</summary>
        public object? TargetObject { get; set; }

        /// <summary>Gets or sets the target property service result.</summary>
        public object? TargetProperty { get; set; }

        /// <summary>Gets or sets the initial URI service result.</summary>
        public Uri? InitialBase { get; set; }

        /// <summary>Gets the errors raised by URI setter attempts.</summary>
        public List<InvalidOperationException> SetterErrors { get; } = [];

        /// <summary>Gets the URI observed after each setter attempt.</summary>
        public List<Uri?> AfterSetter { get; } = [];
    }

    /// <summary>Provides two converter-backed properties on a supplied root.</summary>
    /// <param name="state">The per-test observations.</param>
    public sealed class ServiceContextRoot(ServiceContextState state)
    {
        /// <summary>Gets the per-test observations.</summary>
        public ServiceContextState State { get; } = state;

        /// <summary>Gets or sets the main converted value.</summary>
        [TypeConverter(typeof(ServiceContextConverter))]
        public ServiceContextResult? Value
        {
            get => State.Value;
            set
            {
                State.ValueCalls++;
                State.Value = value;
            }
        }

        /// <summary>Gets or sets the later live converted value.</summary>
        [TypeConverter(typeof(ServiceContextConverter))]
        public ServiceContextResult? Observation
        {
            get => State.Observation;
            set
            {
                State.ObservationCalls++;
                State.Observation = value;
            }
        }
    }

    /// <summary>Observes services and can request one non-direct name fixup.</summary>
    public sealed class ServiceContextConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(ServiceContextInput);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var input = (ServiceContextInput)value;
            var services = context!;
            var target = (IProvideValueTarget)services.GetService(typeof(IProvideValueTarget))!;
            var uri = (IUriContext)services.GetService(typeof(IUriContext))!;
            var snapshot = new ServiceContextSnapshot
            {
                Context = services,
                Input = input,
                DescriptorInstance = services.Instance,
                DescriptorProperty = services.PropertyDescriptor,
                Container = services.Container,
                Changing = services.OnComponentChanging(),
                TargetObject = target.TargetObject,
                TargetProperty = target.TargetProperty,
                InitialBase = uri.BaseUri,
            };
            services.OnComponentChanged();
            snapshot.ChangedCalled = true;
            CaptureServiceContextUriSetters(uri, snapshot);
            input.State.Snapshots.Add(snapshot);
            if (input.Defer && input.State.Snapshots.Count == 1)
            {
                var resolver = (IXamlNameResolver)services.GetService(typeof(IXamlNameResolver))!;
                return resolver.GetFixupToken([ServiceContextMissingName], false);
            }

            return input.State.Result;
        }

        /// <summary>Records each URI setter exception and subsequent getter value.</summary>
        /// <param name="uri">The URI service.</param>
        /// <param name="snapshot">The per-conversion observations.</param>
        private static void CaptureServiceContextUriSetters(IUriContext uri, ServiceContextSnapshot snapshot)
        {
            foreach (var candidate in new Uri?[] { null, snapshot.InitialBase, new(ServiceContextOtherUri) })
            {
                try
                {
                    uri.BaseUri = candidate!;
                }
                catch (InvalidOperationException error)
                {
                    snapshot.SetterErrors.Add(error);
                }

                snapshot.AfterSetter.Add(uri.BaseUri);
            }
        }
    }
}

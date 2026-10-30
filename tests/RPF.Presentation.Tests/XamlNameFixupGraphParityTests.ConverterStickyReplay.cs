// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Security;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks delayed property conversion retry against pinned WPF source.</summary>
/// <remarks>
/// Source-derived from XamlObjectWriter.ProcessNameFixup_Reparse, Logic_CreateFromValue,
/// and PartialTrustTolerantRuntime at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. These are not native runtime receipts.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Requests access fallback when the descriptor is revisited during replay.</summary>
    private const int ReplayDescriptorAccess = 0;

    /// <summary>Requests missing-method fallback when the descriptor is revisited during replay.</summary>
    private const int ReplayDescriptorMissing = 1;

    /// <summary>Throws a direct security exception when the descriptor is revisited.</summary>
    private const int ReplayDescriptorSecurity = 2;

    /// <summary>Throws a wrapped security exception when the descriptor is revisited.</summary>
    private const int ReplayDescriptorWrappedSecurity = 3;

    /// <summary>Throws method access from the first replay conversion callback.</summary>
    private const int ReplayCallbackAccess = 4;

    /// <summary>Throws a noncritical failure when the descriptor is revisited.</summary>
    private const int ReplayDescriptorOther = 5;

    /// <summary>Throws a reflection-wrapped noncritical failure during replay.</summary>
    private const int ReplayDescriptorWrappedOther = 6;

    /// <summary>The initial acquisition and initial conversion descriptor requests.</summary>
    private const int ReplayInitialDescriptorRequests = 2;

    /// <summary>The descriptor request reached during deferred replay.</summary>
    private const int ReplayDescriptorRequests = 3;

    /// <summary>The initial conversion and successful replay count.</summary>
    private const int ReplayConversionCalls = 2;

    /// <summary>The initial conversion, failed replay and successful retry count.</summary>
    private const int ReplayConversionCallsWithRetry = 3;

    /// <summary>The value used to distinguish reflection widening from elevated unboxing.</summary>
    private const int ReplayProbeNumber = 7;

    /// <summary>The saved value-node line used for replay diagnostics.</summary>
    private const int ReplayValueLine = 41;

    /// <summary>The saved value-node column used for replay diagnostics.</summary>
    private const int ReplayValueColumn = 13;

    /// <summary>The later parser line used while resolving the forward name.</summary>
    private const int ReplayLaterLine = 88;

    /// <summary>The later parser column used while resolving the forward name.</summary>
    private const int ReplayLaterColumn = 5;

    /// <summary>Deferred conversion fallback shares its access state with later factories.</summary>
    /// <param name="mode">The replay failure or retry mode.</param>
    /// <param name="sticky">Whether the replay records access denial.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ReplayDescriptorAccess, true)]
    [Arguments(ReplayDescriptorMissing, false)]
    [Arguments(ReplayCallbackAccess, true)]
    public async Task DeferredPropertyConversionRetryControlsLaterFactory(int mode, bool sticky)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateReplayAccessSettings();
        var state = new ReplayConverterState(mode);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var input = StartStickyPropertyReplay(writer, schema, state);
            var expected = CompleteStickyForwardName(writer, schema);
            await AssertStickyReplayResult(writer, state, input, expected, mode);
            writer.Clear();
            await AssertStickyReplayFactory(writer, schema, sticky);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Critical replay security failures propagate without a retry or sticky denial.</summary>
    /// <param name="wrapped">Whether the security exception is wrapped in TargetInvocationException.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeferredPropertyConversionSecurityFailureIsNotRetried(bool wrapped)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateReplayAccessSettings();
        var state = new ReplayConverterState(wrapped ? ReplayDescriptorWrappedSecurity : ReplayDescriptorSecurity);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var input = StartStickyPropertyReplay(writer, schema, state);
            writer.SetLineInfo(ReplayLaterLine, ReplayLaterColumn);
            if (wrapped)
            {
                var exception = await Assert.That(() => CompleteStickyForwardName(writer, schema)).Throws<TargetInvocationException>();
                await Assert.That(exception).IsSameReferenceAs(state.ReplayFailure);
            }
            else
            {
                var exception = await Assert.That(() => CompleteStickyForwardName(writer, schema)).Throws<SecurityException>();
                await Assert.That(exception).IsSameReferenceAs(state.ReplayFailure);
            }

            await AssertFailedStickyReplay(state, input);
            writer.Clear();
            await AssertStickyReplayFactory(writer, schema, sticky: false);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A noncritical replay failure retains its identity and original value node coordinates.</summary>
    /// <param name="wrapped">Whether the failure is wrapped in a target invocation exception.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeferredPropertyConversionFailureUsesSavedLineInfo(bool wrapped)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateReplayAccessSettings();
        var state = new ReplayConverterState(wrapped ? ReplayDescriptorWrappedOther : ReplayDescriptorOther);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var input = StartStickyPropertyReplay(writer, schema, state);
            writer.SetLineInfo(ReplayLaterLine, ReplayLaterColumn);
            var exception = await Assert.That(() => CompleteStickyForwardName(writer, schema)).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsSameReferenceAs(state.ReplayFailure);
            await Assert.That(exception.LineNumber).IsEqualTo(ReplayValueLine);
            await Assert.That(exception.LinePosition).IsEqualTo(ReplayValueColumn);
            await AssertFailedStickyReplay(state, input);
            writer.Clear();
            await AssertStickyReplayFactory(writer, schema, sticky: false);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates assembly access for the factory and converter fixtures.</summary>
    /// <returns>The configured settings.</returns>
    private static async Task<XamlObjectWriterSettings> CreateReplayAccessSettings()
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var method = property!.PropertyType.GetMethod("AssemblyAccessTo", [typeof(Assembly)]);
        await Assert.That(method).IsNotNull();
        var permission = method!.Invoke(null, [typeof(ReplayConverterRoot).Assembly]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        return settings;
    }

    /// <summary>Writes the root and queues a property conversion depending on a forward name.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <returns>The original converter input.</returns>
    private static ReplayConverterInput StartStickyPropertyReplay(XamlObjectWriter writer, XamlSchemaContext schema, ReplayConverterState state)
    {
        var rootType = schema.GetXamlType(typeof(ReplayConverterRoot));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(state);
        writer.WriteEndMember();
        writer.WriteStartMember(new ReplayConverterMember(schema, state));
        var input = new ReplayConverterInput(state);
        writer.SetLineInfo(ReplayValueLine, ReplayValueColumn);
        writer.WriteValue(input);
        writer.WriteEndMember();
        return input;
    }

    /// <summary>Completes a named sibling and the root, allowing deferred replay.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <returns>The object registered under the forward name.</returns>
    private static object? CompleteStickyForwardName(XamlObjectWriter writer, XamlSchemaContext schema)
    {
        var rootType = schema.GetXamlType(typeof(ReplayConverterRoot));
        writer.WriteStartMember(rootType.GetMember(nameof(ReplayConverterRoot.Trigger)));
        writer.WriteStartObject(XamlLanguage.Object);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(RequestedName);
        writer.WriteEndMember();
        var expected = writer.RootNameScope.FindName(RequestedName);
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        return expected;
    }

    /// <summary>Checks replay identity, invocation counts and saved service contexts.</summary>
    /// <param name="writer">The completed writer.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="input">The original converter input.</param>
    /// <param name="expected">The object registered under the forward name.</param>
    /// <param name="mode">The replay retry mode.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertStickyReplayResult(XamlObjectWriter writer, ReplayConverterState state, ReplayConverterInput input, object? expected, int mode)
    {
        await Assert.That(state.DescriptorCalls).IsEqualTo(ReplayDescriptorRequests);
        await Assert.That(state.HandlerCalls).IsEqualTo(1);
        await Assert.That(state.HandlerInput).IsSameReferenceAs(input);
        await Assert.That(state.InitialInput).IsSameReferenceAs(input);
        await Assert.That(state.ReplayInput).IsSameReferenceAs(input);
        await Assert.That(state.InitialContext).IsNotNull();
        await Assert.That(state.HandlerContext).IsSameReferenceAs(state.InitialContext);
        await Assert.That(state.ReplayContext).IsNotNull();
        await Assert.That(state.ReplayContext).IsNotSameReferenceAs(state.InitialContext);
        await Assert.That(state.SetterCalls).IsEqualTo(1);
        await Assert.That(state.Resolved).IsSameReferenceAs(expected);
        await Assert.That(state.Result).IsNotNull();
        await Assert.That(state.AssignedValue).IsSameReferenceAs(state.Result);
        await Assert.That(writer.Result).IsTypeOf<ReplayConverterRoot>();
        await Assert.That(((ReplayConverterRoot)writer.Result!).State).IsSameReferenceAs(state);
        if (mode != ReplayCallbackAccess)
        {
            await Assert.That(state.ConvertCalls).IsEqualTo(ReplayConversionCalls);
            await Assert.That(state.ReplayConverter).IsSameReferenceAs(state.InitialConverter);
            return;
        }

        await Assert.That(state.ConvertCalls).IsEqualTo(ReplayConversionCallsWithRetry);
        await Assert.That(state.RetryContext).IsSameReferenceAs(state.ReplayContext);
        await Assert.That(state.ReplayConverter).IsNotSameReferenceAs(state.InitialConverter);
        await Assert.That(state.RetryConverter).IsSameReferenceAs(state.InitialConverter);
    }

    /// <summary>Checks failure observations before probing later factory dispatch.</summary>
    /// <param name="state">The per-test observations.</param>
    /// <param name="input">The original converter input.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFailedStickyReplay(ReplayConverterState state, ReplayConverterInput input)
    {
        await Assert.That(state.DescriptorCalls).IsEqualTo(ReplayDescriptorRequests);
        await Assert.That(state.HandlerCalls).IsEqualTo(1);
        await Assert.That(state.HandlerInput).IsSameReferenceAs(input);
        await Assert.That(state.InitialInput).IsSameReferenceAs(input);
        await Assert.That(state.ConvertCalls).IsEqualTo(1);
        await Assert.That(state.SetterCalls).IsEqualTo(0);
        await Assert.That(state.Result).IsNull();
    }

    /// <summary>Probes whether replay left the shared factory access-denied state set.</summary>
    /// <param name="writer">The writer after Clear.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="sticky">Whether elevated unboxing is expected.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertStickyReplayFactory(XamlObjectWriter writer, XamlSchemaContext schema, bool sticky)
    {
        var state = new XamlConstructionReentrancyParityTests.StickyFactoryState(accessFailure: true);
        writer.WriteStartObject(new ReplayFactoryType(schema));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(nameof(XamlConstructionReentrancyParityTests.StickyFactoryRoot.Widen));
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(ReplayProbeNumber);
        writer.WriteValue(state);
        writer.WriteEndMember();
        if (sticky)
        {
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
            await Assert.That(state.WidenCalls).IsEqualTo(0);
            return;
        }

        writer.WriteEndObject();
        await Assert.That(state.WidenCalls).IsEqualTo(1);
        await Assert.That(state.ReceivedNumber).IsEqualTo((long)ReplayProbeNumber);
        await Assert.That(writer.Result).IsSameReferenceAs(state.WidenResult);
    }

    /// <summary>Stores all observations for one deferred converter replay.</summary>
    public sealed class ReplayConverterState
    {
        /// <summary>Initializes a new instance of the <see cref="ReplayConverterState"/> class.</summary>
        /// <param name="mode">The replay failure mode.</param>
        public ReplayConverterState(int mode)
        {
            Mode = mode;
            ReplayFailure = mode switch
            {
                ReplayDescriptorMissing => new MissingMethodException("replay descriptor missing"),
                ReplayDescriptorSecurity => new SecurityException("replay descriptor security"),
                ReplayDescriptorWrappedSecurity => new TargetInvocationException(new SecurityException("replay wrapped security")),
                ReplayDescriptorOther => new InvalidOperationException("replay descriptor failure"),
                ReplayDescriptorWrappedOther => new TargetInvocationException(new InvalidOperationException("replay wrapped failure")),
                _ => new MethodAccessException("replay access"),
            };
        }

        /// <summary>Gets the selected replay behavior.</summary>
        public int Mode { get; }

        /// <summary>Gets the initial missing-method failure.</summary>
        public MissingMethodException InitialFailure { get; } = new("initial descriptor missing");

        /// <summary>Gets the failure raised during replay.</summary>
        public Exception ReplayFailure { get; }

        /// <summary>Gets or sets the descriptor creation count.</summary>
        public int DescriptorCalls { get; set; }

        /// <summary>Gets or sets the conversion callback count.</summary>
        public int ConvertCalls { get; set; }

        /// <summary>Gets or sets the initial converter handler count.</summary>
        public int HandlerCalls { get; set; }

        /// <summary>Gets or sets the deferred setter count.</summary>
        public int SetterCalls { get; set; }

        /// <summary>Gets or sets the input seen by the handler.</summary>
        public object? HandlerInput { get; set; }

        /// <summary>Gets or sets the initial conversion input.</summary>
        public object? InitialInput { get; set; }

        /// <summary>Gets or sets the replay conversion input.</summary>
        public object? ReplayInput { get; set; }

        /// <summary>Gets or sets the handler service context.</summary>
        public ITypeDescriptorContext? HandlerContext { get; set; }

        /// <summary>Gets or sets the initial conversion context.</summary>
        public ITypeDescriptorContext? InitialContext { get; set; }

        /// <summary>Gets or sets the replay conversion context.</summary>
        public ITypeDescriptorContext? ReplayContext { get; set; }

        /// <summary>Gets or sets the retry conversion context.</summary>
        public ITypeDescriptorContext? RetryContext { get; set; }

        /// <summary>Gets or sets the initial converter instance.</summary>
        public TypeConverter? InitialConverter { get; set; }

        /// <summary>Gets or sets the converter used on the first replay attempt.</summary>
        public TypeConverter? ReplayConverter { get; set; }

        /// <summary>Gets or sets the converter used on the replay retry.</summary>
        public TypeConverter? RetryConverter { get; set; }

        /// <summary>Gets or sets the resolved forward object.</summary>
        public object? Resolved { get; set; }

        /// <summary>Gets or sets the converted result.</summary>
        public ReplayConvertedValue? Result { get; set; }

        /// <summary>Gets or sets the value assigned to the root.</summary>
        public ReplayConvertedValue? AssignedValue { get; set; }
    }

    /// <summary>Carries per-test state through initial conversion and replay.</summary>
    public sealed class ReplayConverterInput
    {
        /// <summary>Initializes a new instance of the <see cref="ReplayConverterInput"/> class.</summary>
        /// <param name="state">The per-test observations.</param>
        public ReplayConverterInput(ReplayConverterState state) => State = state;

        /// <summary>Gets the per-test observations.</summary>
        public ReplayConverterState State { get; }
    }

    /// <summary>Contains the resolved forward reference.</summary>
    public sealed class ReplayConvertedValue
    {
        /// <summary>Gets or sets the resolved object.</summary>
        public object? Resolved { get; set; }
    }

    /// <summary>Provides the converted property, handler and forward-name sibling.</summary>
    [XamlSetTypeConverter(nameof(ReceiveReplayConverter))]
    public sealed class ReplayConverterRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ReplayConverterRoot"/> class.</summary>
        /// <param name="state">The per-test observations.</param>
        public ReplayConverterRoot(ReplayConverterState state) => State = state;

        /// <summary>Gets the per-test observations.</summary>
        public ReplayConverterState State { get; }

        /// <summary>Gets or sets the deferred converted value.</summary>
        public ReplayConvertedValue? Value
        {
            get => field;
            set
            {
                State.SetterCalls++;
                State.AssignedValue = value;
                field = value;
            }
        }

        /// <summary>Gets or sets the later named object.</summary>
        public object? Trigger { get; set; }

        /// <summary>Observes the initial converter handler invocation.</summary>
        /// <param name="target">The receiving root.</param>
        /// <param name="args">The converter event data.</param>
        public static void ReceiveReplayConverter(object target, XamlSetTypeConverterEventArgs args)
        {
            var state = ((ReplayConverterRoot)target).State;
            state.HandlerCalls++;
            state.HandlerInput = args.Value;
            state.HandlerContext = args.ServiceProvider;
        }
    }

    /// <summary>Converts an input token, requesting replay until the forward name resolves.</summary>
    public sealed class ReplayPropertyConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(ReplayConverterInput);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var input = (ReplayConverterInput)value;
            var state = input.State;
            var resolver = (IXamlNameResolver)context!.GetService(typeof(IXamlNameResolver))!;
            state.ConvertCalls++;
            if (state.ConvertCalls == 1)
            {
                state.InitialInput = input;
                state.InitialContext = context;
                state.InitialConverter = this;
                return resolver.GetFixupToken([RequestedName], false);
            }

            state.ReplayInput = input;
            if (state.ConvertCalls == ReplayConversionCalls)
            {
                state.ReplayContext = context;
                state.ReplayConverter = this;
                if (state.Mode == ReplayCallbackAccess)
                {
                    throw state.ReplayFailure;
                }
            }
            else
            {
                state.RetryContext = context;
                state.RetryConverter = this;
            }

            state.Resolved = resolver.Resolve(RequestedName);
            var result = new ReplayConvertedValue { Resolved = state.Resolved };
            state.Result = result;
            return result;
        }
    }

    /// <summary>Provides a stable custom descriptor on the reflected value property.</summary>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class ReplayConverterMember(XamlSchemaContext schema, ReplayConverterState state)
        : XamlMember(typeof(ReplayConverterRoot).GetProperty(nameof(ReplayConverterRoot.Value))!, schema)
    {
        /// <summary>The descriptor retained across the saved value context.</summary>
        private ReplayConverterDescriptor? _descriptor;

        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter() => _descriptor ??= new(Type, state);
    }

    /// <summary>Defers descriptor caching until the replay scenario.</summary>
    /// <param name="target">The converted target type.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class ReplayConverterDescriptor(XamlType target, ReplayConverterState state)
        : XamlValueConverter<TypeConverter>(typeof(ReplayPropertyConverter), target)
    {
        /// <inheritdoc/>
        protected override TypeConverter CreateInstance()
        {
            state.DescriptorCalls++;
            if (state.DescriptorCalls <= ReplayInitialDescriptorRequests)
            {
                throw state.InitialFailure;
            }

            if (state.Mode != ReplayCallbackAccess)
            {
                throw state.ReplayFailure;
            }

            return new ReplayPropertyConverter();
        }
    }

    /// <summary>Reports the factory owner as nonpublic to test shared access state.</summary>
    /// <param name="schema">The writer's schema context.</param>
    private sealed class ReplayFactoryType(XamlSchemaContext schema)
        : XamlType(typeof(XamlConstructionReentrancyParityTests.StickyFactoryRoot), schema)
    {
        /// <inheritdoc/>
        protected override bool LookupIsPublic() => false;
    }
}

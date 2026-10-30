// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Security;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks initialization converter fallback against pinned WPF source.</summary>
/// <remarks>
/// Source-derived from PartialTrustTolerantRuntime.CreateFromValue, ClrObjectRuntime,
/// and DynamicMethodRuntime.GetConverterInstance at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. These are not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Throws method access while constructing the descriptor's converter.</summary>
    private const int StickyConverterDescriptorAccess = 0;

    /// <summary>Throws missing method while constructing the descriptor's converter.</summary>
    private const int StickyConverterDescriptorMissing = 1;

    /// <summary>Throws security while constructing the descriptor's converter.</summary>
    private const int StickyConverterDescriptorSecurity = 2;

    /// <summary>Throws method access during the initial capability check.</summary>
    private const int StickyConverterCanAccess = 3;

    /// <summary>Throws method access during the initial conversion.</summary>
    private const int StickyConverterConvertAccess = 4;

    /// <summary>The number of conversion callbacks when the first call requests a retry.</summary>
    private const int StickyConverterRetryCalls = 2;

    /// <summary>Initialization retries converter failures and shares method-access state with factories.</summary>
    /// <param name="behavior">The initial descriptor or converter failure.</param>
    /// <param name="sticky">Whether the failure records access denial.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(StickyConverterDescriptorAccess, true)]
    [Arguments(StickyConverterDescriptorMissing, false)]
    [Arguments(StickyConverterCanAccess, true)]
    [Arguments(StickyConverterConvertAccess, true)]
    public async Task InitializationConverterRetryControlsLaterFactory(int behavior, bool sticky)
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var state = new StickyConverterState(behavior);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var token = StartStickyConverterInitialization(writer, schema, state);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await AssertStickyConverterResult(writer, state, token);
            await Assert.That(state.DescriptorCalls).IsEqualTo(1);
            await Assert.That(state.TransparentCanCalls).IsEqualTo(behavior >= StickyConverterCanAccess ? 1 : 0);
            await Assert.That(state.ConvertCalls).IsEqualTo(behavior == StickyConverterConvertAccess ? StickyConverterRetryCalls : 1);
            if (behavior == StickyConverterConvertAccess)
            {
                await Assert.That(state.FirstContext).IsNotNull();
                await Assert.That(state.RetryContext).IsSameReferenceAs(state.FirstContext);
            }

            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast: sticky);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A direct security exception from initialization conversion is not retried or made sticky.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationConverterSecurityFailureDoesNotSeedAccessDenial()
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var state = new StickyConverterState(StickyConverterDescriptorSecurity);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            _ = StartStickyConverterInitialization(writer, schema, state);
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<SecurityException>();
            await Assert.That(exception).IsSameReferenceAs(state.Failure);
            await Assert.That(state.DescriptorCalls).IsEqualTo(1);
            await Assert.That(state.TransparentCanCalls).IsEqualTo(0);
            await Assert.That(state.ConvertCalls).IsEqualTo(0);
            await Assert.That(state.Result).IsNull();
            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast: false);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Elevated converter instances are shared by type within one writer, but not a fresh writer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedConverterCacheSurvivesClearAndIsWriterLocal()
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var first = await CompleteStickyConverterInitialization(writer, schema);
            writer.Clear();
            var second = await CompleteStickyConverterInitialization(writer, schema);
            await Assert.That(first.ConverterUsed).IsNotNull();
            await Assert.That(second.ConverterUsed).IsSameReferenceAs(first.ConverterUsed);
            writer.Clear();
            using var freshWriter = new XamlObjectWriter(schema, settings);
            try
            {
                var fresh = await CompleteStickyConverterInitialization(freshWriter, schema);
                await Assert.That(fresh.ConverterUsed).IsNotNull();
                await Assert.That(fresh.ConverterUsed).IsNotSameReferenceAs(first.ConverterUsed);
            }
            finally
            {
                freshWriter.Clear();
            }
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Completes one initialization using a new failing descriptor.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <returns>The per-call converter observations.</returns>
    private static async Task<StickyConverterState> CompleteStickyConverterInitialization(XamlObjectWriter writer, XamlSchemaContext schema)
    {
        var state = new StickyConverterState(StickyConverterDescriptorAccess);
        var token = StartStickyConverterInitialization(writer, schema, state);
        writer.WriteEndMember();
        writer.WriteEndObject();
        await AssertStickyConverterResult(writer, state, token);
        await Assert.That(state.DescriptorCalls).IsEqualTo(1);
        await Assert.That(state.ConvertCalls).IsEqualTo(1);
        return state;
    }

    /// <summary>Writes the initialization directive and its original token.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-call converter observations.</param>
    /// <returns>The token supplied to conversion.</returns>
    private static StickyConverterToken StartStickyConverterInitialization(XamlObjectWriter writer, XamlSchemaContext schema, StickyConverterState state)
    {
        var token = new StickyConverterToken(state);
        writer.WriteStartObject(new StickyConverterType(schema, state));
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(token);
        return token;
    }

    /// <summary>Verifies successful conversion and original object identity.</summary>
    /// <param name="writer">The writer containing the result.</param>
    /// <param name="state">The per-call converter observations.</param>
    /// <param name="token">The original input token.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertStickyConverterResult(XamlObjectWriter writer, StickyConverterState state, StickyConverterToken token)
    {
        await Assert.That(state.Input).IsSameReferenceAs(token);
        await Assert.That(state.Result).IsNotNull();
        await Assert.That(writer.Result).IsSameReferenceAs(state.Result);
        await Assert.That(state.Result!.State).IsSameReferenceAs(state);
    }

    /// <summary>Holds observations and the selected failure for one conversion.</summary>
    public sealed class StickyConverterState
    {
        /// <summary>Initializes a new instance of the <see cref="StickyConverterState"/> class.</summary>
        /// <param name="behavior">The failure to raise on the transparent path.</param>
        public StickyConverterState(int behavior)
        {
            Behavior = behavior;
            Failure = behavior switch
            {
                StickyConverterDescriptorMissing => new MissingMethodException("converter descriptor missing"),
                StickyConverterDescriptorSecurity => new SecurityException("converter descriptor security"),
                _ => new MethodAccessException("converter access"),
            };
        }

        /// <summary>Gets the selected transparent-path behavior.</summary>
        public int Behavior { get; }

        /// <summary>Gets the exact failure raised by the initial attempt.</summary>
        public Exception Failure { get; }

        /// <summary>Gets or sets the descriptor creation count.</summary>
        public int DescriptorCalls { get; set; }

        /// <summary>Gets or sets the transparent capability-check count.</summary>
        public int TransparentCanCalls { get; set; }

        /// <summary>Gets or sets the total conversion callback count.</summary>
        public int ConvertCalls { get; set; }

        /// <summary>Gets or sets the first conversion service context.</summary>
        public ITypeDescriptorContext? FirstContext { get; set; }

        /// <summary>Gets or sets the retry conversion service context.</summary>
        public ITypeDescriptorContext? RetryContext { get; set; }

        /// <summary>Gets or sets the original converted input.</summary>
        public object? Input { get; set; }

        /// <summary>Gets or sets the converter instance that completed conversion.</summary>
        public TypeConverter? ConverterUsed { get; set; }

        /// <summary>Gets or sets the successfully converted root.</summary>
        public StickyConvertedRoot? Result { get; set; }
    }

    /// <summary>Provides a per-test input carrying converter observations.</summary>
    public sealed class StickyConverterToken
    {
        /// <summary>Initializes a new instance of the <see cref="StickyConverterToken"/> class.</summary>
        /// <param name="state">The conversion observations.</param>
        public StickyConverterToken(StickyConverterState state) => State = state;

        /// <summary>Gets the conversion observations.</summary>
        public StickyConverterState State { get; }
    }

    /// <summary>Provides the result constructed by a successful converter.</summary>
    public sealed class StickyConvertedRoot
    {
        /// <summary>Initializes a new instance of the <see cref="StickyConvertedRoot"/> class.</summary>
        /// <param name="state">The conversion observations.</param>
        public StickyConvertedRoot(StickyConverterState state) => State = state;

        /// <summary>Gets the conversion observations.</summary>
        public StickyConverterState State { get; }
    }

    /// <summary>Converts a per-test token and can fail one transparent callback.</summary>
    public sealed class StickyOperationConverter : TypeConverter
    {
        /// <summary>The observations available to the custom transparent converter.</summary>
        private readonly StickyConverterState? _transparentState;

        /// <summary>Initializes a new instance of the <see cref="StickyOperationConverter"/> class.</summary>
        public StickyOperationConverter()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="StickyOperationConverter"/> class.</summary>
        /// <param name="state">The transparent callback observations.</param>
        private StickyOperationConverter(StickyConverterState state) => _transparentState = state;

        /// <summary>Creates the stateful converter used by the transparent descriptor.</summary>
        /// <param name="state">The per-call observations.</param>
        /// <returns>The stateful converter.</returns>
        public static StickyOperationConverter CreateTransparent(StickyConverterState state) => new(state);

        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            if (_transparentState is not null)
            {
                _transparentState.TransparentCanCalls++;
                if (_transparentState.Behavior == StickyConverterCanAccess)
                {
                    throw _transparentState.Failure;
                }
            }

            return sourceType == typeof(StickyConverterToken);
        }

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var token = (StickyConverterToken)value;
            var state = token.State;
            state.ConvertCalls++;
            state.Input = token;
            if (state.ConvertCalls == 1)
            {
                state.FirstContext = context;
            }
            else
            {
                state.RetryContext = context;
            }

            if (state.Behavior == StickyConverterConvertAccess && state.ConvertCalls == 1)
            {
                throw state.Failure;
            }

            var result = new StickyConvertedRoot(state);
            state.ConverterUsed = this;
            state.Result = result;
            return result;
        }
    }

    /// <summary>Provides a custom converter descriptor on an ordinary result type.</summary>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-call converter observations.</param>
    private sealed class StickyConverterType(XamlSchemaContext schema, StickyConverterState state)
        : XamlType(typeof(StickyConvertedRoot), schema)
    {
        /// <summary>The descriptor allocated for this custom type.</summary>
        private StickyConverterDescriptor? _descriptor;

        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter() => _descriptor ??= new(this, state);
    }

    /// <summary>Provides or rejects the converter for a transparent attempt.</summary>
    /// <param name="target">The target schema type.</param>
    /// <param name="state">The per-call converter observations.</param>
    private sealed class StickyConverterDescriptor(XamlType target, StickyConverterState state)
        : XamlValueConverter<TypeConverter>(typeof(StickyOperationConverter), target)
    {
        /// <inheritdoc/>
        protected override TypeConverter CreateInstance()
        {
            state.DescriptorCalls++;
            if (state.Behavior < StickyConverterCanAccess)
            {
                throw state.Failure;
            }

            return StickyOperationConverter.CreateTransparent(state);
        }
    }
}

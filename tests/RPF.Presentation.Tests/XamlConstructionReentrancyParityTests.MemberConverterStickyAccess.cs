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

/// <summary>Checks member converter acquisition and conversion against pinned WPF source.</summary>
/// <remarks>
/// Source-derived from XamlObjectWriter.Logic_CreatePropertyValueFromValue and
/// PartialTrustTolerantRuntime at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. These are not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Throws a missing-method failure on initial converter acquisition.</summary>
    private const int MemberConverterMissing = 0;

    /// <summary>Throws a method-access failure on initial converter acquisition.</summary>
    private const int MemberConverterAccess = 1;

    /// <summary>Throws a direct security failure on initial converter acquisition.</summary>
    private const int MemberConverterSecurity = 2;

    /// <summary>Creates the transparent converter without an acquisition failure.</summary>
    private const int MemberConverterNoFailure = 3;

    /// <summary>Throws missing method, then direct security during conversion acquisition.</summary>
    private const int MemberConverterLaterSecurity = 4;

    /// <summary>Throws missing method, then wrapped security during conversion acquisition.</summary>
    private const int MemberConverterLaterWrappedSecurity = 5;

    /// <summary>The count for an initial descriptor request and its later conversion request.</summary>
    private const int MemberConverterDescriptorAttempts = 2;

    /// <summary>A handled assignment acquires a converter and skips conversion and assignment.</summary>
    /// <param name="mode">The initial descriptor failure.</param>
    /// <param name="sticky">Whether the failure records access denial.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(MemberConverterMissing, false)]
    [Arguments(MemberConverterAccess, true)]
    [Arguments(MemberConverterSecurity, true)]
    public async Task HandledMemberConverterAcquisitionControlsSharedState(int mode, bool sticky)
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var state = new MemberConverterState(mode, handled: true, failConvert: false);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var token = StartMemberConverter(writer, schema, state);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await AssertHandledMemberConverter(writer, state, token);
            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast: sticky);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A declined handler causes a separate descriptor request after missing-method fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MemberConverterRequeriesDescriptorAfterMissingAcquisition()
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var state = new MemberConverterState(MemberConverterMissing, handled: false, failConvert: false);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var token = StartMemberConverter(writer, schema, state);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await AssertConvertedMember(writer, state, token);
            await Assert.That(state.DescriptorCalls).IsEqualTo(MemberConverterDescriptorAttempts);
            await Assert.That(state.Conversion.ConvertCalls).IsEqualTo(1);
            await Assert.That(state.HandlerConverter).IsNotSameReferenceAs(state.Conversion.ConverterUsed);
            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast: false);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A ConvertFrom access failure retries conversion without invoking the handler again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MemberConverterConversionRetryDoesNotRepeatHandler()
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var state = new MemberConverterState(MemberConverterNoFailure, handled: false, failConvert: true);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var token = StartMemberConverter(writer, schema, state);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await AssertConvertedMember(writer, state, token);
            await Assert.That(state.DescriptorCalls).IsEqualTo(1);
            await Assert.That(state.Conversion.ConvertCalls).IsEqualTo(StickyConverterRetryCalls);
            await Assert.That(state.Conversion.FirstContext).IsNotNull();
            await Assert.That(state.HandlerContext).IsSameReferenceAs(state.Conversion.FirstContext);
            await Assert.That(state.Conversion.RetryContext).IsSameReferenceAs(state.Conversion.FirstContext);
            await Assert.That(state.HandlerConverter).IsNotSameReferenceAs(state.Conversion.ConverterUsed);
            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast: true);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A direct or wrapped security error in the later stage is not retried.</summary>
    /// <param name="wrapped">Whether the later security error is wrapped in a target invocation exception.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MemberConverterLaterSecurityFailureIsNotRetried(bool wrapped)
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var mode = wrapped ? MemberConverterLaterWrappedSecurity : MemberConverterLaterSecurity;
        var state = new MemberConverterState(mode, handled: false, failConvert: false);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            _ = StartMemberConverter(writer, schema, state);
            if (wrapped)
            {
                var exception = await Assert.That(() => writer.WriteEndMember()).Throws<TargetInvocationException>();
                await Assert.That(exception).IsSameReferenceAs(state.LaterFailure);
            }
            else
            {
                var exception = await Assert.That(() => writer.WriteEndMember()).Throws<SecurityException>();
                await Assert.That(exception).IsSameReferenceAs(state.LaterFailure);
            }

            await Assert.That(state.DescriptorCalls).IsEqualTo(MemberConverterDescriptorAttempts);
            await Assert.That(state.HandlerCalls).IsEqualTo(1);
            await Assert.That(state.Conversion.ConvertCalls).IsEqualTo(0);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast: false);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A converter handler exception propagates without a conversion or retry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MemberConverterHandlerFailurePropagatesDirectly()
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var state = new MemberConverterState(MemberConverterMissing, handled: false, failConvert: false) { ThrowFromHandler = true };
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            _ = StartMemberConverter(writer, schema, state);
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<InvalidOperationException>();
            await Assert.That(exception).IsSameReferenceAs(state.HandlerFailure);
            await Assert.That(state.DescriptorCalls).IsEqualTo(1);
            await Assert.That(state.HandlerCalls).IsEqualTo(1);
            await Assert.That(state.Conversion.ConvertCalls).IsEqualTo(0);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast: false);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Private converter construction requires a matching private-type grant.</summary>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="authorized">Whether the converter constructor should run.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(StickyConstructorNoGrant, false)]
    [Arguments(StickyConstructorAssemblyGrant, false)]
    [Arguments(StickyConstructorPrivateGrant, true)]
    [Arguments(StickyConstructorUnrelatedGrant, false)]
    [Arguments(StickyWrongPrivateTypeGrant, false)]
    public async Task MemberConverterPrivateConstructorHonorsAccessGrant(int grant, bool authorized)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreatePrivateMemberConverterGrant(grant);
        var state = new MemberConverterState(MemberConverterMissing, handled: true, failConvert: false);
        using var scope = PrivateMemberConverterScope.Activate(state);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var token = StartPrivateMemberConverter(writer, schema, state);
            if (authorized)
            {
                writer.WriteEndMember();
                writer.WriteEndObject();
                await Assert.That(state.DescriptorCalls).IsEqualTo(1);
                await Assert.That(state.PrivateConverterConstructorCalls).IsEqualTo(1);
                await Assert.That(state.HandlerCalls).IsEqualTo(1);
                await Assert.That(state.HandlerConverter).IsTypeOf<PrivateMemberConverter>();
                await Assert.That(state.HandlerValue).IsSameReferenceAs(token);
                await Assert.That(state.PrivateConverterConversionCalls).IsEqualTo(0);
                await Assert.That(state.SetterCalls).IsEqualTo(0);
                await Assert.That(writer.Result).IsSameReferenceAs(state.HandlerTarget);
                return;
            }

            await AssertPrivateMemberConverterDenied(writer, state, grant);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Checks the direct acquisition failure and verifies no constructor body ran.</summary>
    /// <param name="writer">The writer with the member value pending.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertPrivateMemberConverterDenied(XamlObjectWriter writer, MemberConverterState state, int grant)
    {
        if (grant == StickyConstructorNoGrant)
        {
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<MissingMethodException>();
            await Assert.That(exception).IsSameReferenceAs(state.FirstFailure);
        }
        else
        {
            await Assert.That(() => writer.WriteEndMember()).Throws<MethodAccessException>();
        }

        await Assert.That(state.DescriptorCalls).IsEqualTo(1);
        await Assert.That(state.PrivateConverterConstructorCalls).IsEqualTo(0);
        await Assert.That(state.HandlerCalls).IsEqualTo(0);
        await Assert.That(state.PrivateConverterConversionCalls).IsEqualTo(0);
        await Assert.That(state.SetterCalls).IsEqualTo(0);
    }

    /// <summary>Creates an access grant for the private converter constructor.</summary>
    /// <param name="grant">The requested access grant.</param>
    /// <returns>The configured settings.</returns>
    private static async Task<XamlObjectWriterSettings> CreatePrivateMemberConverterGrant(int grant)
    {
        var settings = new XamlObjectWriterSettings();
        if (grant == StickyConstructorNoGrant)
        {
            return settings;
        }

        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var privateGrant = grant is StickyConstructorPrivateGrant or StickyWrongPrivateTypeGrant;
        var method = property!.PropertyType.GetMethod(privateGrant ? "PrivateAccessTo" : "AssemblyAccessTo", [privateGrant ? typeof(Type) : typeof(Assembly)]);
        await Assert.That(method).IsNotNull();
        object target = grant switch
        {
            StickyConstructorPrivateGrant => typeof(PrivateMemberConverter),
            StickyWrongPrivateTypeGrant => typeof(MemberConverterRoot),
            StickyConstructorUnrelatedGrant => typeof(string).Assembly,
            _ => typeof(PrivateMemberConverter).Assembly,
        };
        var permission = method!.Invoke(null, [target]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        return settings;
    }

    /// <summary>Starts a member conversion using the private-constructor descriptor.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <returns>The input token.</returns>
    private static StickyConverterToken StartPrivateMemberConverter(XamlObjectWriter writer, XamlSchemaContext schema, MemberConverterState state)
    {
        var type = new MemberConverterRootType(schema, state);
        StartStickyConstructor(writer, type, [state]);
        var token = new StickyConverterToken(state.Conversion);
        writer.WriteStartMember(new PrivateMemberConverterProperty(schema, state));
        writer.WriteValue(token);
        return token;
    }

    /// <summary>Starts a root and supplies a nonassignable converter token to its value member.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <returns>The input token.</returns>
    private static StickyConverterToken StartMemberConverter(XamlObjectWriter writer, XamlSchemaContext schema, MemberConverterState state)
    {
        var type = new MemberConverterRootType(schema, state);
        StartStickyConstructor(writer, type, [state]);
        var member = new MemberConverterProperty(schema, state);
        var token = new StickyConverterToken(state.Conversion);
        writer.WriteStartMember(member);
        writer.WriteValue(token);
        return token;
    }

    /// <summary>Checks handler-only completion and input identity.</summary>
    /// <param name="writer">The completed writer.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="token">The original input token.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertHandledMemberConverter(XamlObjectWriter writer, MemberConverterState state, StickyConverterToken token)
    {
        await Assert.That(state.DescriptorCalls).IsEqualTo(1);
        await Assert.That(state.HandlerCalls).IsEqualTo(1);
        await Assert.That(state.HandlerValue).IsSameReferenceAs(token);
        await Assert.That(state.HandlerConverter).IsTypeOf<StickyOperationConverter>();
        await Assert.That(state.HandlerContext).IsNotNull();
        await Assert.That(state.Conversion.ConvertCalls).IsEqualTo(0);
        await Assert.That(state.SetterCalls).IsEqualTo(0);
        await Assert.That(writer.Result).IsTypeOf<MemberConverterRoot>();
        await Assert.That(writer.Result).IsSameReferenceAs(state.HandlerTarget);
    }

    /// <summary>Checks conversion, assignment and original input identity.</summary>
    /// <param name="writer">The completed writer.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="token">The original input token.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertConvertedMember(XamlObjectWriter writer, MemberConverterState state, StickyConverterToken token)
    {
        await Assert.That(state.HandlerCalls).IsEqualTo(1);
        await Assert.That(state.HandlerValue).IsSameReferenceAs(token);
        await Assert.That(state.HandlerConverter).IsNotNull();
        await Assert.That(state.Conversion.Input).IsSameReferenceAs(token);
        await Assert.That(state.Conversion.Result).IsNotNull();
        await Assert.That(state.SetterCalls).IsEqualTo(1);
        await Assert.That(writer.Result).IsTypeOf<MemberConverterRoot>();
        await Assert.That(writer.Result).IsSameReferenceAs(state.HandlerTarget);
        await Assert.That(((MemberConverterRoot)writer.Result!).Value).IsSameReferenceAs(state.Conversion.Result);
    }

    /// <summary>Stores handler, descriptor and converter observations for one assignment.</summary>
    public sealed class MemberConverterState
    {
        /// <summary>Initializes a new instance of the <see cref="MemberConverterState"/> class.</summary>
        /// <param name="mode">The descriptor behavior.</param>
        /// <param name="handled">Whether the handler consumes the value.</param>
        /// <param name="failConvert">Whether the first conversion callback fails with method access.</param>
        public MemberConverterState(int mode, bool handled, bool failConvert)
        {
            Mode = mode;
            Handled = handled;
            Conversion = new(failConvert ? StickyConverterConvertAccess : MemberConverterNoFailure + MemberConverterDescriptorAttempts);
            FirstFailure = mode switch
            {
                MemberConverterAccess => new MethodAccessException("member converter access"),
                MemberConverterSecurity => new SecurityException("member converter security"),
                _ => new MissingMethodException("member converter missing"),
            };
            LaterFailure = mode == MemberConverterLaterWrappedSecurity
                ? new TargetInvocationException(new SecurityException("later converter security"))
                : new SecurityException("later converter security");
        }

        /// <summary>Gets the descriptor behavior.</summary>
        public int Mode { get; }

        /// <summary>Gets whether the handler consumes the value.</summary>
        public bool Handled { get; }

        /// <summary>Gets the original converter observations.</summary>
        public StickyConverterState Conversion { get; }

        /// <summary>Gets the first descriptor failure.</summary>
        public Exception FirstFailure { get; }

        /// <summary>Gets the optional later descriptor failure.</summary>
        public Exception LaterFailure { get; }

        /// <summary>Gets the exception used when the handler is configured to fail.</summary>
        public InvalidOperationException HandlerFailure { get; } = new("member converter handler");

        /// <summary>Gets or sets whether the handler throws.</summary>
        public bool ThrowFromHandler { get; set; }

        /// <summary>Gets or sets the descriptor creation count.</summary>
        public int DescriptorCalls { get; set; }

        /// <summary>Gets or sets the private converter constructor entry count.</summary>
        public int PrivateConverterConstructorCalls { get; set; }

        /// <summary>Gets or sets the private converter conversion entry count.</summary>
        public int PrivateConverterConversionCalls { get; set; }

        /// <summary>Gets or sets the handler callback count.</summary>
        public int HandlerCalls { get; set; }

        /// <summary>Gets or sets the setter callback count.</summary>
        public int SetterCalls { get; set; }

        /// <summary>Gets or sets the handler's root target.</summary>
        public object? HandlerTarget { get; set; }

        /// <summary>Gets or sets the handler's original value.</summary>
        public object? HandlerValue { get; set; }

        /// <summary>Gets or sets the converter supplied to the handler.</summary>
        public TypeConverter? HandlerConverter { get; set; }

        /// <summary>Gets or sets the handler's service context.</summary>
        public ITypeDescriptorContext? HandlerContext { get; set; }
    }

    /// <summary>Provides a visible converter with a private parameterless constructor.</summary>
    public sealed class PrivateMemberConverter : TypeConverter
    {
        /// <summary>Initializes a new instance of the <see cref="PrivateMemberConverter"/> class.</summary>
        private PrivateMemberConverter() => PrivateMemberConverterScope.RecordConstructor();

        /// <summary>Preserves the private constructor for reflection.</summary>
        /// <returns>A converter instance.</returns>
        public static PrivateMemberConverter Preserve() => new();

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            PrivateMemberConverterScope.RecordConversion();
            return base.ConvertFrom(context, culture, value);
        }
    }

    /// <summary>Provides a typed member for conversion tests.</summary>
    public sealed class MemberConverterRoot
    {
        /// <summary>Initializes a new instance of the <see cref="MemberConverterRoot"/> class.</summary>
        /// <param name="state">The per-test observations.</param>
        public MemberConverterRoot(MemberConverterState state) => State = state;

        /// <summary>Gets the per-test observations.</summary>
        public MemberConverterState State { get; }

        /// <summary>Gets or sets the converted value.</summary>
        public StickyConvertedRoot? Value
        {
            get => field;
            set
            {
                State.SetterCalls++;
                field = value;
            }
        }
    }

    /// <summary>Isolates private converter constructor observations per async test flow.</summary>
    private sealed class PrivateMemberConverterScope : IDisposable
    {
        /// <summary>The active scope for the current execution context.</summary>
        private static readonly AsyncLocal<PrivateMemberConverterScope?> Active = new();

        /// <summary>The preceding scope restored on disposal.</summary>
        private readonly PrivateMemberConverterScope? _previous;

        /// <summary>The per-test observations.</summary>
        private readonly MemberConverterState _state;

        /// <summary>Initializes a new instance of the <see cref="PrivateMemberConverterScope"/> class.</summary>
        /// <param name="state">The per-test observations.</param>
        private PrivateMemberConverterScope(MemberConverterState state)
        {
            _previous = Active.Value;
            _state = state;
        }

        /// <summary>Activates a scope in the caller's execution context.</summary>
        /// <param name="state">The per-test observations.</param>
        /// <returns>The scope that restores the previous value.</returns>
        public static PrivateMemberConverterScope Activate(MemberConverterState state)
        {
            PrivateMemberConverterScope scope = new(state);
            Active.Value = scope;
            return scope;
        }

        /// <summary>Records an entered private converter constructor.</summary>
        public static void RecordConstructor() => Record(static state => state.PrivateConverterConstructorCalls++);

        /// <summary>Records an entered private converter callback.</summary>
        public static void RecordConversion() => Record(static state => state.PrivateConverterConversionCalls++);

        /// <inheritdoc/>
        public void Dispose() => Active.Value = _previous;

        /// <summary>Applies a counter update to the active test scope.</summary>
        /// <param name="record">The observation to record.</param>
        private static void Record(Action<MemberConverterState> record)
        {
            var scope = Active.Value;
            if (scope is null)
            {
                return;
            }

            record(scope._state);
        }
    }

    /// <summary>Supplies the failing descriptor for a private converter constructor.</summary>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class PrivateMemberConverterProperty(XamlSchemaContext schema, MemberConverterState state)
        : XamlMember(typeof(MemberConverterRoot).GetProperty(nameof(MemberConverterRoot.Value))!, schema)
    {
        /// <summary>The per-member converter descriptor.</summary>
        private PrivateMemberConverterDescriptor? _descriptor;

        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter() => _descriptor ??= new(Type, state);
    }

    /// <summary>Forces acquisition to retry using the private-constructor converter type.</summary>
    /// <param name="target">The converted target type.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class PrivateMemberConverterDescriptor(XamlType target, MemberConverterState state)
        : XamlValueConverter<TypeConverter>(typeof(PrivateMemberConverter), target)
    {
        /// <inheritdoc/>
        protected override TypeConverter CreateInstance()
        {
            state.DescriptorCalls++;
            throw state.FirstFailure;
        }
    }

    /// <summary>Provides a per-test type-converter handler for the root.</summary>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class MemberConverterRootType(XamlSchemaContext schema, MemberConverterState state)
        : XamlType(typeof(MemberConverterRoot), schema)
    {
        /// <inheritdoc/>
        protected override EventHandler<XamlSetTypeConverterEventArgs> LookupSetTypeConverterHandler() => Receive;

        /// <summary>Records handler inputs and optionally consumes the value or throws.</summary>
        /// <param name="sender">The receiving root.</param>
        /// <param name="args">The converter assignment event data.</param>
        private void Receive(object? sender, XamlSetTypeConverterEventArgs args)
        {
            state.HandlerCalls++;
            state.HandlerTarget = sender;
            state.HandlerValue = args.Value;
            state.HandlerConverter = args.TypeConverter;
            state.HandlerContext = args.ServiceProvider;
            if (state.ThrowFromHandler)
            {
                throw state.HandlerFailure;
            }

            args.Handled = state.Handled;
        }
    }

    /// <summary>Provides a sequenced converter descriptor for the reflected value property.</summary>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class MemberConverterProperty(XamlSchemaContext schema, MemberConverterState state)
        : XamlMember(typeof(MemberConverterRoot).GetProperty(nameof(MemberConverterRoot.Value))!, schema)
    {
        /// <summary>The per-member converter descriptor.</summary>
        private MemberConverterDescriptor? _descriptor;

        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter() => _descriptor ??= new(Type, state);
    }

    /// <summary>Fails selected descriptor attempts before returning a transparent converter.</summary>
    /// <param name="target">The member's converted target type.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class MemberConverterDescriptor(XamlType target, MemberConverterState state)
        : XamlValueConverter<TypeConverter>(typeof(StickyOperationConverter), target)
    {
        /// <inheritdoc/>
        protected override TypeConverter CreateInstance()
        {
            state.DescriptorCalls++;
            if (state.DescriptorCalls == 1 && state.Mode != MemberConverterNoFailure)
            {
                throw state.FirstFailure;
            }

            if (state.DescriptorCalls == MemberConverterDescriptorAttempts &&
                state.Mode is MemberConverterLaterSecurity or MemberConverterLaterWrappedSecurity)
            {
                throw state.LaterFailure;
            }

            return StickyOperationConverter.CreateTransparent(state.Conversion);
        }
    }
}

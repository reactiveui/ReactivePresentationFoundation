// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks elevated access to internal converter types against pinned WPF source.</summary>
/// <remarks>
/// The converter dispatch and cache expectations derive from PartialTrustTolerantRuntime and
/// DynamicMethodRuntime at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// Access-grant outcomes exercise the bounded supported access model, not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Selects a public converter constructor.</summary>
    private const int HiddenPublicConstructor = 0;

    /// <summary>Selects an internal converter constructor.</summary>
    private const int HiddenAssemblyConstructor = 1;

    /// <summary>Selects a private converter constructor.</summary>
    private const int HiddenPrivateConstructor = 2;

    /// <summary>Selects the converter assembly grant.</summary>
    private const int HiddenAssemblyGrant = 0;

    /// <summary>Selects an unrelated assembly grant.</summary>
    private const int HiddenOtherAssemblyGrant = 1;

    /// <summary>Selects an exact private type grant.</summary>
    private const int HiddenExactGrant = 2;

    /// <summary>Selects a different type in the same assembly as private grant.</summary>
    private const int HiddenWrongTypeGrant = 3;

    /// <summary>Isolates constructor entry observations between concurrent tests.</summary>
    private static readonly AsyncLocal<HiddenConverterState?> HiddenConstructorState = new();

    /// <summary>Internal converter access requires both owner and constructor authorization.</summary>
    /// <param name="constructor">The selected constructor accessibility.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether construction is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HiddenPublicConstructor, HiddenAssemblyGrant, true)]
    [Arguments(HiddenPublicConstructor, HiddenOtherAssemblyGrant, false)]
    [Arguments(HiddenPublicConstructor, HiddenExactGrant, true)]
    [Arguments(HiddenPublicConstructor, HiddenWrongTypeGrant, true)]
    [Arguments(HiddenAssemblyConstructor, HiddenAssemblyGrant, true)]
    [Arguments(HiddenAssemblyConstructor, HiddenOtherAssemblyGrant, false)]
    [Arguments(HiddenAssemblyConstructor, HiddenExactGrant, true)]
    [Arguments(HiddenAssemblyConstructor, HiddenWrongTypeGrant, true)]
    [Arguments(HiddenPrivateConstructor, HiddenAssemblyGrant, false)]
    [Arguments(HiddenPrivateConstructor, HiddenOtherAssemblyGrant, false)]
    [Arguments(HiddenPrivateConstructor, HiddenExactGrant, true)]
    [Arguments(HiddenPrivateConstructor, HiddenWrongTypeGrant, false)]
    public async Task HiddenConverterConstructorHonorsGrant(int constructor, int grant, bool allowed)
    {
        var converterType = GetHiddenConverterType(constructor);
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(converterType, grant);
        using var writer = new XamlObjectWriter(schema, settings);
        var state = new HiddenConverterState();
        using var scope = new HiddenConverterScope(state);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            var token = StartHiddenConverter(writer, schema, converterType, state);
            if (allowed)
            {
                writer.WriteEndMember();
                writer.WriteEndObject();
                await AssertHiddenConverterResult(writer, state, token);
                await Assert.That(state.ConstructorCalls).IsEqualTo(1);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.ConstructorCalls).IsEqualTo(0);
            await Assert.That(state.ConvertCalls).IsEqualTo(0);
            await Assert.That(state.Converter).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Elevated hidden converters are cached across Clear and isolated per writer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenConverterCacheSurvivesClearAndIsWriterLocal()
    {
        var converterType = typeof(XamlConstructionReentrancyParityInternalPublicConverter);
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(converterType, HiddenAssemblyGrant);
        using var writer = new XamlObjectWriter(schema, settings);
        var first = new HiddenConverterState();
        using var firstScope = new HiddenConverterScope(first);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            var firstToken = StartHiddenConverter(writer, schema, converterType, first);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await AssertHiddenConverterResult(writer, first, firstToken);
            await Assert.That(first.ConstructorCalls).IsEqualTo(1);
            writer.Clear();

            var second = new HiddenConverterState();
            using (new HiddenConverterScope(second))
            {
                var secondToken = StartHiddenConverter(writer, schema, converterType, second);
                writer.WriteEndMember();
                writer.WriteEndObject();
                await AssertHiddenConverterResult(writer, second, secondToken);
                await Assert.That(second.ConstructorCalls).IsEqualTo(0);
                await Assert.That(second.Converter).IsSameReferenceAs(first.Converter);
            }

            using var freshWriter = new XamlObjectWriter(schema, settings);
            var fresh = new HiddenConverterState();
            using var freshScope = new HiddenConverterScope(fresh);
            await SeedHiddenConverterAccess(freshWriter, schema);
            var freshToken = StartHiddenConverter(freshWriter, schema, converterType, fresh);
            freshWriter.WriteEndMember();
            freshWriter.WriteEndObject();
            await AssertHiddenConverterResult(freshWriter, fresh, freshToken);
            await Assert.That(fresh.ConstructorCalls).IsEqualTo(1);
            await Assert.That(fresh.Converter).IsNotSameReferenceAs(first.Converter);
            freshWriter.Clear();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Fresh and visible converter paths remain available without a private grant.</summary>
    /// <param name="visible">Whether to use a publicly visible converter type.</param>
    /// <param name="seed">Whether to seed access denial before conversion.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FreshConverterUsesTransparentDefaultDescriptor(bool visible, bool seed)
    {
        var converterType = visible ? typeof(HiddenVisibleConverter) : typeof(XamlConstructionReentrancyParityInternalPublicConverter);
        var schema = new XamlSchemaContext();
        var settings = seed ? await CreateHiddenConverterSettings(converterType, HiddenAssemblyGrant) : new XamlObjectWriterSettings();
        using var writer = new XamlObjectWriter(schema, settings);
        var state = new HiddenConverterState();
        using var scope = new HiddenConverterScope(state);
        try
        {
            if (seed)
            {
                await SeedHiddenConverterAccess(writer, schema);
            }

            var token = StartHiddenConverter(writer, schema, converterType, state);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await AssertHiddenConverterResult(writer, state, token);
            await Assert.That(state.ConstructorCalls).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Records one converter constructor entry in the current test flow.</summary>
    internal static void RecordHiddenConverterConstructor()
    {
        var state = HiddenConstructorState.Value;
        if (state is null)
        {
            return;
        }

        state.ConstructorCalls++;
    }

    /// <summary>Selects one of the test converter implementation types.</summary>
    /// <param name="constructor">The selected constructor accessibility.</param>
    /// <returns>The converter type.</returns>
    private static Type GetHiddenConverterType(int constructor) => constructor switch
    {
        HiddenPublicConstructor => typeof(XamlConstructionReentrancyParityInternalPublicConverter),
        HiddenAssemblyConstructor => typeof(XamlConstructionReentrancyParityInternalAssemblyConverter),
        _ => typeof(XamlConstructionReentrancyParityInternalPrivateConverter),
    };

    /// <summary>Creates one converter access grant.</summary>
    /// <param name="converterType">The converter implementation type.</param>
    /// <param name="grant">The grant to configure.</param>
    /// <returns>The writer settings.</returns>
    private static async Task<XamlObjectWriterSettings> CreateHiddenConverterSettings(Type converterType, int grant)
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var isPrivate = grant is HiddenExactGrant or HiddenWrongTypeGrant;
        var method = property!.PropertyType.GetMethod(isPrivate ? "PrivateAccessTo" : "AssemblyAccessTo", [isPrivate ? typeof(Type) : typeof(Assembly)]);
        await Assert.That(method).IsNotNull();
        object target = grant switch
        {
            HiddenExactGrant => converterType,
            HiddenWrongTypeGrant => typeof(StickyFactoryRoot),
            HiddenOtherAssemblyGrant => typeof(string).Assembly,
            _ => converterType.Assembly,
        };
        var permission = method!.Invoke(null, [target]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        return settings;
    }

    /// <summary>Seeds shared access denial through a public factory and clears its result.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="schema">The schema context.</param>
    /// <returns>The assertion task.</returns>
    private static async Task SeedHiddenConverterAccess(XamlObjectWriter writer, XamlSchemaContext schema)
    {
        var seed = new StickyFactoryState(accessFailure: true);
        StartStickyFactory(writer, schema.GetXamlType(typeof(StickyFactoryRoot)), nameof(StickyFactoryRoot.Seed), [seed]);
        writer.WriteEndObject();
        await Assert.That(seed.SeedCalls).IsEqualTo(StickySeedAttempts);
        await Assert.That(writer.Result).IsSameReferenceAs(seed.SeedResult);
        writer.Clear();
    }

    /// <summary>Starts initialization using a default descriptor for the selected converter.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="converterType">The converter implementation type.</param>
    /// <param name="state">The per-test observations.</param>
    /// <returns>The original input token.</returns>
    private static HiddenConverterToken StartHiddenConverter(XamlObjectWriter writer, XamlSchemaContext schema, Type converterType, HiddenConverterState state)
    {
        var token = new HiddenConverterToken(state);
        writer.WriteStartObject(new HiddenConverterTargetType(schema, converterType));
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(token);
        return token;
    }

    /// <summary>Checks conversion output and original token identity.</summary>
    /// <param name="writer">The completed writer.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="token">The original input token.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertHiddenConverterResult(XamlObjectWriter writer, HiddenConverterState state, HiddenConverterToken token)
    {
        await Assert.That(state.ConvertCalls).IsEqualTo(1);
        await Assert.That(state.Input).IsSameReferenceAs(token);
        await Assert.That(state.Context).IsNotNull();
        await Assert.That(state.Converter).IsNotNull();
        await Assert.That(state.Result).IsNotNull();
        await Assert.That(writer.Result).IsSameReferenceAs(state.Result);
        await Assert.That(state.Result!.State).IsSameReferenceAs(state);
    }

    /// <summary>Stores observations for one conversion.</summary>
    public sealed class HiddenConverterState
    {
        /// <summary>Gets or sets the constructor entry count.</summary>
        public int ConstructorCalls { get; set; }

        /// <summary>Gets or sets the conversion entry count.</summary>
        public int ConvertCalls { get; set; }

        /// <summary>Gets or sets the converter used.</summary>
        public TypeConverter? Converter { get; set; }

        /// <summary>Gets or sets the original input.</summary>
        public object? Input { get; set; }

        /// <summary>Gets or sets the conversion service context.</summary>
        public ITypeDescriptorContext? Context { get; set; }

        /// <summary>Gets or sets the produced result.</summary>
        public HiddenConverterResult? Result { get; set; }
    }

    /// <summary>Supplies the observations through an original conversion input.</summary>
    /// <param name="state">The per-test observations.</param>
    public sealed class HiddenConverterToken(HiddenConverterState state)
    {
        /// <summary>Gets the per-test observations.</summary>
        public HiddenConverterState State { get; } = state;
    }

    /// <summary>Represents a successfully converted result.</summary>
    /// <param name="state">The per-test observations.</param>
    public sealed class HiddenConverterResult(HiddenConverterState state)
    {
        /// <summary>Gets the per-test observations.</summary>
        public HiddenConverterState State { get; } = state;
    }

    /// <summary>Implements conversion shared by the test converter owner types.</summary>
    public abstract class HiddenConverterBase : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(HiddenConverterToken);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var token = (HiddenConverterToken)value;
            var state = token.State;
            state.ConvertCalls++;
            state.Converter = this;
            state.Input = token;
            state.Context = context;
            return state.Result = new(state);
        }
    }

    /// <summary>Provides a visible default converter control.</summary>
    public sealed class HiddenVisibleConverter : HiddenConverterBase
    {
        /// <summary>Initializes a new instance of the <see cref="HiddenVisibleConverter"/> class.</summary>
        public HiddenVisibleConverter() => RecordHiddenConverterConstructor();
    }

    /// <summary>Supplies a default descriptor for one converter type.</summary>
    /// <param name="schema">The schema context.</param>
    /// <param name="converterType">The converter implementation type.</param>
    private sealed class HiddenConverterTargetType(XamlSchemaContext schema, Type converterType) : XamlType(typeof(HiddenConverterResult), schema)
    {
        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter() => new(converterType, this);
    }

    /// <summary>Restores the previous per-flow constructor observation scope.</summary>
    private sealed class HiddenConverterScope : IDisposable
    {
        /// <summary>The previous scope's state.</summary>
        private readonly HiddenConverterState? _previous;

        /// <summary>Initializes a new instance of the <see cref="HiddenConverterScope"/> class.</summary>
        /// <param name="state">The per-test observations.</param>
        public HiddenConverterScope(HiddenConverterState state)
        {
            _previous = HiddenConstructorState.Value;
            HiddenConstructorState.Value = state;
        }

        /// <inheritdoc/>
        public void Dispose() => HiddenConstructorState.Value = _previous;
    }
}

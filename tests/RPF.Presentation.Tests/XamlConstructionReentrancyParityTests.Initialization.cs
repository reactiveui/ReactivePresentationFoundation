// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks initialization conversion against pinned WPF source rather than native runtime receipts.</summary>
/// <remarks>
/// Expectations derive from Logic_CreateFromInitializationValue and
/// ClrObjectRuntime.CreateFromValue/CreateObjectWithTypeConverter in dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Already assignable input still passes through the selected initialization converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationConvertsAlreadyAssignableInput()
    {
        using var writer = new XamlObjectWriter(new());
        var state = new InitializationConversion();
        var input = new InitializationValue();
        WriteInitialization(writer, new InitializationType(writer.SchemaContext, state), input);
        writer.WriteEndObject();
        await Assert.That(state.CapabilityCalls).IsEqualTo(1);
        await Assert.That(state.ConvertCalls).IsEqualTo(1);
        await Assert.That(state.Input).IsSameReferenceAs(input);
        await Assert.That(writer.Result).IsSameReferenceAs(state.Result);
    }

    /// <summary>Capability checks have no context; actual conversion receives live services and invariant culture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationCapabilityAndConversionUseDifferentContexts()
    {
        using var writer = new XamlObjectWriter(new());
        var state = new InitializationConversion();
        WriteInitialization(writer, new InitializationType(writer.SchemaContext, state), InitializationText);
        writer.WriteEndObject();
        await Assert.That(state.CapabilityContext).IsNull();
        await Assert.That(state.ConvertContext).IsNotNull();
        await Assert.That(state.ConvertContext!.GetService(typeof(IXamlNameResolver))).IsNotNull();
        await Assert.That(state.Culture).IsSameReferenceAs(CultureInfo.InvariantCulture);
        await Assert.That(state.Input).IsEqualTo(InitializationText);
    }

    /// <summary>Compatibility bypasses capability checks only for textual initialization input.</summary>
    /// <param name="ignoreCanConvert">Whether compatibility bypass is enabled.</param>
    /// <param name="text">Whether the initialization value is a string.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task InitializationIgnoreCanConvertBypassesOnlyText(bool ignoreCanConvert, bool text)
    {
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { IgnoreCanConvert = ignoreCanConvert });
        var state = new InitializationConversion { Accept = false };
        object input = text ? InitializationText : new InitializationValue();
        WriteInitialization(writer, new InitializationType(writer.SchemaContext, state), input);
        writer.WriteEndObject();
        var bypass = ignoreCanConvert && text;
        await Assert.That(state.CapabilityCalls).IsEqualTo(bypass ? 0 : 1);
        await Assert.That(state.ConvertCalls).IsEqualTo(bypass ? 1 : 0);
        await Assert.That(writer.Result).IsSameReferenceAs(bypass ? state.Result : input);
    }

    /// <summary>Null input raises a critical runtime-type failure before capability dispatch.</summary>
    /// <param name="ignoreCanConvert">Whether compatibility bypass is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitializationNullInputRethrowsCriticalRuntimeTypeFailure(bool ignoreCanConvert)
    {
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { IgnoreCanConvert = ignoreCanConvert });
        var state = new InitializationConversion();
        var type = new InitializationType(writer.SchemaContext, state);
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(null);
        try
        {
            await Assert.That(() => writer.WriteEndMember()).Throws<NullReferenceException>();
            await Assert.That(state.CapabilityCalls).IsEqualTo(0);
            await Assert.That(state.ConvertCalls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Built-in object and string converters pass null through before runtime-type inspection.</summary>
    /// <param name="text">Whether the built-in target type is string rather than object.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitializationBuiltInNullInputCompletesMember(bool text)
    {
        using var writer = new XamlObjectWriter(new());
        WriteInitialization(writer, text ? XamlLanguage.String : XamlLanguage.Object, null);
        await Assert.That(writer.Result).IsNull();
        writer.Clear();
    }

    /// <summary>A converted nonnull object rejects an ordinary property before assignment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationConvertedObjectRejectsOrdinaryMember()
    {
        using var writer = new XamlObjectWriter(new());
        var state = new InitializationConversion();
        var type = new InitializationType(writer.SchemaContext, state);
        WriteInitialization(writer, type, InitializationText);
        await Assert.That(() => writer.WriteStartMember(type.GetMember(nameof(InitializationValue.Payload)))).Throws<XamlObjectWriterException>();
        await Assert.That(((InitializationValue)state.Result!).Payload).IsNull();
        writer.Clear();
    }

    /// <summary>A converted nonnull object still permits an ordinary name directive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationConvertedObjectPermitsNameDirective()
    {
        using var writer = new XamlObjectWriter(new());
        var state = new InitializationConversion();
        WriteInitialization(writer, new InitializationType(writer.SchemaContext, state), InitializationText);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(nameof(InitializationValue));
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsSameReferenceAs(state.Result);
        await Assert.That(writer.RootNameScope.FindName(nameof(InitializationValue))).IsSameReferenceAs(state.Result);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks live context selection after initialization converter callbacks.</summary>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Converter lookup callbacks can replace the initialization input before it is read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationDescriptorLookupReadsReplacementValueScope()
    {
        using var writer = new XamlObjectWriter(new());
        var state = new InitializationConversion();
        var replacementType = writer.SchemaContext.GetXamlType(typeof(InitializationValue));
        writer.WriteStartObject(new InitializationType(writer.SchemaContext, state));
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(new InitializationValue());
        state.Lookup = () =>
        {
            writer.Clear();
            writer.WriteStartObject(replacementType);
            writer.WriteStartMember(replacementType.GetMember(nameof(InitializationValue.Payload)));
            writer.WriteValue(InitializationText);
        };

        try
        {
            writer.WriteEndMember();
            await Assert.That(state.Input).IsEqualTo(InitializationText);
            await Assert.That(state.ConvertCalls).IsEqualTo(1);
            await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Clear abandons the original typed frame before conversion installs its return value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationConverterClearLeavesNoTypedObjectToComplete()
    {
        using var writer = new XamlObjectWriter(new());
        var state = new InitializationConversion { Reenter = writer.Clear };
        WriteInitialization(writer, new InitializationType(writer.SchemaContext, state), InitializationText);
        await Assert.That(state.ConvertCalls).IsEqualTo(1);
        await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        writer.Clear();
    }

    /// <summary>Reentrant values retain their EndMember boundary after the converter returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationConverterReentryRetainsValueBoundary()
    {
        using var writer = new XamlObjectWriter(new());
        var state = new InitializationConversion();
        var replacementType = writer.SchemaContext.GetXamlType(typeof(InitializationValue));
        state.Reenter = () =>
        {
            writer.Clear();
            writer.WriteStartObject(replacementType);
            writer.WriteStartMember(replacementType.GetMember(nameof(InitializationValue.Payload)));
            writer.WriteValue(InitializationText);
        };

        try
        {
            WriteInitialization(writer, new InitializationType(writer.SchemaContext, state), InitializationText);
            await Assert.That(state.ConvertCalls).IsEqualTo(1);
            await Assert.That(state.Input).IsEqualTo(InitializationText);
            await Assert.That(((InitializationValue)state.Result!).Payload).IsNull();
            await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        }
        finally
        {
            writer.Clear();
        }
    }
}

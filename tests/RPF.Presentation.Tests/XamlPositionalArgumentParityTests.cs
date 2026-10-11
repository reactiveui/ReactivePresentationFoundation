// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks positional conversion against WPF Logic_ConvertPositionalParamsToArgs.</summary>
/// <remarks>
/// Expectations derive from validation/COHORTS.md (cohort XamlMarkupReceiverParityV1172); license: third-party/dotnet-wpf/LICENSE.TXT
/// at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// These source-derived checks do not constitute native runtime receipts.
/// </remarks>
public sealed partial class XamlPositionalArgumentParityTests
{
    /// <summary>The typed integer returned by the extension.</summary>
    private const int ExpectedValue = 37;

    /// <summary>The positional textual input.</summary>
    private const string TextValue = "37";

    /// <summary>Text positional parameters use their declared constructor parameter converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextPositionalArgumentConvertsToDeclaredIntegerType()
    {
        using var writer = new XamlObjectWriter(new());
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(IntegerExtension)));
        writer.WriteStartMember(XamlLanguage.PositionalParameters);
        writer.WriteValue(TextValue);
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsEqualTo(ExpectedValue);
    }

    /// <summary>Object positional parameters retain their already typed integer value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObjectPositionalArgumentRetainsTypedIntegerValue()
    {
        using var writer = new XamlObjectWriter(new());
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(IntegerExtension)));
        writer.WriteStartMember(XamlLanguage.PositionalParameters);
        writer.WriteStartObject(XamlLanguage.Int32);
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(TextValue);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsEqualTo(ExpectedValue);
    }

    /// <summary>Object syntax containing text retains its string instead of converting it to an integer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StringObjectPositionalArgumentDoesNotUseTextConversion()
    {
        using var writer = new XamlObjectWriter(new());
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(IntegerExtension)));
        writer.WriteStartMember(XamlLanguage.PositionalParameters);
        writer.WriteStartObject(XamlLanguage.String);
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(TextValue);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        writer.Clear();
    }

    /// <summary>A missing constructor arity is rejected while completing the positional member.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingPositionalConstructorFailsAtEndMember()
    {
        using var writer = new XamlObjectWriter(new());
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(IntegerExtension)));
        writer.WriteStartMember(XamlLanguage.PositionalParameters);
        writer.WriteValue(TextValue);
        writer.WriteValue(TextValue);
        await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
        writer.Clear();
    }

    /// <summary>A markup extension with one declared integer construction argument.</summary>
    /// <param name="value">The constructor argument converted from positional text.</param>
    public sealed class IntegerExtension(int value) : MarkupExtension
    {
        /// <summary>Gets the integer provided by the constructor.</summary>
        [ConstructorArgument(nameof(value))]
        public int Value { get; } = value;

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider) => Value;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF DataObject string-format constructors.</summary>
public sealed class DataObjectConstructorParityTests
{
    /// <summary>The text representation to store.</summary>
    private const string Payload = "constructor text";

    /// <summary>The name of the format parameter.</summary>
    private const string FormatParameter = "format";

    /// <summary>The name of the data parameter.</summary>
    private const string DataParameter = "data";

    /// <summary>The name of the conversion parameter.</summary>
    private const string ConversionParameter = "autoConvert";

    /// <summary>The index of the conversion parameter.</summary>
    private const int ConversionParameterIndex = 2;

    /// <summary>The automatic conversion argument controls text alias availability.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorsHonorConversionChoice()
    {
        var defaultConversion = new DataObject(DataFormats.Text, Payload);
        var explicitConversion = new DataObject(DataFormats.Text, Payload, true);
        var noConversion = new DataObject(DataFormats.Text, Payload, false);
        var defaultAlias = defaultConversion.GetDataPresent(DataFormats.UnicodeText, true);
        var explicitAlias = explicitConversion.GetDataPresent(DataFormats.UnicodeText, true);
        var disabledAlias = noConversion.GetDataPresent(DataFormats.UnicodeText, true);
        var explicitUnicode = explicitConversion.GetDataPresent(DataFormats.UnicodeText, false);
        var disabledPayload = noConversion.GetData(DataFormats.Text, false);

        await Assert.That(defaultAlias).IsTrue();
        await Assert.That(explicitAlias).IsTrue();
        await Assert.That(disabledAlias).IsFalse();
        await Assert.That(explicitUnicode).IsFalse();
        await Assert.That(disabledPayload).IsEqualTo(Payload);
    }

    /// <summary>Data is validated before format processing in both string constructors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullDataTakesPrecedenceOverInvalidFormat()
    {
        var nullBoth = Capture(static () => _ = new DataObject((string)null!, null!));
        var nullBothWithConversion = Capture(static () => _ = new DataObject(null!, null!, false));
        var emptyAndNull = Capture(static () => _ = new DataObject(string.Empty, null!, true));
        var nullFormat = Capture(static () => _ = new DataObject(null!, Payload, false));
        var emptyFormat = Capture(static () => _ = new DataObject(string.Empty, Payload));

        await Assert.That(nullBoth).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)nullBoth!).ParamName).IsEqualTo(DataParameter);
        await Assert.That(nullBothWithConversion).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)nullBothWithConversion!).ParamName).IsEqualTo(DataParameter);
        await Assert.That(emptyAndNull).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)emptyAndNull!).ParamName).IsEqualTo(DataParameter);
        await Assert.That(nullFormat).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)nullFormat!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(emptyFormat).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)emptyFormat!).ParamName).IsEqualTo(FormatParameter);
    }

    /// <summary>The new public constructor preserves WPF's declared parameter names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConversionConstructorHasWpfSignature()
    {
        var constructor = typeof(DataObject).GetConstructor([typeof(string), typeof(object), typeof(bool)]);
        var parameters = constructor!.GetParameters();
        await Assert.That(constructor.IsPublic).IsTrue();
        await Assert.That(parameters[0].Name).IsEqualTo(FormatParameter);
        await Assert.That(parameters[1].Name).IsEqualTo(DataParameter);
        await Assert.That(parameters[ConversionParameterIndex].Name).IsEqualTo(ConversionParameter);
        await Assert.That(parameters[ConversionParameterIndex].IsOptional).IsFalse();
    }

    /// <summary>Captures an immediately thrown exception.</summary>
    /// <param name="action">The operation to invoke.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}

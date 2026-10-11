// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF DataObject text format APIs and conversion behavior.</summary>
public sealed class DataObjectTextParityTests
{
    /// <summary>The text used in each format.</summary>
    private const string Text = "sample";

    /// <summary>The name of the text parameter.</summary>
    private const string TextParameter = "textData";

    /// <summary>The name of the format parameter.</summary>
    private const string FormatParameter = "format";

    /// <summary>The invalid format value used for validation tests.</summary>
    private const TextDataFormat InvalidFormat = (TextDataFormat)(-1);

    /// <summary>The non-string Unicode payload used to verify the explicit cast.</summary>
    private const int WrongTextType = 42;

    /// <summary>All WPF text formats map to their corresponding explicit data representation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllFormatsRoundTripWithoutAutomaticConversion()
    {
        (TextDataFormat Format, string Name)[] formats =
        [
            (TextDataFormat.Text, DataFormats.Text),
            (TextDataFormat.UnicodeText, DataFormats.UnicodeText),
            (TextDataFormat.Rtf, DataFormats.Rtf),
            (TextDataFormat.Html, DataFormats.Html),
            (TextDataFormat.CommaSeparatedValue, DataFormats.CommaSeparatedValue),
            (TextDataFormat.Xaml, DataFormats.Xaml),
        ];

        foreach (var (format, name) in formats)
        {
            var data = new DataObject();
            var initiallyPresent = data.ContainsText(format);
            var initiallyEmpty = data.GetText(format);
            data.SetText(textData: Text, format: format);
            var present = data.ContainsText(format);
            var stored = data.GetText(format);
            var explicitData = data.GetData(name, false);
            var aliasPresent = format switch
            {
                TextDataFormat.Text => data.GetDataPresent(DataFormats.UnicodeText, true),
                TextDataFormat.UnicodeText => data.GetDataPresent(DataFormats.Text, true),
                _ => false,
            };

            await Assert.That(initiallyPresent).IsFalse();
            await Assert.That(initiallyEmpty).IsEqualTo(string.Empty);
            await Assert.That(present).IsTrue();
            await Assert.That(stored).IsEqualTo(Text);
            await Assert.That(explicitData).IsEqualTo(Text);
            await Assert.That(aliasPresent).IsFalse();
        }
    }

    /// <summary>Unicode convenience methods never use a convertible Text-only representation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnicodeConvenienceMethodsDoNotConvertTextAliases()
    {
        var data = new DataObject();
        data.SetData(DataFormats.Text, Text, true);
        var convertible = data.GetDataPresent(DataFormats.UnicodeText, true);
        var contains = data.ContainsText();
        var actual = data.GetText();
        data.SetText(textData: Text);
        var presentAfterSet = data.ContainsText();
        var textAfterSet = data.GetText();
        var name = typeof(DataObject).GetMethod(nameof(DataObject.SetText), [typeof(string)])!.GetParameters()[0].Name;

        await Assert.That(convertible).IsTrue();
        await Assert.That(contains).IsFalse();
        await Assert.That(actual).IsEqualTo(string.Empty);
        await Assert.That(presentAfterSet).IsTrue();
        await Assert.That(textAfterSet).IsEqualTo(Text);
        await Assert.That(name).IsEqualTo(TextParameter);
    }

    /// <summary>Null text takes precedence over an invalid format, and invalid reads reject the format.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextAndFormatValidationMatchesWpf()
    {
        var data = new DataObject();
        var nullUnicode = Capture(() => data.SetText(null!));
        var nullAndInvalid = Capture(() => data.SetText(null!, InvalidFormat));
        var invalidSet = Capture(() => data.SetText(Text, InvalidFormat));
        var invalidGet = Capture(() => _ = data.GetText(InvalidFormat));
        var invalidContains = Capture(() => _ = data.ContainsText(InvalidFormat));

        await Assert.That(nullUnicode).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)nullUnicode!).ParamName).IsEqualTo(TextParameter);
        await Assert.That(nullAndInvalid).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)nullAndInvalid!).ParamName).IsEqualTo(TextParameter);
        await Assert.That(invalidSet).IsTypeOf<InvalidEnumArgumentException>();
        await Assert.That(((ArgumentException)invalidSet!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(invalidGet).IsTypeOf<InvalidEnumArgumentException>();
        await Assert.That(((ArgumentException)invalidGet!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(invalidContains).IsTypeOf<InvalidEnumArgumentException>();
        await Assert.That(((ArgumentException)invalidContains!).ParamName).IsEqualTo(FormatParameter);
    }

    /// <summary>Non-string data in a text representation produces the WPF cast failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidTextPayloadThrowsInsteadOfReturningEmpty()
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, WrongTextType, false);
        var contains = data.ContainsText();
        var failure = Capture(() => _ = data.GetText());
        await Assert.That(contains).IsTrue();
        await Assert.That(failure).IsTypeOf<InvalidCastException>();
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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks custom format-provider dispatch for affine geometry.</summary>
public sealed partial class MatrixContractsTests
{
    /// <summary>The numeric custom-format fixture.</summary>
    private const string NumericFormat = "F1";

    /// <summary>Custom formatters receive numeric formats and unformatted character separators.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomFormattersReceiveComponentsAndSeparatorCharacters()
    {
        var provider = new RecordingProvider();
        var rectangle = (IFormattable)new Rect(1, 1, 1, 1);
        await Assert.That(rectangle.ToString(NumericFormat, provider)).IsEqualTo("<1.0><;><1.0><;><1.0><;><1.0>");
        await Assert.That(provider.Calls[0].Format).IsEqualTo(NumericFormat);
        await Assert.That(provider.Calls[1].Format).IsNull();
        await Assert.That(provider.Calls[1].Value is char).IsTrue();
        provider.Calls.Clear();
        var matrix = (IFormattable)new Matrix(1, 1, 1, 1, 1, 1);
        await Assert.That(matrix.ToString(null, provider)).IsEqualTo("<1><;><1><;><1><;><1><;><1><;><1>");
        await Assert.That(provider.Calls[0].Format).IsNull();
        await Assert.That(provider.Calls[1].Value is char).IsTrue();
        provider.Calls.Clear();
        await Assert.That(((IFormattable)Rect.Empty).ToString(NumericFormat, provider)).IsEqualTo("Empty");
        await Assert.That(((IFormattable)Matrix.Identity).ToString(NumericFormat, provider)).IsEqualTo(IdentityToken);
        await Assert.That(provider.Calls.Count).IsEqualTo(0);
    }

    /// <summary>Records formatter arguments while providing decimal-comma list conventions.</summary>
    private sealed class RecordingProvider : IFormatProvider, ICustomFormatter
    {
        /// <summary>Gets the formatter callbacks in evaluation order.</summary>
        public List<(string? Format, object? Value)> Calls { get; } = [];

        /// <inheritdoc/>
        public object? GetFormat(Type? formatType)
        {
            if (formatType == typeof(ICustomFormatter))
            {
                return this;
            }

            return formatType == typeof(NumberFormatInfo) ? NumberFormatInfo.GetInstance(CultureInfo.GetCultureInfo("fr-FR")) : null;
        }

        /// <inheritdoc/>
        public string Format(string? format, object? arg, IFormatProvider? formatProvider)
        {
            Calls.Add((format, arg));
            var text = arg is double number ? number.ToString(format, CultureInfo.InvariantCulture) : arg?.ToString();
            return $"<{text}>";
        }
    }
}

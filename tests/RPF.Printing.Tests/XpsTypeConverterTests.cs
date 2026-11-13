// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO.Packaging;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace RPF.Printing.Tests;

/// <summary>Tests the type converters that turn colors and bitmaps into the text and part names of fixed page markup.</summary>
public sealed class XpsTypeConverterTests
{
    /// <summary>The pixel size of the test bitmap.</summary>
    private const int BitmapSize = 2;

    /// <summary>The resolution of the test bitmap.</summary>
    private const double Dpi = 96;

    /// <summary>A color channel value small enough to be written in exponent notation.</summary>
    private const float TinyChannel = 1e-7F;

    /// <summary>Verifies an sRGB color becomes its hexadecimal text and an scRGB color its fixed-notation text, and text becomes a color.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ColorIsConvertedToAndFromMarkupText()
    {
        var converter = new ColorTypeConverter();
        var tiny = (string)converter.ConvertTo(null, CultureInfo.InvariantCulture, Color.FromScRgb(1, TinyChannel, 0, 1), typeof(string))!;

        await Assert.That(converter.CanConvertTo(null, typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(null, typeof(Uri))).IsFalse();
        await Assert.That(converter.CanConvertFrom(null, typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertFrom(null, typeof(int))).IsFalse();
        await Assert.That(converter.ConvertTo(null, CultureInfo.InvariantCulture, Colors.Red, typeof(string))).IsEqualTo("#FFFF0000");
        await Assert.That(tiny).StartsWith("sc#");
        await Assert.That(tiny).DoesNotContain("E");
        await Assert.That(converter.ConvertFrom(null, CultureInfo.InvariantCulture, "#FF0000FF")).IsEqualTo(Colors.Blue);
        await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, Colors.Red, typeof(Uri))).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, "red", typeof(string))).Throws<ArgumentException>();
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, BitmapSize)).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a color profile is written once as a part of the page, and without a context its own URI is returned.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ColorProfileBecomesAPartOfThePage()
    {
        var profile = new ColorContext(PixelFormats.Bgra32);
        await using var stream = new MemoryStream();
        string first;
        string second;
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var policy = new XpsPackagingPolicy(document);
            using var manager = new XpsSerializationManager(policy, false);
            XpsSavedPackage.StartPage(policy);
            first = ColorTypeConverter.SerializeColorContext(new XpsConverterContext(manager), profile);
            second = ColorTypeConverter.SerializeColorContext(new XpsConverterContext(manager), profile);
            XpsSavedPackage.FinishPage(policy);
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var page = read.FixedDocumentSequenceReader.FixedDocuments[0].FixedPages[0];

        await Assert.That(first).EndsWith(".icc");
        await Assert.That(second).IsEqualTo(first);
        await Assert.That(page.ColorContexts.Count).IsEqualTo(1);
        await Assert.That(ColorTypeConverter.SerializeColorContext(null, profile)).IsNotEqualTo(first);
        await Assert.That(static () => ColorTypeConverter.SerializeColorContext(null, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ColorTypeConverter.SerializeColorContext(new XpsConverterContext(null), profile)).Throws<XpsSerializationException>();
    }

    /// <summary>Verifies a bitmap is written once as an image part of the page and converted to the name of that part.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BitmapIsConvertedToItsImagePart()
    {
        var converter = new ImageSourceTypeConverter();
        var bitmap = new WriteableBitmap(BitmapSize, BitmapSize, Dpi, Dpi, PixelFormats.Bgra32, null);
        await using var stream = new MemoryStream();
        Uri? first;
        Uri? second;
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var policy = new XpsPackagingPolicy(document);
            using var manager = new XpsSerializationManager(policy, false);
            var context = new XpsConverterContext(manager);
            XpsSavedPackage.StartPage(policy);
            first = converter.ConvertTo(context, null, bitmap, typeof(Uri)) as Uri;
            second = converter.ConvertTo(context, null, bitmap, typeof(Uri)) as Uri;

            await Assert.That(() => converter.ConvertTo(null, null, bitmap, typeof(Uri))).Throws<ArgumentNullException>();
            await Assert.That(() => converter.ConvertTo(context, null, bitmap, typeof(string))).Throws<NotSupportedException>();
            await Assert.That(() => converter.ConvertTo(context, null, "bitmap", typeof(Uri))).Throws<ArgumentException>();
            await Assert.That(() => converter.ConvertTo(new XpsConverterContext(null), null, bitmap, typeof(Uri))).Throws<XpsSerializationException>();
            XpsSavedPackage.FinishPage(policy);
        }

        await Assert.That(converter.CanConvertTo(null, typeof(Uri))).IsTrue();
        await Assert.That(converter.CanConvertTo(null, typeof(string))).IsFalse();
        await Assert.That(converter.CanConvertFrom(null, typeof(Uri))).IsTrue();
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsEqualTo(first);
        await Assert.That(XpsSavedPackage.ReadPageImages(stream)[0]).IsEquivalentTo(new[] { first!.OriginalString });
        await Assert.That(() => converter.ConvertFrom(null, null, first)).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(null, null, null!)).Throws<ArgumentNullException>();
    }
}

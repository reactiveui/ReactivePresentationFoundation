// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using TUnit.Assertions;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows.Media;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks public color conversion without linking production source into the fixture.</summary>
public sealed class ColorConverterTests
{
    /// <summary>Known canonical names and independent packed values extracted from pinned KnownColors.cs.</summary>
    private static readonly (string Name, uint Argb)[] NamedColors =
    [
        ("AliceBlue", 0xFFF0F8FFU),
        ("AntiqueWhite", 0xFFFAEBD7U),
        ("Aqua", 0xFF00FFFFU),
        ("Aquamarine", 0xFF7FFFD4U),
        ("Azure", 0xFFF0FFFFU),
        ("Beige", 0xFFF5F5DCU),
        ("Bisque", 0xFFFFE4C4U),
        ("Black", 0xFF000000U),
        ("BlanchedAlmond", 0xFFFFEBCDU),
        ("Blue", 0xFF0000FFU),
        ("BlueViolet", 0xFF8A2BE2U),
        ("Brown", 0xFFA52A2AU),
        ("BurlyWood", 0xFFDEB887U),
        ("CadetBlue", 0xFF5F9EA0U),
        ("Chartreuse", 0xFF7FFF00U),
        ("Chocolate", 0xFFD2691EU),
        ("Coral", 0xFFFF7F50U),
        ("CornflowerBlue", 0xFF6495EDU),
        ("Cornsilk", 0xFFFFF8DCU),
        ("Crimson", 0xFFDC143CU),
        ("Cyan", 0xFF00FFFFU),
        ("DarkBlue", 0xFF00008BU),
        ("DarkCyan", 0xFF008B8BU),
        ("DarkGoldenrod", 0xFFB8860BU),
        ("DarkGray", 0xFFA9A9A9U),
        ("DarkGreen", 0xFF006400U),
        ("DarkKhaki", 0xFFBDB76BU),
        ("DarkMagenta", 0xFF8B008BU),
        ("DarkOliveGreen", 0xFF556B2FU),
        ("DarkOrange", 0xFFFF8C00U),
        ("DarkOrchid", 0xFF9932CCU),
        ("DarkRed", 0xFF8B0000U),
        ("DarkSalmon", 0xFFE9967AU),
        ("DarkSeaGreen", 0xFF8FBC8FU),
        ("DarkSlateBlue", 0xFF483D8BU),
        ("DarkSlateGray", 0xFF2F4F4FU),
        ("DarkTurquoise", 0xFF00CED1U),
        ("DarkViolet", 0xFF9400D3U),
        ("DeepPink", 0xFFFF1493U),
        ("DeepSkyBlue", 0xFF00BFFFU),
        ("DimGray", 0xFF696969U),
        ("DodgerBlue", 0xFF1E90FFU),
        ("Firebrick", 0xFFB22222U),
        ("FloralWhite", 0xFFFFFAF0U),
        ("ForestGreen", 0xFF228B22U),
        ("Fuchsia", 0xFFFF00FFU),
        ("Gainsboro", 0xFFDCDCDCU),
        ("GhostWhite", 0xFFF8F8FFU),
        ("Gold", 0xFFFFD700U),
        ("Goldenrod", 0xFFDAA520U),
        ("Gray", 0xFF808080U),
        ("Green", 0xFF008000U),
        ("GreenYellow", 0xFFADFF2FU),
        ("Honeydew", 0xFFF0FFF0U),
        ("HotPink", 0xFFFF69B4U),
        ("IndianRed", 0xFFCD5C5CU),
        ("Indigo", 0xFF4B0082U),
        ("Ivory", 0xFFFFFFF0U),
        ("Khaki", 0xFFF0E68CU),
        ("Lavender", 0xFFE6E6FAU),
        ("LavenderBlush", 0xFFFFF0F5U),
        ("LawnGreen", 0xFF7CFC00U),
        ("LemonChiffon", 0xFFFFFACDU),
        ("LightBlue", 0xFFADD8E6U),
        ("LightCoral", 0xFFF08080U),
        ("LightCyan", 0xFFE0FFFFU),
        ("LightGoldenrodYellow", 0xFFFAFAD2U),
        ("LightGreen", 0xFF90EE90U),
        ("LightGray", 0xFFD3D3D3U),
        ("LightPink", 0xFFFFB6C1U),
        ("LightSalmon", 0xFFFFA07AU),
        ("LightSeaGreen", 0xFF20B2AAU),
        ("LightSkyBlue", 0xFF87CEFAU),
        ("LightSlateGray", 0xFF778899U),
        ("LightSteelBlue", 0xFFB0C4DEU),
        ("LightYellow", 0xFFFFFFE0U),
        ("Lime", 0xFF00FF00U),
        ("LimeGreen", 0xFF32CD32U),
        ("Linen", 0xFFFAF0E6U),
        ("Magenta", 0xFFFF00FFU),
        ("Maroon", 0xFF800000U),
        ("MediumAquamarine", 0xFF66CDAAU),
        ("MediumBlue", 0xFF0000CDU),
        ("MediumOrchid", 0xFFBA55D3U),
        ("MediumPurple", 0xFF9370DBU),
        ("MediumSeaGreen", 0xFF3CB371U),
        ("MediumSlateBlue", 0xFF7B68EEU),
        ("MediumSpringGreen", 0xFF00FA9AU),
        ("MediumTurquoise", 0xFF48D1CCU),
        ("MediumVioletRed", 0xFFC71585U),
        ("MidnightBlue", 0xFF191970U),
        ("MintCream", 0xFFF5FFFAU),
        ("MistyRose", 0xFFFFE4E1U),
        ("Moccasin", 0xFFFFE4B5U),
        ("NavajoWhite", 0xFFFFDEADU),
        ("Navy", 0xFF000080U),
        ("OldLace", 0xFFFDF5E6U),
        ("Olive", 0xFF808000U),
        ("OliveDrab", 0xFF6B8E23U),
        ("Orange", 0xFFFFA500U),
        ("OrangeRed", 0xFFFF4500U),
        ("Orchid", 0xFFDA70D6U),
        ("PaleGoldenrod", 0xFFEEE8AAU),
        ("PaleGreen", 0xFF98FB98U),
        ("PaleTurquoise", 0xFFAFEEEEU),
        ("PaleVioletRed", 0xFFDB7093U),
        ("PapayaWhip", 0xFFFFEFD5U),
        ("PeachPuff", 0xFFFFDAB9U),
        ("Peru", 0xFFCD853FU),
        ("Pink", 0xFFFFC0CBU),
        ("Plum", 0xFFDDA0DDU),
        ("PowderBlue", 0xFFB0E0E6U),
        ("Purple", 0xFF800080U),
        ("Red", 0xFFFF0000U),
        ("RosyBrown", 0xFFBC8F8FU),
        ("RoyalBlue", 0xFF4169E1U),
        ("SaddleBrown", 0xFF8B4513U),
        ("Salmon", 0xFFFA8072U),
        ("SandyBrown", 0xFFF4A460U),
        ("SeaGreen", 0xFF2E8B57U),
        ("SeaShell", 0xFFFFF5EEU),
        ("Sienna", 0xFFA0522DU),
        ("Silver", 0xFFC0C0C0U),
        ("SkyBlue", 0xFF87CEEBU),
        ("SlateBlue", 0xFF6A5ACDU),
        ("SlateGray", 0xFF708090U),
        ("Snow", 0xFFFFFAFAU),
        ("SpringGreen", 0xFF00FF7FU),
        ("SteelBlue", 0xFF4682B4U),
        ("Tan", 0xFFD2B48CU),
        ("Teal", 0xFF008080U),
        ("Thistle", 0xFFD8BFD8U),
        ("Tomato", 0xFFFF6347U),
        ("Transparent", 0x00FFFFFFU),
        ("Turquoise", 0xFF40E0D0U),
        ("Violet", 0xFFEE82EEU),
        ("Wheat", 0xFFF5DEB3U),
        ("White", 0xFFFFFFFFU),
        ("WhiteSmoke", 0xFFF5F5F5U),
        ("Yellow", 0xFFFFFF00U),
        ("YellowGreen", 0xFF9ACD32U),
    ];

    /// <summary>Short and full hexadecimal forms decode identical independent byte anchors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HexFormsAndEveryShortDigitDecode()
    {
        foreach (var text in new[] { "#aBc", "#AaBbCc", " \t#FFaAbBcC\u2003" })
        {
            await CheckBytes(Parse(text), 255, 170, 187, 204);
        }

        await CheckBytes(Parse("#1aBc"), 17, 170, 187, 204);
        await CheckBytes(Parse("#12aB09Ff"), 18, 171, 9, 255);
        const string digits = "0123456789aBcDeF";
        for (var index = 0; index < digits.Length; index++)
        {
            var digit = digits[index];
            var expected = (byte)(index * 17);
            await CheckBytes(Parse($"#{digit}{digit}{digit}{digit}"), expected, expected, expected, expected);
        }
    }

    /// <summary>All canonical names use the existing dictionary, including transparent white.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllPinnedNamesHaveCanonicalArgb()
    {
        foreach (var (name, argb) in NamedColors)
        {
            var color = Parse($"  {name.ToUpperInvariant()}  ");
            await CheckBytes(color, (byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
        }

        await CheckBytes(Parse("Transparent"), 0, 255, 255, 255);
    }

    /// <summary>Supplied decimal conventions choose separators independently of TextInfo.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinearChannelsRespectProviderAndFactoryPrecision()
    {
        var converter = new ColorConverter();
        var french = (CultureInfo)CultureInfo.GetCultureInfo("fr-FR").Clone();
        french.TextInfo.ListSeparator = "|";
        var color = (Color)converter.ConvertFrom(td: null, ci: french, value: "sc#0,25; 0,5; 0,75; 1");
        await Assert.That(color.ScA).IsEqualTo(0.25F);
        await Assert.That(color.ScR).IsEqualTo(0.5F);
        await Assert.That(color.ScG).IsEqualTo(0.75F);
        await Assert.That(color.ScB).IsEqualTo(1F);
        await CheckBytes(color, 64, 188, 225, 255);
        var whitespace = Parse("sc# 0.5\u20031e0\t-0");
        await Assert.That(whitespace.ScA).IsEqualTo(1F);
        await Assert.That(BitConverter.SingleToInt32Bits(whitespace.ScB)).IsEqualTo(int.MinValue);
        await CheckBytes(whitespace, 255, 188, 255, 0);
        var unusual = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        unusual.NumberFormat.NumberDecimalSeparator = ",,";
        await Assert.That(((Color)converter.ConvertFrom(null, unusual, "sc#0,,5;0;1")).ScR).IsEqualTo(0.5F);
        await Assert.That(float.IsNaN(Parse("sc#NaN,Infinity,-Infinity").ScR)).IsTrue();
        await Assert.That(float.IsPositiveInfinity(Parse("sc#1e1000,0,0").ScR)).IsTrue();
    }

    /// <summary>Null provider and the static helper use current culture and restore ambient state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullCultureUsesCurrentCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var color = (Color)ColorConverter.ConvertFromString("sc#0,5;0;1");
            await Assert.That(color.ScR).IsEqualTo(0.5F);
            var explicitInvariant = Parse("sc#0.25,0,1");
            await Assert.That(explicitInvariant.ScR).IsEqualTo(0.25F);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Malformed numeric and structural inputs preserve distinct exception categories.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidTokensHaveCanonicalExceptionTypes()
    {
        foreach (var text in new[] { "", " ", "#", "#12", "#12345", "#1234567", "#123456789", "#12g", "# 12", "SC#1,2,3", "ContextColor", "ContextColor\tprofile 1", "grey", "sc#bad,0,1", "sc#'1',0,1", "sc#1,2,3,4,5" })
        {
            await Expect<FormatException>(() => Parse(text));
        }

        foreach (var text in new[] { "sc#", "sc#1", "sc#1 2", "sc#,1,2,3", "sc#1,,2,3", "sc#1, ,2,3", "sc#1,2,3,", "sc#1,2,3,4,5," })
        {
            await Expect<InvalidOperationException>(() => Parse(text));
        }

        var error = Capture(() => Parse("sc#1,,2,3"));
        await Assert.That(error.Message).IsEqualTo("Empty token encountered at position 3 while parsing '1,,2,3'.");
        await Expect<NotSupportedException>(() => Parse("cOnTeXtCoLoR profile 1,2,3"));
        await Expect<FormatException>(() => Parse("ContextColor "));
    }

    /// <summary>Instance null and rejected object inputs do not use the static helper's null semantics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConversionCapabilitiesAndNullBehavior()
    {
        var converter = new ColorConverter();
        await Assert.That(converter.CanConvertFrom(td: new UnreadableContext(), t: typeof(string))).IsTrue();
        await Assert.That((Color)converter.ConvertFrom(new UnreadableContext(), CultureInfo.InvariantCulture, "#123")).IsEqualTo(Parse("#123"));
        foreach (var type in new Type?[] { null, typeof(Color), typeof(object), typeof(byte[]), typeof(InstanceDescriptor) })
        {
            await Assert.That(converter.CanConvertFrom(null, type!)).IsFalse();
        }

        await Assert.That(converter.CanConvertTo(null, typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(null, typeof(InstanceDescriptor))).IsTrue();
        await Assert.That(converter.CanConvertTo(null, typeof(Color))).IsFalse();
        await Assert.That(converter.CanConvertTo(null, null)).IsFalse();
        await Assert.That(ColorConverter.ConvertFromString(null)).IsNull();
        await Expect<NotSupportedException>(() => ((TypeConverter)converter).ConvertFromString(null!));
        var rejected = Capture(() => converter.ConvertFrom(null, null, Color.FromRgb(1, 2, 3)));
        await Assert.That(rejected.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(((ArgumentException)rejected).ParamName).IsEqualTo("value");
        await Assert.That(converter.ConvertTo(null, CultureInfo.InvariantCulture, null, typeof(string))).IsEqualTo(string.Empty);
        await Assert.That(converter.ConvertTo(null, CultureInfo.InvariantCulture, 123, typeof(string))).IsEqualTo("123");
        await Expect<ArgumentNullException>(() => converter.ConvertTo(null, null, Parse("Red"), null));
        await Expect<NotSupportedException>(() => converter.ConvertTo(null, null, Parse("Red"), typeof(Color)));
    }

    /// <summary>Descriptor output invokes the genuine public byte factory even for linear-origin colors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescriptorUsesFromArgbAndRejectsDescriptorInput()
    {
        var converter = new ColorConverter();
        var color = Parse("sc#0.25,0.5,0.75,1");
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, null, color, typeof(InstanceDescriptor));
        var factory = typeof(Color).GetMethod(nameof(Color.FromArgb), [typeof(byte), typeof(byte), typeof(byte), typeof(byte)]);
        await Assert.That(descriptor.MemberInfo).IsEqualTo(factory);
        await Assert.That(descriptor.IsComplete).IsTrue();
        await Assert.That(descriptor.Arguments.Cast<object>().Select(value => (byte)value).SequenceEqual(new byte[] { 64, 188, 225, 255 })).IsTrue();
        var reconstructed = (Color)descriptor.Invoke()!;
        await CheckBytes(reconstructed, 64, 188, 225, 255);
        await Assert.That(reconstructed.ScR == color.ScR).IsFalse();
        await Expect<ArgumentException>(() => converter.ConvertFrom(null, null, descriptor));
        await Assert.That(converter.ConvertTo(null, CultureInfo.InvariantCulture, color, typeof(string))).IsEqualTo(color.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Discovery and public metadata expose the canonical converter without an invented serializer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DiscoveryAndPublicMetadataMatchContract()
    {
        await Assert.That(TypeDescriptor.GetConverter(typeof(Color)).GetType()).IsEqualTo(typeof(ColorConverter));
        await Assert.That(typeof(ColorConverter).IsSealed).IsTrue();
        await Assert.That(typeof(ColorConverter).GetConstructors().Single().GetParameters().Length).IsEqualTo(0);
        var method = typeof(ColorConverter).GetMethod(nameof(ColorConverter.ConvertFrom), [typeof(ITypeDescriptorContext), typeof(CultureInfo), typeof(object)])!;
        await Assert.That(string.Join(",", method.GetParameters().Select(parameter => parameter.Name))).IsEqualTo("td,ci,value");
        await Assert.That(method.GetBaseDefinition().DeclaringType).IsEqualTo(typeof(TypeConverter));
        await Assert.That(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>The existing Xaml adapter discovers the attribute and supplies invariant culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingValueSerializerAdapterUsesConverter()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var serializer = ValueSerializer.GetSerializerFor(typeof(Color))!;
            var color = (Color)serializer.ConvertFromString("sc#0.5,0,1", null);
            await Assert.That(color.ScR).IsEqualTo(0.5F);
            await Expect<NotSupportedException>(() => serializer.ConvertFromString(null!, null));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>A context whose properties must remain unread for ordinary color conversions.</summary>
    private sealed class UnreadableContext : ITypeDescriptorContext
    {
        /// <inheritdoc/>
        public IContainer? Container => throw new InvalidOperationException("Unexpected context read.");

        /// <inheritdoc/>
        public object Instance => throw new InvalidOperationException("Unexpected context read.");

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Unexpected context read.");

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Unexpected context read.");

        /// <inheritdoc/>
        public void OnComponentChanged() => throw new InvalidOperationException("Unexpected context read.");

        /// <inheritdoc/>
        public bool OnComponentChanging() => throw new InvalidOperationException("Unexpected context read.");
    }

    /// <summary>Parses through the public instance API with invariant culture.</summary>
    /// <param name="text">The input.</param>
    /// <returns>The parsed color.</returns>
    private static Color Parse(string text) => (Color)new ColorConverter().ConvertFrom(null, CultureInfo.InvariantCulture, text);

    /// <summary>Checks independent packed-byte expectations.</summary>
    /// <param name="color">The actual color.</param>
    /// <param name="alpha">Expected alpha.</param>
    /// <param name="red">Expected red.</param>
    /// <param name="green">Expected green.</param>
    /// <param name="blue">Expected blue.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckBytes(Color color, byte alpha, byte red, byte green, byte blue)
    {
        await Assert.That(color.A).IsEqualTo(alpha);
        await Assert.That(color.R).IsEqualTo(red);
        await Assert.That(color.G).IsEqualTo(green);
        await Assert.That(color.B).IsEqualTo(blue);
    }

    /// <summary>Checks the exact exception category without swallowing a missing exception.</summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="action">The operation.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task Expect<TException>(Action action)
        where TException : Exception => await Assert.That(Capture(action).GetType()).IsEqualTo(typeof(TException));

    /// <summary>Captures an exception; absence is an assertion failure with its own distinct type.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception.</returns>
    private static Exception Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            return exception;
        }

        throw new InvalidOperationException("Expected an exception from the conversion.");
    }
}

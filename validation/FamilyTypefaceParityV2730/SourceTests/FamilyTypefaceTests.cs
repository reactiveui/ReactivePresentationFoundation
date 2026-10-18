// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Resources;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Exercises family-typeface metadata, mutation, names and real device-font storage.</summary>
[NotInParallel]
public sealed class FamilyTypefaceTests
{
    /// <summary>The canonical clamp limit in em units.</summary>
    private const double Limit = 100;

    /// <summary>A finite metric beyond the clamp limit.</summary>
    private const double BeyondLimit = 101;

    /// <summary>A representative positive metric.</summary>
    private const double SampleMetric = 0.25;

    /// <summary>The genuine default XOR hash of the three font differentiators.</summary>
    private const int DefaultHash = 405;

    /// <summary>The number of public properties declared by FamilyTypeface.</summary>
    private const int PublicPropertyCount = 12;

    /// <summary>The number of public method declarations, including accessors.</summary>
    private const int PublicMethodCount = 25;

    /// <summary>The character code used for stored metrics.</summary>
    private const int CharacterCode = 0x41;

    /// <summary>The largest device-font character code.</summary>
    private const int LastDeviceCode = 0xFFFF;

    /// <summary>The smallest code beyond the Unicode range.</summary>
    private const int BeyondUnicode = 0x110000;

    /// <summary>The em size used to check truncation and side-bearing inclusion.</summary>
    private const double EmSize = 10;

    /// <summary>The expected truncated advance for the representative character.</summary>
    private const int SampleAdvance = 17;

    /// <summary>The binding flags for genuine explicit interface implementations.</summary>
    private const BindingFlags ExplicitFlags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>The English language key for generated names.</summary>
    private const string EnglishLanguage = "en-us";

    /// <summary>The French formatting and fallback culture.</summary>
    private const string FrenchCulture = "fr-FR";

    /// <summary>The representative device name.</summary>
    private const string DeviceName = "device-A";

    /// <summary>The original character metrics.</summary>
    private const string OriginalMetrics = "1,2";

    /// <summary>The mutated character metrics.</summary>
    private const string MutatedMetrics = "2,3";

    /// <summary>The caller's replacement face name.</summary>
    private const string CustomName = "custom";

    /// <summary>The genuine device-font name property.</summary>
    private const string NameProperty = "Name";

    /// <summary>Calls the actual canonical pointer-based advance-width implementation.</summary>
    /// <param name="characterString">The input character codes.</param>
    /// <param name="characterLength">The number of input character codes.</param>
    /// <param name="emSize">The font size.</param>
    /// <param name="pAdvances">The destination widths.</param>
    private unsafe delegate void AdvanceWidths(
        char* characterString,
        int characterLength,
        double emSize,
        int* pAdvances);

    /// <summary>The public constructor retains defaults that positive-only setters cannot assign.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultValuesAndPublicDerivation()
    {
        var face = new DerivedTypeface();
        await Assert.That(face.Style).IsEqualTo(FontStyles.Normal);
        await Assert.That(face.Weight).IsEqualTo(FontWeights.Normal);
        await Assert.That(face.Stretch).IsEqualTo(FontStretches.Normal);
        await Assert.That(face.UnderlinePosition).IsEqualTo(0);
        await Assert.That(face.StrikethroughPosition).IsEqualTo(0);
        await Assert.That(face.UnderlineThickness).IsEqualTo(0);
        await Assert.That(face.StrikethroughThickness).IsEqualTo(0);
        await Assert.That(face.CapsHeight).IsEqualTo(0);
        await Assert.That(face.XHeight).IsEqualTo(0);
        await Assert.That(face.DeviceFontName is null).IsTrue();
        await Assert.That(face.GetHashCode()).IsEqualTo(DefaultHash);
    }

    /// <summary>Style differentiators and device names remain freely mutable, including null names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DifferentiatorsAndNullableDeviceNameRoundTrip()
    {
        var face = new FamilyTypeface
        {
            Style = FontStyles.Oblique,
            Weight = FontWeights.ExtraBold,
            Stretch = FontStretches.UltraExpanded,
            DeviceFontName = DeviceName,
        };
        await Assert.That(face.Style).IsEqualTo(FontStyles.Oblique);
        await Assert.That(face.Weight).IsEqualTo(FontWeights.ExtraBold);
        await Assert.That(face.Stretch).IsEqualTo(FontStretches.UltraExpanded);
        await Assert.That(face.DeviceFontName).IsEqualTo(DeviceName);
        face.DeviceFontName = string.Empty;
        await Assert.That(face.DeviceFontName).IsEqualTo(string.Empty);
        face.DeviceFontName = null;
        await Assert.That(face.DeviceFontName is null).IsTrue();
    }

    /// <summary>Signed positions preserve zero signs and clamp finite or infinite values at both ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignedPositionsPreserveValuesAndClampExtremes()
    {
        foreach (var property in SignedProperties())
        {
            var face = new FamilyTypeface();
            foreach (var value in new[]
            {
                0.0, -0.0, SampleMetric, -SampleMetric, Limit, -Limit, BeyondLimit, -BeyondLimit,
                double.PositiveInfinity, double.NegativeInfinity,
            })
            {
                property.SetValue(face, value);
                var expected = Math.Clamp(value, -Limit, Limit);
                var actual = (double)property.GetValue(face)!;
                await Assert.That(BitConverter.DoubleToInt64Bits(actual))
                    .IsEqualTo(BitConverter.DoubleToInt64Bits(expected));
            }
        }
    }

    /// <summary>All six metrics reject NaN without a parameter name and preserve prior state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NaNValidationNamesEveryMetricAndIsAtomic()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            foreach (var property in AllMetricProperties())
            {
                var face = new FamilyTypeface();
                property.SetValue(face, SampleMetric);
                var error = CaptureSetter(property, face, double.NaN);
                await Assert.That(error is ArgumentException { ParamName: null }).IsTrue();
                await Assert.That(error!.Message).IsEqualTo($"'{property.Name}' property value cannot be NaN.");
                await Assert.That((double)property.GetValue(face)!).IsEqualTo(SampleMetric);
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>Positive-only setters reject both zero signs and negatives without changing their values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositiveMetricsRejectZeroAndNegativesAtomically()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            foreach (var property in PositiveProperties())
            {
                var face = new FamilyTypeface();
                property.SetValue(face, SampleMetric);
                foreach (var value in new[] { 0.0, -0.0, -double.Epsilon, -SampleMetric, double.NegativeInfinity })
                {
                    var error = CaptureSetter(property, face, value);
                    await Assert.That(error is ArgumentException { ParamName: null }).IsTrue();
                    await Assert.That(error!.Message)
                        .IsEqualTo($"'{property.Name}' property value must be greater than zero.");
                    await Assert.That((double)property.GetValue(face)!).IsEqualTo(SampleMetric);
                }
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>Every positive metric retains small values and clamps large finite or infinite values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositiveMetricsRetainValidValuesAndClamp()
    {
        foreach (var property in PositiveProperties())
        {
            var face = new FamilyTypeface();
            foreach (var value in new[] { double.Epsilon, SampleMetric, Limit, BeyondLimit, double.PositiveInfinity })
            {
                property.SetValue(face, value);
                await Assert.That((double)property.GetValue(face)!).IsEqualTo(Math.Min(value, Limit));
            }
        }
    }

    /// <summary>All combinations use canonical stretch, weight, style ordering and Regular fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdjustedNamesCoverEveryDifferentiatorCombination()
    {
        var cases = new (FontStyle Style, FontWeight Weight, FontStretch Stretch, string Expected)[]
        {
            (FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, "Regular"),
            (FontStyles.Italic, FontWeights.Normal, FontStretches.Normal, "Italic"),
            (FontStyles.Normal, FontWeights.Bold, FontStretches.Normal, "Bold"),
            (FontStyles.Normal, FontWeights.Normal, FontStretches.Condensed, "Condensed"),
            (FontStyles.Italic, FontWeights.Bold, FontStretches.Normal, "Bold Italic"),
            (FontStyles.Oblique, FontWeights.Normal, FontStretches.Expanded, "Expanded Oblique"),
            (FontStyles.Normal, FontWeights.Light, FontStretches.SemiCondensed, "SemiCondensed Light"),
            (FontStyles.Italic, FontWeights.Bold, FontStretches.Condensed, "Condensed Bold Italic"),
        };
        foreach (var item in cases)
        {
            var face = new FamilyTypeface
            {
                Style = item.Style,
                Weight = item.Weight,
                Stretch = item.Stretch,
            };
            var names = face.AdjustedFaceNames;
            await Assert.That(names.Count).IsEqualTo(1);
            await Assert.That(names[XmlLanguage.GetLanguage(EnglishLanguage)]).IsEqualTo(item.Expected);
        }
    }

    /// <summary>Names are fresh, mutable and use invariant formatting after mutations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdjustedNamesAreFreshMutableAndCultureIndependent()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            var face = new FamilyTypeface();
            var english = XmlLanguage.GetLanguage(EnglishLanguage);
            var first = face.AdjustedFaceNames;
            first[english] = CustomName;
            first.Add(XmlLanguage.GetLanguage("fr"), "personnalisé");
            var second = face.AdjustedFaceNames;
            await Assert.That(ReferenceEquals(first, second)).IsFalse();
            await Assert.That(second.Count).IsEqualTo(1);
            await Assert.That(second[english]).IsEqualTo("Regular");
            face.Weight = FontWeight.FromOpenTypeWeight(DefaultHash);
            face.Style = FontStyles.Oblique;
            face.Stretch = FontStretches.ExtraExpanded;
            foreach (var culture in new[] { "ar-SA", FrenchCulture, "tr-TR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                await Assert.That(face.AdjustedFaceNames[english]).IsEqualTo("ExtraExpanded 405 Oblique");
            }

            await Assert.That(first[english]).IsEqualTo(CustomName);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Equality ignores device and numerical metrics and compares every differentiator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityAndMutableHashUseOnlyThreeDifferentiators()
    {
        var face = new FamilyTypeface();
        var other = new DerivedTypeface
        {
            UnderlinePosition = -SampleMetric,
            UnderlineThickness = SampleMetric,
            StrikethroughPosition = SampleMetric,
            StrikethroughThickness = SampleMetric,
            CapsHeight = SampleMetric,
            XHeight = SampleMetric,
            DeviceFontName = "other",
        };
        other.DeviceFontCharacterMetrics.Add(CharacterCode, new CharacterMetrics(OriginalMetrics));
        await Assert.That(face.Equals(other)).IsTrue();
        await Assert.That(face.Equals((object)other)).IsTrue();
        await Assert.That(face.Equals(face)).IsTrue();
        await Assert.That(EqualsTypedNull(face)).IsFalse();
        await Assert.That(EqualsObjectNull(face)).IsFalse();
        await Assert.That(face.Equals("unrelated")).IsFalse();
        await Assert.That(face.GetHashCode()).IsEqualTo(other.GetHashCode());
        other.Style = FontStyles.Italic;
        await Assert.That(face.Equals(other)).IsFalse();
        other.Style = FontStyles.Normal;
        other.Weight = FontWeights.Bold;
        await Assert.That(face.Equals(other)).IsFalse();
        other.Weight = FontWeights.Normal;
        other.Stretch = FontStretches.Expanded;
        await Assert.That(face.Equals(other)).IsFalse();
        face.Style = FontStyles.Oblique;
        face.Weight = FontWeights.ExtraBold;
        face.Stretch = FontStretches.SemiExpanded;
        await Assert.That(face.GetHashCode())
            .IsEqualTo(face.Style.GetHashCode() ^ face.Weight.GetHashCode() ^ face.Stretch.GetHashCode());
        await Assert.That(face.GetHashCode() == DefaultHash).IsFalse();
    }

    /// <summary>The public owner exposes cached dictionary identity and independent live contents.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeviceMetricsAreCachedPerInstanceAndRemainMutable()
    {
        var face = new FamilyTypeface();
        var other = new FamilyTypeface();
        var dictionary = face.DeviceFontCharacterMetrics;
        await Assert.That(ReferenceEquals(dictionary, face.DeviceFontCharacterMetrics)).IsTrue();
        await Assert.That(ReferenceEquals(dictionary, other.DeviceFontCharacterMetrics)).IsFalse();
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.IsReadOnly).IsFalse();
        var metrics = new CharacterMetrics(OriginalMetrics);
        dictionary.Add(CharacterCode, metrics);
        await Assert.That(ReferenceEquals(face.DeviceFontCharacterMetrics[CharacterCode], metrics)).IsTrue();
        metrics.Metrics = MutatedMetrics;
        await Assert.That(dictionary[CharacterCode].Metrics).IsEqualTo(MutatedMetrics);
        await Assert.That(other.DeviceFontCharacterMetrics.Count).IsEqualTo(0);
        await Assert.That(dictionary.Remove(CharacterCode)).IsTrue();
        await Assert.That(face.DeviceFontCharacterMetrics.Count).IsEqualTo(0);
    }

    /// <summary>Diagnostics retain exact neutral and translated text in every canonical satellite.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanonicalDiagnosticsUseEveryRetainedCulture()
    {
        var previousUi = CultureInfo.CurrentUICulture;
        var previousFormatting = CultureInfo.CurrentCulture;
        var resources = new ResourceManager(
            "System.Windows.Media.FamilyTypefaceResources",
            typeof(FamilyTypeface).Assembly);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(FrenchCulture);
            foreach (var name in new[]
            {
                string.Empty, "cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant",
            })
            {
                var culture = CultureInfo.GetCultureInfo(name);
                CultureInfo.CurrentUICulture = culture;
                var resourceSet = resources.GetResourceSet(culture, true, false);
                await Assert.That(resourceSet is not null).IsTrue();
                await AssertDiagnosticMessages(resourceSet!);
            }

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(FrenchCulture);
            var fallback = CaptureSetter(
                typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.XHeight))!,
                new FamilyTypeface(),
                0);
            await Assert.That(fallback!.Message)
                .IsEqualTo("La valeur de la propriété 'XHeight' doit être supérieure à zéro.");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUi;
            CultureInfo.CurrentCulture = previousFormatting;
        }
    }

    /// <summary>Raw runtime interfaces and public metadata retain the genuine derivable shape.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicShapeAndInternalInterfacesAreCanonical()
    {
        var type = typeof(FamilyTypeface);
        await Assert.That(type.IsPublic && !type.IsSealed && !type.IsAbstract).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.GetConstructors().Length).IsEqualTo(1);
        await Assert.That(type.GetConstructors()[0].GetParameters().Length).IsEqualTo(0);
        var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        await Assert.That(properties.Length).IsEqualTo(PublicPropertyCount);
        var methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        await Assert.That(methods.Length).IsEqualTo(PublicMethodCount);
        await Assert.That(string.Join(",", InterfaceNames(type)))
            .IsEqualTo("MS.Internal.FontFace.IDeviceFont,MS.Internal.FontFace.ITypefaceMetrics");
        await Assert.That(type.GetMethod(nameof(FamilyTypeface.Equals), [typeof(object)])!.GetParameters()[0].Name)
            .IsEqualTo("o");
        await Assert.That(type.GetMethod(nameof(FamilyTypeface.Equals), [type])!.GetParameters()[0].Name)
            .IsEqualTo("typeface");
        await AssertPropertyMetadata(properties);

        var descriptor = TypeDescriptor.GetProperties(type)[nameof(FamilyTypeface.DeviceFontCharacterMetrics)]!;
        var serializationType = typeof(DesignerSerializationVisibilityAttribute);
        var serialization = (DesignerSerializationVisibilityAttribute)descriptor.Attributes[serializationType]!;
        await Assert.That(serialization.Visibility).IsEqualTo(DesignerSerializationVisibility.Content);
        foreach (var property in InterfaceProperties())
        {
            await Assert.That(property.GetMethod!.IsVirtual && property.GetMethod.IsFinal).IsTrue();
        }
    }

    /// <summary>The managed interfaces expose nonsymbol values and lookup without allocation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InternalMetricsAndDeviceLookupUseRealStorage()
    {
        var face = new FamilyTypeface { DeviceFontName = DeviceName };
        var metricsContract = typeof(FamilyTypeface).Assembly.GetType("MS.Internal.FontFace.ITypefaceMetrics", true)!;
        var deviceContract = typeof(FamilyTypeface).Assembly.GetType("MS.Internal.FontFace.IDeviceFont", true)!;
        await Assert.That((bool)metricsContract.GetProperty("Symbol")!.GetValue(face)!).IsFalse();
        await Assert.That((StyleSimulations)metricsContract.GetProperty(nameof(StyleSimulations))!.GetValue(face)!)
            .IsEqualTo(StyleSimulations.None);
        await Assert.That((string)deviceContract.GetProperty(NameProperty)!.GetValue(face)!).IsEqualTo(DeviceName);
        var contains = deviceContract.GetMethod("ContainsCharacter")!;
        await Assert.That((bool)contains.Invoke(face, [CharacterCode])!).IsFalse();
        var dictionary = face.DeviceFontCharacterMetrics;
        await Assert.That((bool)contains.Invoke(face, [CharacterCode])!).IsFalse();
        dictionary.Add(CharacterCode, new CharacterMetrics(OriginalMetrics));
        dictionary.Add(LastDeviceCode, new CharacterMetrics(OriginalMetrics));
        await Assert.That((bool)contains.Invoke(face, [CharacterCode])!).IsTrue();
        await Assert.That((bool)contains.Invoke(face, [LastDeviceCode])!).IsTrue();
        await Assert.That((bool)contains.Invoke(face, [-1])!).IsFalse();
        await Assert.That((bool)contains.Invoke(face, [BeyondUnicode])!).IsFalse();
        _ = dictionary.Remove(CharacterCode);
        await Assert.That((bool)contains.Invoke(face, [CharacterCode])!).IsFalse();
        face.DeviceFontName = null;
        await Assert.That(deviceContract.GetProperty(NameProperty)!.GetValue(face) is null).IsTrue();
    }

    /// <summary>Pointer widths include bearings, truncate, floor at zero and map missing codes to zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeviceAdvanceWidthsUseCanonicalManagedLoop()
    {
        var face = new FamilyTypeface();
        face.DeviceFontCharacterMetrics.Add(CharacterCode, new CharacterMetrics("1.25,2,,0.25,0.25"));
        face.DeviceFontCharacterMetrics.Add(LastDeviceCode, new CharacterMetrics("0,2"));
        var positive = Measure(face, "AB\uFFFF", EmSize);
        await Assert.That(string.Join(",", positive)).IsEqualTo($"{SampleAdvance},0,0");
        await Assert.That(string.Join(",", Measure(face, "A", -EmSize))).IsEqualTo("0");
        await Assert.That(Measure(new FamilyTypeface(), string.Empty, EmSize).Length).IsEqualTo(0);
    }

    /// <summary>Checks both genuine diagnostic messages against the selected satellite.</summary>
    /// <param name="resourceSet">The selected satellite's resources.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertDiagnosticMessages(ResourceSet resourceSet)
    {
        var face = new FamilyTypeface();
        var nan = CaptureSetter(
            typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.UnderlinePosition))!,
            face,
            double.NaN);
        var positive = CaptureSetter(
            typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.CapsHeight))!,
            face,
            0);
        await Assert.That(nan is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(positive is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(nan!.Message).IsEqualTo(string.Format(
            CultureInfo.CurrentCulture,
            resourceSet.GetString("PropertyValueCannotBeNaN")!,
            nameof(FamilyTypeface.UnderlinePosition)));
        await Assert.That(positive!.Message).IsEqualTo(string.Format(
            CultureInfo.CurrentCulture,
            resourceSet.GetString("PropertyMustBeGreaterThanZero")!,
            nameof(FamilyTypeface.CapsHeight)));
    }

    /// <summary>Checks public getter, setter parameter and oblivious nullability metadata.</summary>
    /// <param name="properties">The declared public properties.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPropertyMetadata(PropertyInfo[] properties)
    {
        var nullability = new NullabilityInfoContext();
        foreach (var property in properties)
        {
            await Assert.That(property.GetMethod!.IsPublic).IsTrue();
            if (property.SetMethod is not null)
            {
                await Assert.That(property.SetMethod.GetParameters()[0].Name).IsEqualTo("value");
            }

            if (!property.PropertyType.IsValueType)
            {
                await Assert.That(nullability.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Gets the sorted full names of the genuine interfaces without LINQ allocation.</summary>
    /// <param name="type">The family-typeface type.</param>
    /// <returns>The sorted interface names.</returns>
    private static string?[] InterfaceNames(Type type)
    {
        var interfaces = type.GetInterfaces();
        var names = new string?[interfaces.Length];
        for (var index = 0; index < interfaces.Length; index++)
        {
            names[index] = interfaces[index].FullName;
        }

        Array.Sort(names);
        return names;
    }

    /// <summary>Enumerates all six metric properties in the original signed-then-positive order.</summary>
    /// <returns>The metric properties.</returns>
    private static IEnumerable<PropertyInfo> AllMetricProperties()
    {
        foreach (var property in SignedProperties())
        {
            yield return property;
        }

        foreach (var property in PositiveProperties())
        {
            yield return property;
        }
    }

    /// <summary>Enumerates every implicitly implemented metrics-interface property.</summary>
    /// <returns>The metric properties followed by adjusted names.</returns>
    private static IEnumerable<PropertyInfo> InterfaceProperties()
    {
        foreach (var property in AllMetricProperties())
        {
            yield return property;
        }

        yield return typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.AdjustedFaceNames))!;
    }

    /// <summary>Gets the two signed position properties.</summary>
    /// <returns>The signed position properties.</returns>
    private static PropertyInfo[] SignedProperties() =>
    [
        typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.UnderlinePosition))!,
        typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.StrikethroughPosition))!,
    ];

    /// <summary>Gets the four strictly positive metric properties.</summary>
    /// <returns>The strictly positive metric properties.</returns>
    private static PropertyInfo[] PositiveProperties() =>
    [
        typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.UnderlineThickness))!,
        typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.StrikethroughThickness))!,
        typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.CapsHeight))!,
        typeof(FamilyTypeface).GetProperty(nameof(FamilyTypeface.XHeight))!,
    ];

    /// <summary>Calls the typed null comparison without altering caller nullable flow.</summary>
    /// <param name="face">The nonnull instance to compare.</param>
    /// <returns>The comparison result.</returns>
    private static bool EqualsTypedNull(FamilyTypeface face) => face.Equals((FamilyTypeface)null!);

    /// <summary>Calls the object null comparison without altering caller nullable flow.</summary>
    /// <param name="face">The nonnull instance to compare.</param>
    /// <returns>The comparison result.</returns>
    private static bool EqualsObjectNull(object face) => face.Equals(null);

    /// <summary>Captures the actual setter exception rather than the reflection wrapper.</summary>
    /// <param name="property">The metric property.</param>
    /// <param name="face">The instance to mutate.</param>
    /// <param name="value">The proposed metric.</param>
    /// <returns>The setter's exception, or null.</returns>
    private static Exception? CaptureSetter(PropertyInfo property, FamilyTypeface face, double value)
    {
        try
        {
            property.SetValue(face, value);
            return null;
        }
        catch (TargetInvocationException error)
        {
            return error.InnerException;
        }
    }

    /// <summary>Invokes the actual explicit interface method using pinned managed buffers.</summary>
    /// <param name="face">The device font to measure.</param>
    /// <param name="text">The character codes to measure.</param>
    /// <param name="emSize">The font size used for the advances.</param>
    /// <returns>The computed advance widths.</returns>
    private static unsafe int[] Measure(FamilyTypeface face, string text, double emSize)
    {
        var method = typeof(FamilyTypeface).GetMethod(
            "MS.Internal.FontFace.IDeviceFont.GetAdvanceWidths",
            ExplicitFlags)!;
        var measure = method.CreateDelegate<AdvanceWidths>(face);
        var advances = new int[text.Length];
        fixed (char* characters = text)
        fixed (int* output = advances)
        {
            measure(characters, text.Length, emSize, output);
        }

        return advances;
    }

    /// <summary>Exercises the canonical public derivation contract.</summary>
    private sealed class DerivedTypeface : FamilyTypeface;
}

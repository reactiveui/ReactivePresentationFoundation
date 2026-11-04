// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Checks profile-backed colors against real ICC profiles.</summary>
public sealed class ColorProfileTests
{
    /// <summary>The sRGB profile fixture.</summary>
    private const string SrgbProfile = "sRGB-v2-nano.icc";

    /// <summary>The Adobe-compatible profile fixture.</summary>
    private const string AdobeProfile = "AdobeCompat-v2.icc";

    /// <summary>The half-opacity and red-channel sample.</summary>
    private const float Half = 0.5F;

    /// <summary>The green-channel sample.</summary>
    private const float Quarter = 0.25F;

    /// <summary>The blue-channel sample.</summary>
    private const float ThreeQuarters = 0.75F;

    /// <summary>The alpha byte produced when a color is created with half opacity.</summary>
    private const byte CreatedHalfAlpha = 128;

    /// <summary>The alpha byte produced when half opacity is assigned to a color.</summary>
    private const byte AssignedHalfAlpha = 127;

    /// <summary>The expected sample channels.</summary>
    private static readonly float[] SampleChannels = [Half, Quarter, ThreeQuarters];

    /// <summary>The expected result of adding the two sample channel sets.</summary>
    private static readonly float[] SumChannels = [ThreeQuarters, Half, 1F];

    /// <summary>Windows transforms the fixture samples to the WPF reference RGB bytes.</summary>
    /// <param name="profile">The ICC fixture.</param>
    /// <param name="red">The red byte.</param>
    /// <param name="green">The green byte.</param>
    /// <param name="blue">The blue byte.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SrgbProfile, 128, 64, 191)]
    [Arguments(AdobeProfile, 146, 61, 196)]
    public async Task FromValuesWindowsTransformMatchesWpf(string profile, byte red, byte green, byte blue)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var color = Color.FromValues([Half, Quarter, ThreeQuarters], ProfileUri(profile));
        await Assert.That(color.R).IsEqualTo(red);
        await Assert.That(color.G).IsEqualTo(green);
        await Assert.That(color.B).IsEqualTo(blue);
    }

    /// <summary>Factories retain profile identity and protect both native arrays from mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoriesPreserveProfileAndCopyNativeValues()
    {
        var uri = ProfileUri(SrgbProfile);
        float[] values = [Half, Quarter, ThreeQuarters];
        var color = Color.FromAValues(Half, values, uri);
        var opaque = Color.FromValues(values, uri);
        values[0] = 0;
        var returned = color.GetNativeColorValues();
        returned[1] = 0;
        var native = color.GetNativeColorValues();

        await Assert.That(color.ColorContext.ProfileUri).IsEqualTo(uri);
        await Assert.That(native[0]).IsEqualTo(Half);
        await Assert.That(native[1]).IsEqualTo(Quarter);
        await Assert.That(native[2]).IsEqualTo(ThreeQuarters);
        await Assert.That(opaque.GetNativeColorValues()).IsEquivalentTo(SampleChannels);
        await Assert.That(color.ScA).IsEqualTo(Half);
        await Assert.That(color.A).IsEqualTo(CreatedHalfAlpha);
        await Assert.That(opaque.ScA).IsEqualTo(1F);
        color.ScA = Half;
        await Assert.That(color.A).IsEqualTo(AssignedHalfAlpha);
    }

    /// <summary>Profile channels cannot be replaced via the ordinary RGB setters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChannelSettersWithProfileThrow()
    {
        var color = Color.FromValues([Half, Quarter, ThreeQuarters], ProfileUri(SrgbProfile));
        await Assert.That(() => color.R = 0).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => color.ScR = 0).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Contexts compare equal for matching headers and differ for distinct fixtures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorContextsCompareHeaders()
    {
        var first = new ColorContext(ProfileUri(SrgbProfile));
        var copy = new ColorContext(ProfileUri(SrgbProfile));
        var different = new ColorContext(ProfileUri(AdobeProfile));
        await Assert.That(first == copy).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(copy.GetHashCode());
        await Assert.That(first == different).IsFalse();
    }

    /// <summary>Color comparison uses the native channels while arithmetic requires a matching profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityAndAdditionRespectNativeValuesAndProfiles()
    {
        var srgb = Color.FromAValues(Half, [Half, Quarter, ThreeQuarters], ProfileUri(SrgbProfile));
        var adobe = Color.FromAValues(Half, [Half, Quarter, ThreeQuarters], ProfileUri(AdobeProfile));
        var sameProfile = Color.FromAValues(Half, [Quarter, Quarter, Quarter], ProfileUri(SrgbProfile));

        await Assert.That(srgb == adobe).IsTrue();
        await Assert.That(() => srgb + adobe).ThrowsExactly<ArgumentException>();
        var sum = srgb + sameProfile;
        await Assert.That(sum.GetNativeColorValues()).IsEquivalentTo(SumChannels);
        await Assert.That(sum.ColorContext.ProfileUri).IsEqualTo(ProfileUri(SrgbProfile));
    }

    /// <summary>Clamp affects display channels without overwriting profile-native values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClampPreservesNativeValues()
    {
        float[] values = [-Half, Half, 2F];
        var color = Color.FromValues(values, ProfileUri(SrgbProfile));
        color.Clamp();
        await Assert.That(color.GetNativeColorValues()).IsEquivalentTo(values);
    }

    /// <summary>RGB profiles reject null or incorrectly sized native arrays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoriesRejectInvalidNativeValues()
    {
        var uri = ProfileUri(SrgbProfile);
        await Assert.That(() => Color.FromValues(null!, uri)).Throws<ArgumentException>();
        await Assert.That(() => Color.FromAValues(Half, [Half, Quarter], uri)).Throws<ArgumentException>();
        await Assert.That(() => Color.FromValues([Half, Quarter, ThreeQuarters, 1F], uri)).Throws<ArgumentException>();
    }

    /// <summary>Conversion uses the profile and preserves alpha and native channels through text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextColorRoundTripsWithInvariantCulture()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var uri = ProfileUri(SrgbProfile);
        var converter = new ColorConverter();
        var source = Color.FromAValues(Half, [Half, Quarter, ThreeQuarters], uri);
        var text = source.ToString(culture);
        var parsed = (Color)converter.ConvertFrom(null, culture, text)!;

        await Assert.That(text.StartsWith("ContextColor ", StringComparison.Ordinal)).IsTrue();
        await Assert.That(parsed.ColorContext.ProfileUri).IsEqualTo(uri);
        await Assert.That(parsed.ScA).IsEqualTo(Half);
        await Assert.That(parsed.GetNativeColorValues()).IsEquivalentTo(SampleChannels);
    }

    /// <summary>WPF counts comma decimal separators as channel delimiters when parsing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextColorFrenchFormattingFailsToParse()
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var source = Color.FromAValues(Half, [Half, Quarter, ThreeQuarters], ProfileUri(SrgbProfile));
        var converter = new ColorConverter();
        await Assert.That(() => converter.ConvertFrom(null, culture, source.ToString(culture))).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Relative profile references resolve against the type descriptor's URI context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextColorResolvesRelativeProfileWithUriContext()
    {
        var converter = new ColorConverter();
        var context = new ProfileDescriptorContext(new Uri(AppContext.BaseDirectory));
        var color = (Color)converter.ConvertFrom(context, CultureInfo.InvariantCulture, $"ContextColor {SrgbProfile} 0.5,0.5,0.25,0.75")!;
        await Assert.That(color.ColorContext.ProfileUri).IsEqualTo(ProfileUri(SrgbProfile));
        await Assert.That(color.ScA).IsEqualTo(Half);
        await Assert.That(color.GetNativeColorValues()).IsEquivalentTo(SampleChannels);
    }

    /// <summary>Relative profiles without an IUriContext service remain relative and are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextColorRelativeUriRequiresUriContext()
    {
        var converter = new ColorConverter();
        var context = new ProfileDescriptorContext(new Uri(AppContext.BaseDirectory), provideUriService: false);
        const string text = $"ContextColor {SrgbProfile} 0.5,0.5,0.25,0.75";
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, text)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => converter.ConvertFrom(context, CultureInfo.InvariantCulture, text)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Creates an absolute URI to a copied profile fixture.</summary>
    /// <param name="name">The fixture file name.</param>
    /// <returns>The absolute profile URI.</returns>
    private static Uri ProfileUri(string name) => new(Path.Combine(AppContext.BaseDirectory, name));

    /// <summary>Supplies the base URI service used by the color converter.</summary>
    /// <param name="baseUri">The base URI for relative profile references.</param>
    /// <param name="provideUriService">Whether the URI service is available.</param>
    private sealed class ProfileDescriptorContext(Uri baseUri, bool provideUriService = true) : ITypeDescriptorContext, IUriContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public Uri BaseUri { get; set; } = baseUri;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => provideUriService && serviceType == typeof(IUriContext) ? this : null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the color profile context, the read-only font family map collection, and the shader effect's properties, cloning, and freezing.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Readability", "SST1471", Justification = "The checks use literal values that document the expected results.")]
public sealed class MediaContextAndShaderTests
{
    /// <summary>A padding value the checks set.</summary>
    private const double Padding = 2.5;

    /// <summary>A negative padding, which no shader effect accepts.</summary>
    private const double NegativePadding = -1;

    /// <summary>A register index the checks set.</summary>
    private const int RegisterIndex = 3;

    /// <summary>The default register index of a shader effect.</summary>
    private const int NoRegisterIndex = -1;

    /// <summary>The size of an ICC profile header.</summary>
    private const int ProfileHeaderSize = 128;

    /// <summary>The offset of the signature in an ICC profile header.</summary>
    private const int SignatureOffset = 36;

    /// <summary>The signature that an ICC profile header holds.</summary>
    private const uint IccSignature = 0x61637370;

    /// <summary>A color profile loaded from a file keeps its URI and opens to the same bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorContextLoadsItsProfileFromAUri()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            var profileBytes = CreateProfileBytes();
            await File.WriteAllBytesAsync(path, profileBytes);
            var expected = new Uri(path);
            var context = new ColorContext(expected);

            await Assert.That(context.ProfileUri).IsEqualTo(expected);
            await using var stream = context.OpenProfileStream();
            await using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            await Assert.That(copy.ToArray()).IsEquivalentTo(profileBytes);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A color context rejects a null URI, and a profile that does not exist cannot be loaded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorContextRejectsMissingProfiles()
    {
        await Assert.That(static () => new ColorContext((Uri)null!)).Throws<ArgumentNullException>();
        var missing = new Uri(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        await Assert.That(() => new ColorContext(missing)).Throws<FileNotFoundException>();
    }

    /// <summary>Color contexts compare the profile header independently of the source URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorContextsCompareByProfile()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var other = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            var profileBytes = CreateProfileBytes();
            await File.WriteAllBytesAsync(path, profileBytes);
            await File.WriteAllBytesAsync(other, profileBytes);
            var first = new ColorContext(new Uri(path));
            var same = new ColorContext(new Uri(other));
            var changedBytes = (byte[])profileBytes.Clone();
            changedBytes[48] ^= 1;
            await File.WriteAllBytesAsync(other, changedBytes);
            var different = new ColorContext(new Uri(other));

            await Assert.That(first.Equals(same)).IsTrue();
            await Assert.That(first.GetHashCode()).IsEqualTo(same.GetHashCode());
            await Assert.That(first == same).IsTrue();
            await Assert.That(first.Equals(different)).IsFalse();
            await Assert.That(first != different).IsTrue();
        }
        finally
        {
            File.Delete(path);
            File.Delete(other);
        }
    }

    /// <summary>A color context made from a pixel format names a profile, and two such contexts are equal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelFormatColorContextNamesAProfile()
    {
        var first = new ColorContext(PixelFormats.Bgr32);
        var second = new ColorContext(PixelFormats.Bgr32);

        await Assert.That(first.ProfileUri).IsNotNull();
        await Assert.That(first.Equals(second)).IsTrue();
    }

    /// <summary>The font family map collection is read-only, holds no maps, and refuses every change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontFamilyMapCollectionIsReadOnly()
    {
        var constructor = typeof(FontFamilyMapCollection).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, Type.EmptyTypes);
        var maps = (FontFamilyMapCollection)constructor!.Invoke([]);
        var list = (IList)maps;

        await Assert.That(maps.Count).IsEqualTo(0);
        await Assert.That(maps.IsReadOnly).IsTrue();
        await Assert.That(list.IsFixedSize).IsTrue();
        await Assert.That(maps.Contains(null!)).IsFalse();
        await Assert.That(() => maps.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => maps.Add(new())).Throws<NotSupportedException>();
        await Assert.That(() => maps.Insert(0, new())).Throws<NotSupportedException>();
        await Assert.That(() => maps.Clear()).Throws<NotSupportedException>();
        await Assert.That(() => maps.Remove(new())).Throws<NotSupportedException>();
    }

    /// <summary>A shader effect has its defaults, keeps its values when cloned, and refuses changes once it is frozen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderEffectHasDefaultsAndKeepsItsValuesWhenCloned()
    {
        var effect = new TestShaderEffect();
        await Assert.That(effect.Register).IsEqualTo(NoRegisterIndex);
        await Assert.That(effect.Left).IsEqualTo(0);
        await Assert.That(effect.Shader).IsNull();

        effect.Register = RegisterIndex;
        effect.Left = Padding;
        var clone = effect.Clone();
        await Assert.That(clone.Register).IsEqualTo(RegisterIndex);
        await Assert.That(clone.Left).IsEqualTo(Padding);
        await Assert.That(clone.IsFrozen).IsFalse();

        var frozen = effect.Clone();
        frozen.Freeze();
        await Assert.That(() => frozen.Register = RegisterIndex).Throws<InvalidOperationException>();
        await Assert.That(() => frozen.Left = Padding).Throws<InvalidOperationException>();
    }

    /// <summary>A shader effect rejects a negative padding, but accepts not-a-number as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderEffectPaddingRejectsNegativeValues()
    {
        var effect = new TestShaderEffect();
        await Assert.That(() => effect.Left = NegativePadding).Throws<ArgumentOutOfRangeException>();

        effect.Left = double.NaN;
        await Assert.That(double.IsNaN(effect.Left)).IsTrue();
    }

    /// <summary>A sampler input accepts no value, the implicit input, or an image brush, and refuses a solid color brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderEffectSamplerInputsAreChecked()
    {
        var effect = new TestShaderEffect { Input = null! };
        effect.Input = Effect.ImplicitInput;
        effect.Input = new ImageBrush();
        await Assert.That(() => effect.Input = new SolidColorBrush(Colors.Red)).Throws<ArgumentException>();
    }

    /// <summary>The standard profile opens as an ICC profile whose header size matches the bytes read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StandardProfileIsAnIccProfile()
    {
        var context = new ColorContext(PixelFormats.Bgr32);
        await using var stream = context.OpenProfileStream();
        await using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        var bytes = copy.ToArray();

        await Assert.That(bytes.Length).IsGreaterThan(ProfileHeaderSize);
        await Assert.That(BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(0))).IsEqualTo((uint)bytes.Length);
        await Assert.That(BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(SignatureOffset))).IsEqualTo(IccSignature);
    }

    /// <summary>Creates valid ICC profile bytes from the standard color context.</summary>
    /// <returns>An independent copy of the standard profile.</returns>
    private static byte[] CreateProfileBytes()
    {
        using var source = new ColorContext(PixelFormats.Bgr32).OpenProfileStream();
        using var copy = new MemoryStream();
        source.CopyTo(copy);
        return copy.ToArray();
    }

    /// <summary>A shader effect that a test derives from, which exposes the protected shader members.</summary>
    private sealed class TestShaderEffect : ShaderEffect
    {
        /// <summary>Identifies the Input sampler property.</summary>
        public static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty(
            nameof(Input),
            typeof(TestShaderEffect),
            0);

        /// <summary>Gets or sets the sampler input.</summary>
        public Brush Input
        {
            get => (Brush)GetValue(InputProperty);
            set => SetValue(InputProperty, value);
        }

        /// <summary>Gets or sets the derivative register index.</summary>
        public int Register
        {
            get => DdxUvDdyUvRegisterIndex;
            set => DdxUvDdyUvRegisterIndex = value;
        }

        /// <summary>Gets or sets the left padding.</summary>
        public double Left
        {
            get => PaddingLeft;
            set => PaddingLeft = value;
        }

        /// <summary>Gets or sets the pixel shader.</summary>
        public PixelShader Shader
        {
            get => PixelShader;
            set => PixelShader = value;
        }

        /// <summary>Creates a copy of this test effect.</summary>
        /// <returns>The copy.</returns>
        public new TestShaderEffect Clone() => (TestShaderEffect)base.Clone();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that a pixel shader effect runs over the rendered content of an element and changes the pixels.</summary>
public sealed class ShaderEffectRenderingTests
{
    /// <summary>The left and top of the test square.</summary>
    private const int Origin = 24;

    /// <summary>The edge of the test square.</summary>
    private const int Extent = 16;

    /// <summary>The middle of the square.</summary>
    private const int Middle = Origin + (Extent / 2);

    /// <summary>The alpha the derivative register gives, which is the size of a texel of the sixteen pixel square.</summary>
    private const int TexelAlpha = 16;

    /// <summary>The alpha of a half transparent pixel.</summary>
    private const int HalfAlpha = 128;

    /// <summary>The inset from an edge of the square for a sample.</summary>
    private const int Inset = 2;

    /// <summary>Half the left and top of the test square.</summary>
    private const int HalfOrigin = Origin / 2;

    /// <summary>Half the edge of the test square.</summary>
    private const int HalfExtent = Extent / 2;

    /// <summary>The distance inside the padding that a sample is taken.</summary>
    private const int PaddingInset = 4;

    /// <summary>The distance outside the padding that a sample is taken.</summary>
    private const int PaddingOutside = 10;

    /// <summary>The padding the padding test uses.</summary>
    private const double Padding = 8;

    /// <summary>The permitted channel rounding error.</summary>
    private const int Tolerance = 2;

    /// <summary>The ps_2_0 version token.</summary>
    private const uint Version = 0xFFFF0200;

    /// <summary>The end token.</summary>
    private const uint End = 0x0000FFFF;

    /// <summary>The half opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The scale of the transform test.</summary>
    private const double Scale = 2;

    /// <summary>A quarter blend weight.</summary>
    private const double QuarterWeight = 0.25;

    /// <summary>The red channel of the tint colour.</summary>
    private const byte TintRed = 255;

    /// <summary>The green channel of the tint colour.</summary>
    private const byte TintGreen = 128;

    /// <summary>The compiled tokens of dcl t0.xy.</summary>
    private static readonly uint[] DeclareCoordinate = [0x0200001F, 0x80000000, 0xB0030000];

    /// <summary>The compiled tokens of dcl_2d s0 and dcl_2d s1.</summary>
    private static readonly uint[] DeclareSamplers = [0x0200001F, 0x90000000, 0xA00F0800, 0x0200001F, 0x90000000, 0xA00F0801];

    /// <summary>The compiled tokens of texld r0, t0, s0.</summary>
    private static readonly uint[] LoadInput = [0x03000042, 0x800F0000, 0xB0E40000, 0xA0E40800];

    /// <summary>The compiled tokens of texld r1, t0, s1.</summary>
    private static readonly uint[] LoadSecond = [0x03000042, 0x800F0001, 0xB0E40000, 0xA0E40801];

    /// <summary>The compiled tokens of mov oC0, r0.</summary>
    private static readonly uint[] WriteResult = [0x02000001, 0x800F0800, 0x80E40000];

    /// <summary>The compiled tokens of mov oC0, c0.</summary>
    private static readonly uint[] WriteConstant = [0x02000001, 0x800F0800, 0xA0E40000];

    /// <summary>A shader that returns its input.</summary>
    private static readonly uint[] PassThrough = [Version, .. DeclareCoordinate, .. DeclareSamplers, .. LoadInput, .. WriteResult, End];

    /// <summary>A shader that swaps red and blue: texld r0, t0, s0; mov r1, r0.zyxw; mov oC0, r1.</summary>
    private static readonly uint[] SwapRedBlue =
        [Version, .. DeclareCoordinate, .. DeclareSamplers, .. LoadInput, 0x02000001, 0x800F0001, 0x80C60000, 0x02000001, 0x800F0800, 0x80E40001, End];

    /// <summary>A shader that multiplies its input by the constant c0: mul r0, r0, c0.</summary>
    private static readonly uint[] MultiplyByConstant =
        [Version, .. DeclareCoordinate, .. DeclareSamplers, .. LoadInput, 0x03000005, 0x800F0000, 0x80E40000, 0xA0E40000, .. WriteResult, End];

    /// <summary>A shader that blends its input with the second sampler by c0: lrp r0, c0, r0, r1.</summary>
    private static readonly uint[] BlendTwoInputs =
        [Version, .. DeclareCoordinate, .. DeclareSamplers, .. LoadInput, .. LoadSecond, 0x04000012, 0x800F0000, 0xA0E40000, 0x80E40000, 0x80E40001, .. WriteResult, End];

    /// <summary>A shader that discards the left half: add r1, t0, c0; texkill r1; texld r0, t0, s0; mov oC0, r0.</summary>
    private static readonly uint[] DiscardLeftHalf =
        [Version, .. DeclareCoordinate, .. DeclareSamplers, 0x03000002, 0x800F0001, 0xB0E40000, 0xA0E40000, 0x01000041, 0x800F0001, .. LoadInput, .. WriteResult, End];

    /// <summary>A shader that writes the constant c1: mov oC0, c1.</summary>
    private static readonly uint[] WriteSecondConstant = [Version, 0x02000001, 0x800F0800, 0xA0E40001, End];

    /// <summary>A shader that writes the constant c0: mov oC0, c0.</summary>
    private static readonly uint[] WriteFirstConstant = [Version, .. WriteConstant, End];

    /// <summary>A pixel shader that is not valid: it has the pixel shader version and then an unknown opcode.</summary>
    private static readonly uint[] NotAShader = [Version, 0x0100003F, End];

    /// <summary>A shader that returns its input does not change the rendered pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PassThroughShaderKeepsThePixels()
    {
        var plain = RenderTestSurface.Rectangle(Brushes.Green, new(Origin, Origin, Extent, Extent));
        var shaded = RenderTestSurface.Rectangle(Brushes.Green, new(Origin, Origin, Extent, Extent));
        shaded.Effect = new TestEffect(PassThrough);
        using var expected = RenderTestSurface.Render(plain);
        using var actual = RenderTestSurface.Render(shaded);
        await Assert.That(MaximumDifference(expected, actual)).IsLessThanOrEqualTo(Tolerance);
    }

    /// <summary>A shader that swaps red and blue turns a red square blue and leaves the outside transparent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderCanSwapRedAndBlue()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new TestEffect(SwapRedBlue);
        using var bitmap = RenderTestSurface.Render(visual);
        var inside = bitmap.GetPixel(Middle, Middle);
        await Assert.That(inside).IsEqualTo(new(0, 0, byte.MaxValue, byte.MaxValue));
        await Assert.That(bitmap.GetPixel(Origin - Inset, Middle).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>A constant that a dependency property supplies reaches the shader, and changing the property changes the pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstantChangesRerenderTheElement()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.White, new(Origin, Origin, Extent, Extent));
        var effect = new TestEffect(MultiplyByConstant) { Tint = Color.FromRgb(TintRed, TintGreen, 0) };
        visual.Effect = effect;
        using var first = RenderTestSurface.Render(visual);
        await AssertColor(first.GetPixel(Middle, Middle), TintRed, TintGreen, 0);
        effect.Tint = Colors.Blue;
        using var second = RenderTestSurface.Render(visual);
        await AssertColor(second.GetPixel(Middle, Middle), 0, 0, byte.MaxValue);
    }

    /// <summary>A shader blends the element with a second input that a visual brush supplies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderCanBlendASamplerBrush()
    {
        var blue = RenderTestSurface.Rectangle(Brushes.Blue, new(0, 0, Extent, Extent));
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new TestEffect(BlendTwoInputs) { Weight = QuarterWeight, BlendInput = new VisualBrush(blue) };
        using var bitmap = RenderTestSurface.Render(visual);
        var pixel = bitmap.GetPixel(Middle, Middle);
        await AssertColor(pixel, (byte)(byte.MaxValue * QuarterWeight), 0, (byte)(byte.MaxValue * (1 - QuarterWeight)));
    }

    /// <summary>Checks the full surface for the SDK-compiled two-sampler blend across the supported profiles.</summary>
    /// <param name="profile">The shader profile encoded in the version word.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Version)]
    [Arguments(0xFFFF0201U)]
    [Arguments(0xFFFF0300U)]
    public async Task CompiledBlendReadsBothSamplers(uint profile)
    {
        // fxc compiles lerp(tex2D(s1, uv), tex2D(s0, uv), c0) to lrp for model two
        // and to add and mad with a declared TEXCOORD input for model three.
        uint[] tokens = profile == 0xFFFF0300U
            ? [
                profile, 0x0200001F, 0x80000005, 0x90030000, .. DeclareSamplers,
                0x03000042, 0x800F0000, 0x90E40000, 0xA0E40800,
                0x03000042, 0x800F0001, 0x90E40000, 0xA0E40801,
                0x03000002, 0x800F0000, 0x80E40000, 0x81E40001,
                0x04000004, 0x800F0800, 0xA0E40000, 0x80E40000, 0x80E40001, End,
            ]
            : [
                profile, .. DeclareCoordinate, .. DeclareSamplers,
                0x03000042, 0x800F0000, 0xB0E40000, 0xA0E40801,
                0x03000042, 0x800F0001, 0xB0E40000, 0xA0E40800,
                0x04000012, 0x800F0002, 0xA0E40000, 0x80E40001, 0x80E40000,
                0x02000001, 0x800F0800, 0x80E40002, End,
            ];
        const double Dpi = 96;
        const byte BlendedRed = 64;
        const byte BlendedBlue = 191;
        byte[] blue = [byte.MaxValue, 0, 0, byte.MaxValue];
        var source = System.Windows.Media.Imaging.BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, blue, blue.Length);
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new TestEffect(tokens) { Weight = QuarterWeight, BlendInput = new ImageBrush(source) };
        using var bitmap = RenderTestSurface.Render(visual);
        var expected = new SKColor(BlendedRed, 0, BlendedBlue, byte.MaxValue);
        for (var y = Origin; y < Origin + Extent; y++)
        {
            for (var x = Origin; x < Origin + Extent; x++)
            {
                await Assert.That(bitmap.GetPixel(x, y)).IsEqualTo(expected);
            }
        }
    }

    /// <summary>Padding makes the shader run over a larger area, so that it can draw around the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaddingExtendsTheShaderOutput()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        var effect = new TestEffect(WriteFirstConstant) { Tint = Colors.Blue };
        effect.SetPadding(Padding);
        visual.Effect = effect;
        using var bitmap = RenderTestSurface.Render(visual);
        await AssertColor(bitmap.GetPixel(Origin - PaddingInset, Middle), 0, 0, byte.MaxValue);
        await AssertColor(bitmap.GetPixel(Origin + Extent + PaddingInset, Middle), 0, 0, byte.MaxValue);
        await Assert.That(bitmap.GetPixel(Origin - PaddingOutside, Middle).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>A discarded pixel is transparent, so a shader can cut the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DiscardedPixelsAreTransparent()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Green, new(Origin, Origin, Extent, Extent));
        visual.Effect = new TestEffect(DiscardLeftHalf) { Offset = new(-HalfOpacity, 0, 0) };
        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(bitmap.GetPixel(Origin + Inset, Middle).Alpha).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel(Origin + Extent - Inset, Middle).Alpha).IsEqualTo(byte.MaxValue);
    }

    /// <summary>The derivative register receives the size of a texel in texture coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivativeRegisterReceivesTheTexelSize()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        var effect = new TestEffect(WriteSecondConstant);
        effect.SetDerivativeRegister(1);
        visual.Effect = effect;
        using var bitmap = RenderTestSurface.Render(visual);
        var pixel = bitmap.GetPixel(Middle, Middle);
        await Assert.That(Math.Abs(pixel.Alpha - TexelAlpha)).IsLessThanOrEqualTo(1);
    }

    /// <summary>A shader that requires hardware rendering leaves the content unchanged, as WPF does without hardware.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HardwareOnlyShaderLeavesTheContentUnchanged()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        var effect = new TestEffect(SwapRedBlue);
        effect.ConfigureShader(static shader => shader.ShaderRenderMode = ShaderRenderMode.HardwareOnly);
        visual.Effect = effect;
        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(bitmap.GetPixel(Middle, Middle)).IsEqualTo(new(byte.MaxValue, 0, 0, byte.MaxValue));
    }

    /// <summary>A shader that is not valid raises the invalid shader event and leaves the content unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidShaderRaisesTheEventAndLeavesTheContentUnchanged()
    {
        var raised = 0;
        EventHandler handler = (_, _) => Interlocked.Increment(ref raised);
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new TestEffect(NotAShader);
        PixelShader.InvalidPixelShaderEncountered += handler;
        try
        {
            using var first = RenderTestSurface.Render(visual);
            using var second = RenderTestSurface.Render(visual);
            await Assert.That(first.GetPixel(Middle, Middle)).IsEqualTo(new(byte.MaxValue, 0, 0, byte.MaxValue));
            await Assert.That(second.GetPixel(Middle, Middle)).IsEqualTo(new(byte.MaxValue, 0, 0, byte.MaxValue));
        }
        finally
        {
            PixelShader.InvalidPixelShaderEncountered -= handler;
        }

        await Assert.That(raised).IsEqualTo(1);
    }

    /// <summary>The shader runs at the device resolution, so a scaled element stays as sharp as the scale makes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderRunsAtDeviceResolution()
    {
        var plain = RenderTestSurface.Rectangle(Brushes.Green, new(HalfOrigin, HalfOrigin, HalfExtent, HalfExtent));
        var shaded = RenderTestSurface.Rectangle(Brushes.Green, new(HalfOrigin, HalfOrigin, HalfExtent, HalfExtent));
        plain.Transform = new ScaleTransform(Scale, Scale);
        shaded.Transform = new ScaleTransform(Scale, Scale);
        shaded.Effect = new TestEffect(PassThrough);
        using var expected = RenderTestSurface.Render(plain);
        using var actual = RenderTestSurface.Render(shaded);
        await Assert.That(MaximumDifference(expected, actual)).IsLessThanOrEqualTo(Tolerance);
    }

    /// <summary>The effect applies before the opacity of the element, so the result fades as a whole.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderAppliesBeforeOpacity()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin, Origin, Extent, Extent));
        visual.Effect = new TestEffect(SwapRedBlue);
        visual.Opacity = HalfOpacity;
        using var bitmap = RenderTestSurface.Render(visual);
        var pixel = bitmap.GetPixel(Middle, Middle);
        await Assert.That(pixel.Blue).IsGreaterThan((byte)(byte.MaxValue - Tolerance));
        await Assert.That(pixel.Red).IsLessThan((byte)Tolerance);
        await Assert.That(Math.Abs(pixel.Alpha - HalfAlpha)).IsLessThanOrEqualTo(Tolerance);
    }

    /// <summary>Native WPF software rendering preserves fractional coverage through an identity shader.</summary>
    /// <param name="offset">The fractional origin.</param>
    /// <param name="cornerAlpha">Native WPF corner coverage.</param>
    /// <param name="edgeAlpha">Native WPF edge coverage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0D, 255, 255)]
    [Arguments(0.25D, 143, 191)]
    [Arguments(0.5D, 64, 128)]
    public async Task IdentityShaderPreservesNativeFractionalCoverage(double offset, int cornerAlpha, int edgeAlpha)
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Red, new(Origin + offset, Origin + offset, Extent, Extent));
        visual.Effect = new TestEffect(PassThrough);
        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(Math.Abs(bitmap.GetPixel(Origin, Origin).Alpha - cornerAlpha)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Math.Abs(bitmap.GetPixel(Middle, Origin).Alpha - edgeAlpha)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(bitmap.GetPixel(Middle, Middle).Red).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Compares two bitmaps channel by channel.</summary>
    /// <param name="left">The first bitmap.</param>
    /// <param name="right">The second bitmap.</param>
    /// <returns>The largest difference of a channel.</returns>
    private static int MaximumDifference(SKBitmap left, SKBitmap right)
    {
        var a = left.Bytes;
        var b = right.Bytes;
        var largest = 0;
        for (var i = 0; i < a.Length; i++)
        {
            largest = Math.Max(largest, Math.Abs(a[i] - b[i]));
        }

        return largest;
    }

    /// <summary>Checks the colour channels of a pixel within the tolerance.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <param name="red">The expected red.</param>
    /// <param name="green">The expected green.</param>
    /// <param name="blue">The expected blue.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertColor(SKColor pixel, byte red, byte green, byte blue)
    {
        await Assert.That(Math.Abs(pixel.Red - red)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Math.Abs(pixel.Green - green)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Math.Abs(pixel.Blue - blue)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(pixel.Alpha).IsEqualTo(byte.MaxValue);
    }

    /// <summary>A shader effect with two sampler inputs and constants, which a test gives the compiled shader to run.</summary>
    private sealed class TestEffect : ShaderEffect
    {
        /// <summary>Identifies the Input sampler property.</summary>
        public static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty(nameof(Input), typeof(TestEffect), 0);

        /// <summary>Identifies the BlendInput sampler property.</summary>
        public static readonly DependencyProperty BlendInputProperty = RegisterPixelShaderSamplerProperty(nameof(BlendInput), typeof(TestEffect), 1);

        /// <summary>Identifies the Tint property, which is stored in the first float register.</summary>
        public static readonly DependencyProperty TintProperty = DependencyProperty.Register(
            nameof(Tint),
            typeof(Color),
            typeof(TestEffect),
            new(Colors.White, PixelShaderConstantCallback(0)));

        /// <summary>Identifies the Weight property, which is stored in the first float register.</summary>
        public static readonly DependencyProperty WeightProperty = DependencyProperty.Register(
            nameof(Weight),
            typeof(double),
            typeof(TestEffect),
            new(1D, PixelShaderConstantCallback(0)));

        /// <summary>Identifies the Offset property, which is stored in the first float register.</summary>
        public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
            nameof(Offset),
            typeof(Point3D),
            typeof(TestEffect),
            new(default(Point3D), PixelShaderConstantCallback(0)));

        /// <summary>Initializes a new instance of the <see cref="TestEffect"/> class.</summary>
        /// <param name="tokens">The compiled shader tokens.</param>
        public TestEffect(uint[] tokens)
        {
            PixelShader = CreateShader(tokens);
            UpdateShaderValue(InputProperty);
            UpdateShaderValue(TintProperty);
        }

        /// <summary>Gets or sets the element input.</summary>
        public Brush Input
        {
            get => (Brush)GetValue(InputProperty);
            set => SetValue(InputProperty, value);
        }

        /// <summary>Gets or sets the second input.</summary>
        public Brush BlendInput
        {
            get => (Brush)GetValue(BlendInputProperty);
            set => SetValue(BlendInputProperty, value);
        }

        /// <summary>Gets or sets the tint colour.</summary>
        public Color Tint
        {
            get => (Color)GetValue(TintProperty);
            set => SetValue(TintProperty, value);
        }

        /// <summary>Gets or sets the blend weight, which fills every component of the register.</summary>
        public double Weight
        {
            get => (double)GetValue(WeightProperty);
            set => SetValue(WeightProperty, value);
        }

        /// <summary>Gets or sets the offset, which fills the first three components of the register.</summary>
        public Point3D Offset
        {
            get => (Point3D)GetValue(OffsetProperty);
            set => SetValue(OffsetProperty, value);
        }

        /// <summary>Sets the padding on every side.</summary>
        /// <param name="padding">The padding.</param>
        public void SetPadding(double padding)
        {
            PaddingLeft = padding;
            PaddingRight = padding;
            PaddingTop = padding;
            PaddingBottom = padding;
        }

        /// <summary>Sets the register that receives the derivatives of the texture coordinates.</summary>
        /// <param name="register">The register.</param>
        public void SetDerivativeRegister(int register) => DdxUvDdyUvRegisterIndex = register;

        /// <summary>Changes the pixel shader of the effect.</summary>
        /// <param name="configure">The change.</param>
        public void ConfigureShader(Action<PixelShader> configure) => configure(PixelShader);

        /// <summary>Creates a pixel shader from compiled tokens.</summary>
        /// <param name="tokens">The tokens.</param>
        /// <returns>The shader.</returns>
        private static PixelShader CreateShader(uint[] tokens)
        {
            var bytes = new byte[tokens.Length * sizeof(uint)];
            for (var i = 0; i < tokens.Length; i++)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * sizeof(uint)), tokens[i]);
            }

            var shader = new PixelShader();
            using var stream = new MemoryStream(bytes);
            shader.SetStreamSource(stream);
            return shader;
        }
    }
}

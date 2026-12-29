// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using RPF.Presentation.Shaders;

namespace RPF.Media.Tests;

/// <summary>Checks that the properties of a shader effect reach the registers of its pixel shader as WPF defines.</summary>
public sealed class ShaderEffectRegisterTests
{
    /// <summary>The register of the double property.</summary>
    private const int DoubleRegister = 0;

    /// <summary>The register of the float property.</summary>
    private const int FloatRegister = 1;

    /// <summary>The register of the colour property.</summary>
    private const int ColorRegister = 2;

    /// <summary>The register of the point property.</summary>
    private const int PointRegister = 3;

    /// <summary>The register of the size property.</summary>
    private const int SizeRegister = 4;

    /// <summary>The register of the vector property.</summary>
    private const int VectorRegister = 5;

    /// <summary>The register of the three dimensional point property.</summary>
    private const int Point3DRegister = 6;

    /// <summary>The register of the three dimensional vector property.</summary>
    private const int Vector3DRegister = 7;

    /// <summary>The register of the four dimensional point property.</summary>
    private const int Point4DRegister = 8;

    /// <summary>The register of the integer property.</summary>
    private const int IntRegister = 2;

    /// <summary>The register of the boolean property.</summary>
    private const int BoolRegister = 3;

    /// <summary>A float register that only shader model three has.</summary>
    private const int HighRegister = 100;

    /// <summary>A sampler register that only shader model three has.</summary>
    private const int HighSampler = 4;

    /// <summary>The number of values of a colour channel.</summary>
    private const float ChannelMaximum = 255;

    /// <summary>The number two.</summary>
    private const float Two = 2;

    /// <summary>The number three.</summary>
    private const float Three = 3;

    /// <summary>The number four.</summary>
    private const float Four = 4;

    /// <summary>The number five.</summary>
    private const float Five = 5;

    /// <summary>The number six.</summary>
    private const float Six = 6;

    /// <summary>The number seven.</summary>
    private const float Seven = 7;

    /// <summary>The number eight.</summary>
    private const float Eight = 8;

    /// <summary>The number nine.</summary>
    private const float Nine = 9;

    /// <summary>The number ten.</summary>
    private const float Ten = 10;

    /// <summary>The number eleven.</summary>
    private const float Eleven = 11;

    /// <summary>The number twelve.</summary>
    private const float Twelve = 12;

    /// <summary>The number thirteen.</summary>
    private const float Thirteen = 13;

    /// <summary>The number fourteen.</summary>
    private const float Fourteen = 14;

    /// <summary>The number fifteen.</summary>
    private const float Fifteen = 15;

    /// <summary>The number sixteen.</summary>
    private const float Sixteen = 16;

    /// <summary>The number seventeen.</summary>
    private const float Seventeen = 17;

    /// <summary>One half.</summary>
    private const float Half = 0.5F;

    /// <summary>One quarter.</summary>
    private const float Quarter = 0.25F;

    /// <summary>Three quarters.</summary>
    private const float ThreeQuarters = 0.75F;

    /// <summary>The width of the content in the padding test.</summary>
    private const double ContentWidth = 20;

    /// <summary>The tokens of a ps_2_0 shader that writes constant zero.</summary>
    private static readonly uint[] ModelTwo = [0xFFFF0200, 0x02000001, 0x800F0800, 0xA0E40000, ShaderTokens.End];

    /// <summary>The tokens of a ps_3_0 shader that writes constant zero.</summary>
    private static readonly uint[] ModelThree = [0xFFFF0300, 0x02000001, 0x800F0800, 0xA0E40000, ShaderTokens.End];

    /// <summary>Every float constant type is stored in its register the way WPF stores it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloatConstantTypesFillTheirRegisters()
    {
        var effect = new RegisterEffect
        {
            Scalar = Half,
            Single = Quarter,
            Tint = Color.FromArgb(byte.MaxValue, byte.MaxValue, 0, 0),
            Spot = new(Two, Three),
            Extent = new(Four, Five),
            Direction = new(Six, Seven),
            Position = new(Eight, Nine, Ten),
            Normal = new(Eleven, Twelve, Thirteen),
            Homogeneous = new(Fourteen, Fifteen, Sixteen, Seventeen),
        };

        var floats = effect.ShaderConstants.Floats;
        await Assert.That(floats[DoubleRegister]).IsEqualTo(new(Half));
        await Assert.That(floats[FloatRegister]).IsEqualTo(new(Quarter));
        await Assert.That(floats[ColorRegister]).IsEqualTo(new(1, 0, 0, 1));
        await Assert.That(floats[PointRegister]).IsEqualTo(new(Two, Three, 1, 1));
        await Assert.That(floats[SizeRegister]).IsEqualTo(new(Four, Five, 1, 1));
        await Assert.That(floats[VectorRegister]).IsEqualTo(new(Six, Seven, 1, 1));
        await Assert.That(floats[Point3DRegister]).IsEqualTo(new(Eight, Nine, Ten, 1));
        await Assert.That(floats[Vector3DRegister]).IsEqualTo(new(Eleven, Twelve, Thirteen, 1));
        await Assert.That(floats[Point4DRegister]).IsEqualTo(new(Fourteen, Fifteen, Sixteen, Seventeen));
        await Assert.That(effect.ShaderConstants.FloatSet[DoubleRegister]).IsTrue();
        await Assert.That(effect.ShaderConstants.FloatSet[Point4DRegister + 1]).IsFalse();
    }

    /// <summary>A colour is stored as its channels divided by the number of channel values.</summary>
    /// <param name="red">The red channel.</param>
    /// <param name="green">The green channel.</param>
    /// <param name="blue">The blue channel.</param>
    /// <param name="alpha">The alpha channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((byte)51, (byte)102, (byte)255, (byte)0)]
    [Arguments((byte)10, (byte)20, (byte)30, (byte)255)]
    public async Task ColorChannelsAreDividedByTheirMaximum(byte red, byte green, byte blue, byte alpha)
    {
        var effect = new RegisterEffect { Tint = Color.FromArgb(alpha, red, green, blue) };
        var expected = new Vector4(red / ChannelMaximum, green / ChannelMaximum, blue / ChannelMaximum, alpha / ChannelMaximum);
        await Assert.That(effect.ShaderConstants.Floats[ColorRegister]).IsEqualTo(expected);
    }

    /// <summary>A property that was never set leaves its register unset until UpdateShaderValue stores the default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UpdateShaderValueStoresTheCurrentValue()
    {
        var effect = new RegisterEffect();
        await Assert.That(effect.ShaderConstants.FloatSet[DoubleRegister]).IsFalse();
        effect.Update(RegisterEffect.ScalarProperty);
        await Assert.That(effect.ShaderConstants.FloatSet[DoubleRegister]).IsTrue();
        await Assert.That(effect.ShaderConstants.Floats[DoubleRegister]).IsEqualTo(new(1));
    }

    /// <summary>Integer and boolean registers exist only for a shader model three shader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IntegerAndBooleanRegistersNeedShaderModelThree()
    {
        var effect = new RegisterEffect();
        await Assert.That(() => effect.Count = 1).Throws<InvalidOperationException>();
        await Assert.That(() => effect.Enabled = true).Throws<InvalidOperationException>();
        effect.UseShader(ModelThree);
        effect.Count = -1;
        effect.Enabled = false;
        effect.Enabled = true;
        await Assert.That(effect.ShaderConstants.Ints[IntRegister]).IsEqualTo(new(-1));
        await Assert.That(effect.ShaderConstants.IntSet[IntRegister]).IsTrue();
        await Assert.That(effect.ShaderConstants.Bools[BoolRegister]).IsTrue();
        await Assert.That(effect.ShaderConstants.BoolSet[BoolRegister]).IsTrue();
    }

    /// <summary>Checks the first and last usable registers and both out-of-range indices for each profile.</summary>
    /// <param name="version">The shader version token.</param>
    /// <param name="floatCount">The number of floating-point registers.</param>
    /// <param name="samplerCount">The number of input registers.</param>
    /// <param name="integerCount">The number of integer and boolean registers.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0xFFFF0200U, 32, 4, 0)]
    [Arguments(0xFFFF0201U, 32, 4, 0)]
    [Arguments(0xFFFF0300U, 224, 8, 16)]
    public async Task RegisterBoundariesFollowTheProfile(uint version, int floatCount, int samplerCount, int integerCount)
    {
        var effect = new RegisterEffect();
        effect.UseShader([version, .. ModelTwo.AsSpan(1)]);
        await CheckRegisters(effect, RegisterEffect.ScalarProperty, 1D, floatCount);
        await CheckRegisters(effect, RegisterEffect.SecondProperty, new ImageBrush(), samplerCount);
        await CheckRegisters(effect, RegisterEffect.CountProperty, 1, integerCount);
        await CheckRegisters(effect, RegisterEffect.EnabledProperty, true, integerCount);
    }

    /// <summary>The number of float registers depends on the shader model of the shader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloatRegisterLimitFollowsTheShaderModel()
    {
        var effect = new HighRegisterEffect();
        await Assert.That(() => effect.High = 1).Throws<ArgumentException>();
        effect.UseShader(ModelThree);
        effect.High = Two;
        await Assert.That(effect.ShaderConstants.FloatSet[HighRegister]).IsTrue();
        await Assert.That(() => effect.Beyond = 1).Throws<ArgumentException>();
    }

    /// <summary>Sampler registers beyond the fourth exist only for a shader model three shader, and never beyond the eighth.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SamplerRegisterLimitFollowsTheShaderModel()
    {
        var effect = new HighRegisterEffect();
        await Assert.That(() => effect.HighInput = new ImageBrush()).Throws<ArgumentException>();
        effect.UseShader(ModelThree);
        var brush = new ImageBrush();
        effect.HighInput = brush;
        var found = effect.TryGetSampler(HighSampler, out var stored, out var mode);
        await Assert.That(found).IsTrue();
        await Assert.That(stored).IsSameReferenceAs(brush);
        await Assert.That(mode).IsEqualTo(SamplingMode.NearestNeighbor);
        await Assert.That(() => effect.BeyondInput = new ImageBrush()).Throws<ArgumentException>();
    }

    /// <summary>A shader of model 2.0 cannot replace a shader of model 3.0 while registers of model 3.0 are in use.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaderModelTwoCannotUseModelThreeRegisters()
    {
        var effect = new HighRegisterEffect();
        effect.UseShader(ModelThree);
        effect.High = 1;
        await Assert.That(() => effect.UseShader(ModelTwo)).Throws<InvalidOperationException>();
        var plain = new RegisterEffect();
        plain.UseShader(ModelThree);
        plain.UseShader(ModelTwo);
        await Assert.That(plain.GetShaderExecutor()).IsNotNull();
    }

    /// <summary>Sampler brushes are recorded per register, and an input that is not a brush a shader can sample is refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SamplerBrushesAreRecordedPerRegister()
    {
        var effect = new RegisterEffect();
        var brush = new ImageBrush();
        effect.Second = brush;
        await Assert.That(effect.TryGetSampler(1, out var stored, out var mode)).IsTrue();
        await Assert.That(stored).IsSameReferenceAs(brush);
        await Assert.That(mode).IsEqualTo(SamplingMode.Auto);
        await Assert.That(effect.TryGetSampler(0, out _, out _)).IsFalse();
        await Assert.That(effect.TryGetSampler(-1, out _, out _)).IsFalse();
        await Assert.That(effect.TryGetSampler(ShaderRegisterFile.SamplerCount, out _, out _)).IsFalse();
        await Assert.That(() => effect.Second = new SolidColorBrush(Colors.Red)).Throws<ArgumentException>();
    }

    /// <summary>A clone carries the registers of the effect it copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneCopiesTheRegisters()
    {
        var effect = new RegisterEffect { Scalar = ThreeQuarters };
        effect.Second = new ImageBrush();
        var clone = effect.Clone();
        await Assert.That(clone.ShaderConstants.Floats[DoubleRegister]).IsEqualTo(new(ThreeQuarters));
        await Assert.That(clone.TryGetSampler(1, out var stored, out _)).IsTrue();
        await Assert.That(stored).IsNotNull();
        clone.Scalar = Half;
        await Assert.That(effect.ShaderConstants.Floats[DoubleRegister]).IsEqualTo(new(ThreeQuarters));
    }

    /// <summary>A frozen effect refuses a changed constant.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenEffectRefusesConstantChanges()
    {
        var effect = new RegisterEffect { Scalar = ThreeQuarters };
        effect.Freeze();
        await Assert.That(() => effect.Scalar = Half).Throws<InvalidOperationException>();
    }

    /// <summary>The derivative register holds the size of a texel in texture coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivativeRegisterHoldsTheTexelSize()
    {
        var effect = new RegisterEffect { Scalar = Half };
        await Assert.That(effect.CreateConstants((int)Eight, (int)Four).FloatSet[FloatRegister]).IsFalse();
        effect.SetDerivativeRegister(FloatRegister);
        var constants = effect.CreateConstants((int)Eight, (int)Four);
        await Assert.That(constants.Floats[FloatRegister]).IsEqualTo(new(1 / Eight, 0, 0, 1 / Four));
        await Assert.That(constants.Floats[DoubleRegister]).IsEqualTo(new(Half));
    }

    /// <summary>The executor of an effect exists only for a valid shader that does not require hardware.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExecutorNeedsAUsableShader()
    {
        var effect = new RegisterEffect();
        await Assert.That(effect.GetShaderExecutor()).IsNull();
        effect.UseShader(ModelTwo);
        await Assert.That(effect.GetShaderExecutor()).IsNotNull();
        effect.ConfigureShader(static shader => shader.ShaderRenderMode = ShaderRenderMode.HardwareOnly);
        await Assert.That(effect.GetShaderExecutor()).IsNull();
        effect.ConfigureShader(static shader => shader.ShaderRenderMode = ShaderRenderMode.SoftwareOnly);
        await Assert.That(effect.GetShaderExecutor()).IsNotNull();
    }

    /// <summary>The padding grows the bounds of the output on each side.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaddingGrowsTheRenderBounds()
    {
        var effect = new RegisterEffect { PaddingLeft = 1, PaddingTop = Two, PaddingRight = Three, PaddingBottom = Four };
        var content = new Rect(Ten, Ten, ContentWidth, ContentWidth);
        var expected = new Rect(Ten - 1, Ten - Two, ContentWidth + 1 + Three, ContentWidth + Two + Four);
        await Assert.That(effect.GetRenderBounds(content)).IsEqualTo(expected);
    }

    /// <summary>A shader loaded from a stream reports the version it was compiled for.</summary>
    /// <param name="three">Whether the shader is shader model three.</param>
    /// <param name="major">The expected major version.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, (short)3)]
    [Arguments(false, (short)2)]
    public async Task ShaderReportsItsVersion(bool three, short major)
    {
        var effect = new RegisterEffect();
        effect.UseShader(three ? ModelThree : ModelTwo);
        await Assert.That(effect.CurrentShader.ShaderMajorVersion).IsEqualTo(major);
        await Assert.That(effect.CurrentShader.ShaderMinorVersion).IsEqualTo((short)0);
    }

    /// <summary>Checks callback exception types and both ends of a register bank.</summary>
    /// <param name="effect">The effect under test.</param>
    /// <param name="property">The property to bind.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="count">The profile's register count.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckRegisters(RegisterEffect effect, DependencyProperty property, object value, int count)
    {
        if (count == 0)
        {
            await Assert.That(() => effect.Bind(property, value, 0)).Throws<InvalidOperationException>();
            return;
        }

        effect.Bind(property, value, 0);
        effect.Bind(property, value, count - 1);
        await Assert.That(() => effect.Bind(property, value, -1)).Throws<ArgumentException>();
        await Assert.That(() => effect.Bind(property, value, count)).Throws<ArgumentException>();
    }

    /// <summary>A shader effect with a property for each kind of constant and two samplers.</summary>
    private class RegisterEffect : ShaderEffect
    {
        /// <summary>Identifies the Scalar property.</summary>
        public static readonly DependencyProperty ScalarProperty = RegisterConstant(nameof(Scalar), 1D, DoubleRegister);

        /// <summary>Identifies the Single property.</summary>
        public static readonly DependencyProperty SingleProperty = RegisterConstant(nameof(Single), 1F, FloatRegister);

        /// <summary>Identifies the Tint property.</summary>
        public static readonly DependencyProperty TintProperty = RegisterConstant(nameof(Tint), Colors.Black, ColorRegister);

        /// <summary>Identifies the Spot property.</summary>
        public static readonly DependencyProperty SpotProperty = RegisterConstant(nameof(Spot), default(Point), PointRegister);

        /// <summary>Identifies the Extent property.</summary>
        public static readonly DependencyProperty ExtentProperty = RegisterConstant(nameof(Extent), default(Size), SizeRegister);

        /// <summary>Identifies the Direction property.</summary>
        public static readonly DependencyProperty DirectionProperty = RegisterConstant(nameof(Direction), default(System.Windows.Vector), VectorRegister);

        /// <summary>Identifies the Position property.</summary>
        public static readonly DependencyProperty PositionProperty = RegisterConstant(nameof(Position), default(Point3D), Point3DRegister);

        /// <summary>Identifies the Normal property.</summary>
        public static readonly DependencyProperty NormalProperty = RegisterConstant(nameof(Normal), default(Vector3D), Vector3DRegister);

        /// <summary>Identifies the Homogeneous property.</summary>
        public static readonly DependencyProperty HomogeneousProperty = RegisterConstant(nameof(Homogeneous), default(Point4D), Point4DRegister);

        /// <summary>Identifies the Count property.</summary>
        public static readonly DependencyProperty CountProperty = RegisterConstant(nameof(Count), 0, IntRegister);

        /// <summary>Identifies the Enabled property.</summary>
        public static readonly DependencyProperty EnabledProperty = RegisterConstant(nameof(Enabled), false, BoolRegister);

        /// <summary>Identifies the first sampler property.</summary>
        public static readonly DependencyProperty FirstProperty = RegisterPixelShaderSamplerProperty(nameof(First), typeof(RegisterEffect), 0);

        /// <summary>Identifies the second sampler property.</summary>
        public static readonly DependencyProperty SecondProperty = RegisterPixelShaderSamplerProperty(nameof(Second), typeof(RegisterEffect), 1);

        /// <summary>Gets or sets the double property.</summary>
        public double Scalar
        {
            get => (double)GetValue(ScalarProperty);
            set => SetValue(ScalarProperty, value);
        }

        /// <summary>Gets or sets the float property.</summary>
        public float Single
        {
            get => (float)GetValue(SingleProperty);
            set => SetValue(SingleProperty, value);
        }

        /// <summary>Gets or sets the colour property.</summary>
        public Color Tint
        {
            get => (Color)GetValue(TintProperty);
            set => SetValue(TintProperty, value);
        }

        /// <summary>Gets or sets the point property.</summary>
        public Point Spot
        {
            get => (Point)GetValue(SpotProperty);
            set => SetValue(SpotProperty, value);
        }

        /// <summary>Gets or sets the size property.</summary>
        public Size Extent
        {
            get => (Size)GetValue(ExtentProperty);
            set => SetValue(ExtentProperty, value);
        }

        /// <summary>Gets or sets the vector property.</summary>
        public System.Windows.Vector Direction
        {
            get => (System.Windows.Vector)GetValue(DirectionProperty);
            set => SetValue(DirectionProperty, value);
        }

        /// <summary>Gets or sets the three dimensional point property.</summary>
        public Point3D Position
        {
            get => (Point3D)GetValue(PositionProperty);
            set => SetValue(PositionProperty, value);
        }

        /// <summary>Gets or sets the three dimensional vector property.</summary>
        public Vector3D Normal
        {
            get => (Vector3D)GetValue(NormalProperty);
            set => SetValue(NormalProperty, value);
        }

        /// <summary>Gets or sets the four dimensional point property.</summary>
        public Point4D Homogeneous
        {
            get => (Point4D)GetValue(HomogeneousProperty);
            set => SetValue(HomogeneousProperty, value);
        }

        /// <summary>Gets or sets the integer property.</summary>
        public int Count
        {
            get => (int)GetValue(CountProperty);
            set => SetValue(CountProperty, value);
        }

        /// <summary>Gets or sets the boolean property.</summary>
        public bool Enabled
        {
            get => (bool)GetValue(EnabledProperty);
            set => SetValue(EnabledProperty, value);
        }

        /// <summary>Gets or sets the first sampler input.</summary>
        public Brush First
        {
            get => (Brush)GetValue(FirstProperty);
            set => SetValue(FirstProperty, value);
        }

        /// <summary>Gets or sets the second sampler input.</summary>
        public Brush Second
        {
            get => (Brush)GetValue(SecondProperty);
            set => SetValue(SecondProperty, value);
        }

        /// <summary>Gets or sets the left padding.</summary>
        public new double PaddingLeft
        {
            get => base.PaddingLeft;
            set => base.PaddingLeft = value;
        }

        /// <summary>Gets or sets the top padding.</summary>
        public new double PaddingTop
        {
            get => base.PaddingTop;
            set => base.PaddingTop = value;
        }

        /// <summary>Gets or sets the right padding.</summary>
        public new double PaddingRight
        {
            get => base.PaddingRight;
            set => base.PaddingRight = value;
        }

        /// <summary>Gets or sets the bottom padding.</summary>
        public new double PaddingBottom
        {
            get => base.PaddingBottom;
            set => base.PaddingBottom = value;
        }

        /// <summary>Gets the pixel shader.</summary>
        public PixelShader CurrentShader => PixelShader;

        /// <summary>Registers a property that is stored in a float, integer or boolean register.</summary>
        /// <typeparam name="T">The type of the property.</typeparam>
        /// <param name="name">The name of the property.</param>
        /// <param name="defaultValue">The default value.</param>
        /// <param name="register">The register.</param>
        /// <returns>The property.</returns>
        public static DependencyProperty RegisterConstant<T>(string name, T defaultValue, int register) =>
            DependencyProperty.Register(name, typeof(T), typeof(RegisterEffect), new(defaultValue, PixelShaderConstantCallback(register)));

        /// <summary>Creates a copy of this effect.</summary>
        /// <returns>The copy.</returns>
        public new RegisterEffect Clone() => (RegisterEffect)base.Clone();

        /// <summary>Invokes the property callback for a register without registering more properties.</summary>
        /// <param name="property">The property supplying the value.</param>
        /// <param name="value">The new property value.</param>
        /// <param name="index">The register to update.</param>
        public void Bind(DependencyProperty property, object value, int index)
        {
            var callback = property == SecondProperty ? PixelShaderSamplerCallback(index) : PixelShaderConstantCallback(index);
            callback(this, new(property, GetValue(property), value));
        }

        /// <summary>Sets the pixel shader from compiled tokens.</summary>
        /// <param name="tokens">The tokens.</param>
        public void UseShader(uint[] tokens)
        {
            var shader = new PixelShader();
            using var stream = new MemoryStream(ShaderAssembler.ToBytes([.. tokens]));
            shader.SetStreamSource(stream);
            PixelShader = shader;
        }

        /// <summary>Stores the current value of a property in its register.</summary>
        /// <param name="property">The property.</param>
        public void Update(DependencyProperty property) => UpdateShaderValue(property);

        /// <summary>Changes the pixel shader of the effect.</summary>
        /// <param name="configure">The change.</param>
        public void ConfigureShader(Action<PixelShader> configure) => configure(PixelShader);

        /// <summary>Sets the register that receives the derivatives.</summary>
        /// <param name="register">The register.</param>
        public void SetDerivativeRegister(int register) => DdxUvDdyUvRegisterIndex = register;
    }

    /// <summary>A shader effect with registers that only shader model three has.</summary>
    private sealed class HighRegisterEffect : RegisterEffect
    {
        /// <summary>Identifies the High property.</summary>
        public static readonly DependencyProperty HighProperty = RegisterConstant(nameof(High), 0D, HighRegister);

        /// <summary>Identifies the Beyond property.</summary>
        public static readonly DependencyProperty BeyondProperty = RegisterConstant(nameof(Beyond), 0D, BeyondRegister);

        /// <summary>Identifies the HighInput sampler property.</summary>
        public static readonly DependencyProperty HighInputProperty = RegisterPixelShaderSamplerProperty(nameof(HighInput), typeof(HighRegisterEffect), HighSampler, SamplingMode.NearestNeighbor);

        /// <summary>Identifies the BeyondInput sampler property.</summary>
        public static readonly DependencyProperty BeyondInputProperty = RegisterPixelShaderSamplerProperty(nameof(BeyondInput), typeof(HighRegisterEffect), BeyondSampler);

        /// <summary>A float register that no shader model has.</summary>
        private const int BeyondRegister = 224;

        /// <summary>A sampler register that no shader model has.</summary>
        private const int BeyondSampler = 8;

        /// <summary>Gets or sets the high register property.</summary>
        public double High
        {
            get => (double)GetValue(HighProperty);
            set => SetValue(HighProperty, value);
        }

        /// <summary>Gets or sets the property that has no register.</summary>
        public double Beyond
        {
            get => (double)GetValue(BeyondProperty);
            set => SetValue(BeyondProperty, value);
        }

        /// <summary>Gets or sets the high sampler input.</summary>
        public Brush HighInput
        {
            get => (Brush)GetValue(HighInputProperty);
            set => SetValue(HighInputProperty, value);
        }

        /// <summary>Gets or sets the sampler input that has no register.</summary>
        public Brush BeyondInput
        {
            get => (Brush)GetValue(BeyondInputProperty);
            set => SetValue(BeyondInputProperty, value);
        }
    }
}

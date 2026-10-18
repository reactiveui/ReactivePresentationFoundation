// Actual-DLL behavior cases; the separate ActorClosureTests case verifies sealed bytes.
// Do not include Color.cs, FloatUtil.cs, linked product source, or WPF source here.
using System;
using System.Globalization;
using System.Linq;
using System.Windows.Media;
using TUnit.Core;

public sealed class ColorNumericContracts
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static int Bits(float value) => BitConverter.SingleToInt32Bits(value);
    private static int[] State(Color value) =>
        [value.A, value.R, value.G, value.B,
         Bits(value.ScA), Bits(value.ScR), Bits(value.ScG), Bits(value.ScB)];

    private static void Channels(Color value, float a, float r, float g, float b)
    {
        Check(Bits(value.ScA) == Bits(a) && Bits(value.ScR) == Bits(r) &&
              Bits(value.ScG) == Bits(g) && Bits(value.ScB) == Bits(b), "Channel bits differ");
    }

    private static void SameState(Color first, Color second)
    {
        // Deliberately avoid Color equality: NaN and differing encoded alpha matter.
        Check(State(first).SequenceEqual(State(second)), "Method/operator states differ");
        Check(first.ToString(CultureInfo.InvariantCulture) ==
              second.ToString(CultureInfo.InvariantCulture), "Provenance differs");
    }

    private static Color ChangeChannel(Color value, int channel, float input)
    {
        switch (channel)
        {
            case 0: value.ScA = input; break;
            case 1: value.ScR = input; break;
            case 2: value.ScG = input; break;
            default: value.ScB = input; break;
        }
        return value;
    }

    [Test]
    public void Numeric_members_use_the_actual_product_dll()
    {
        Color zero = default;
        Check(zero.ToString(CultureInfo.InvariantCulture) == "#00000000", "Default origin");
        Color zeroSum = zero + zero;
        Channels(zeroSum, 0, 0, 0, 0);
        Check(zeroSum.ToString(CultureInfo.InvariantCulture) == "sc#0, 0, 0, 0", "Sum origin");
        Check(zeroSum == zero && Color.AreClose(color1: zero, color2: zeroSum), "Origin must not affect comparison");

        Color first = Color.FromScRgb(.25F, -.5F, .75F, 2F);
        Color second = Color.FromScRgb(.5F, .25F, .25F, -1F);
        int[] firstBefore = State(first), secondBefore = State(second);
        Color sum = first + second, difference = first - second, product = first * -2F;
        Channels(sum, .75F, -.25F, 1F, 1F);
        Channels(difference, -.25F, -.75F, .5F, 3F);
        Channels(product, -.5F, 1F, -1.5F, -4F);
        SameState(sum, Color.Add(color1: first, color2: second));
        SameState(difference, Color.Subtract(color1: first, color2: second));
        SameState(product, Color.Multiply(color: first, coefficient: -2F));
        Check(State(first).SequenceEqual(firstBefore) && State(second).SequenceEqual(secondBefore), "Inputs changed");
        Check(sum.A == 191 && sum.R == 0 && sum.G == 255 && sum.B == 255, "Sum encoded bytes");
        Check(difference.A == 0 && difference.R == 0 && difference.G == 188 && difference.B == 255, "Difference encoded bytes");

        Color half = Color.FromRgb(255, 255, 255) * .5F;
        Channels(half, .5F, .5F, .5F, .5F);
        Check(half.A == 128 && half.R == 188 && half.G == 188 && half.B == 188, "Linear arithmetic/alpha rounding");
        Check(half.ToString(CultureInfo.InvariantCulture) == "sc#0.5, 0.5, 0.5, 0.5", "Arithmetic formatting");
        Check(half.ToString(CultureInfo.GetCultureInfo("fr-FR")) == "sc#0,5; 0,5; 0,5; 0,5", "Culture separator");
        Check(((IFormattable)half).ToString(null, CultureInfo.InvariantCulture) == "#80BCBCBC", "Explicit byte format");
        half.Clamp();
        Check(half.A == 127 && half.ToString(CultureInfo.InvariantCulture).StartsWith("sc#", StringComparison.Ordinal), "Clamp truncation/provenance");
        Check(((IFormattable)half).ToString(null, CultureInfo.InvariantCulture) == "#7FBCBCBC", "Clamped byte format");

        Color setterOrigin = new() { ScA = .5F, ScR = .5F, ScG = .5F, ScB = .5F };
        Check(setterOrigin.A == 127, "Setter truncation precondition");
        Color identity = setterOrigin * 1F;
        Check(identity.A == 128 && identity == setterOrigin && Color.AreClose(identity, setterOrigin), "Identity re-encodes alpha");
        Check(identity.ToString(CultureInfo.InvariantCulture).StartsWith("sc#", StringComparison.Ordinal), "Identity scRGB origin");
        Check(setterOrigin.ToString(CultureInfo.InvariantCulture) == "#7FBCBCBC", "Input origin retained");
        Color above = Color.FromScRgb(.75F, 1F, 2F, 3F) * 2F;
        Channels(above, 1.5F, 2F, 4F, 6F);
        Check(above.A == 255 && above.R == 255, "Encoded saturation only");
        above.Clamp();
        Channels(above, 1, 1, 1, 1);

        float negativeZero = BitConverter.Int32BitsToSingle(unchecked((int)0x80000000));
        Color signed = Color.FromScRgb(negativeZero, negativeZero, negativeZero, negativeZero) * 1F;
        Channels(signed, negativeZero, negativeZero, negativeZero, negativeZero);
        Check(Color.AreClose(signed, zero), "Signed zeros close");
        Color infinity = Color.FromScRgb(0, float.PositiveInfinity, 0, 0);
        Color invalid = infinity * 0F;
        Check(float.IsNaN(invalid.ScR) && invalid.R == 0, "Infinity times zero");
        Check(float.IsNaN((infinity - infinity).ScR), "Infinity subtraction");
        Check(float.IsPositiveInfinity((Color.FromScRgb(0, float.MaxValue, 0, 0) * 2F).ScR), "Overflow retained");
        // NaN payload/alpha-byte platform details belong in the pinned oracle vectors.
    }

    [Test]
    public void AreClose_preserves_single_precision_edge_cases()
    {
        const float epsilon = 1.192092896E-07F;
        Color one = Color.FromScRgb(1, 1, 1, 1);
        for (int channel = 0; channel < 4; channel++)
        {
            Color near = ChangeChannel(one, channel, 1F + 11F * epsilon);
            Color far = ChangeChannel(one, channel, 1F + 13F * epsilon);
            Check(Color.AreClose(one, near) && Color.AreClose(near, one), "Near finite channel");
            Check(one != near, "Fuzzy comparison must remain distinct from exact equality");
            Check(!Color.AreClose(one, far) && !Color.AreClose(far, one), "Far finite channel");
            Color nan = ChangeChannel(one, channel, float.NaN);
            Check(!Color.AreClose(nan, nan) && !Color.AreClose(one, nan), "NaN never close");
            foreach (int nanBits in new[] { 0x7FC00001, unchecked((int)0xFFC00001) })
            {
                Color payloadNaN = ChangeChannel(one, channel, BitConverter.Int32BitsToSingle(nanBits));
                Check(!Color.AreClose(payloadNaN, payloadNaN) && !Color.AreClose(payloadNaN, one), "Signed/payload NaN never close");
            }
            Color positive = ChangeChannel(one, channel, float.PositiveInfinity);
            Color negative = ChangeChannel(one, channel, float.NegativeInfinity);
            Check(Color.AreClose(positive, positive) && Color.AreClose(negative, negative), "Equal infinities close");
            Check(!Color.AreClose(positive, negative) && !Color.AreClose(one, positive), "Unequal infinities not close");
            Color maximum = ChangeChannel(one, channel, float.MaxValue);
            Color halfMaximum = ChangeChannel(one, channel, float.MaxValue / 2F);
            Check(Color.AreClose(maximum, halfMaximum), "Tolerance overflow is preserved");
            Check(!Color.AreClose(maximum, ChangeChannel(one, channel, -float.MaxValue)), "Infinite delta fails strict bounds");
        }
    }
}

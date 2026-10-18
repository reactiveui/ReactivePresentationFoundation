using System.Globalization;
using System.Windows.Media;

// No candidate source, conversion algorithm, reflection, dynamic dispatch or external
// expected-value file is used by this genuine-reference consumer.
public static class ColorValueContractCalls
{
    public const int ExpectedChecks = 145;

    public static int Observe()
    {
        int checks = 0;
        void Require(bool condition, int number, string name)
        {
            if (number != checks + 1) throw new InvalidOperationException("Caller check numbering: " + number);
            if (!condition) throw new InvalidOperationException("Color contract " + number + ": " + name);
            checks++;
        }

        // 1-19: default, byte factories and literal linear inputs.
        Color zero = default;
        Require(zero.A == 0 && zero.R == 0 && zero.G == 0 && zero.B == 0, 1, "default bytes");
        Require(Bits(zero.ScA) == 0 && Bits(zero.ScR) == 0 && Bits(zero.ScG) == 0 && Bits(zero.ScB) == 0, 2, "default float bits");
        Require(zero == new Color() && zero == (new Color[1])[0], 3, "zero initialization");
        Require(zero.ToString() == "#00000000", 4, "default format");
        var rgb = Color.FromRgb(255, 0, 255);
        Require(rgb.A == 255 && rgb.R == 255 && rgb.G == 0 && rgb.B == 255, 5, "opaque byte factory");
        Require(Bits(rgb.ScA) == 0x3f800000 && Bits(rgb.ScR) == 0x3f800000 && Bits(rgb.ScG) == 0 && Bits(rgb.ScB) == 0x3f800000, 6, "opaque endpoint bits");
        var argb = Color.FromArgb(128, 255, 0, 255);
        Require(argb.A == 128 && argb.R == 255 && argb.G == 0 && argb.B == 255, 7, "ARGB byte factory");
        Require(Bits(argb.ScA) == 0x3f008081, 8, "128 normalized alpha bits");
        Require(argb.ToString() == "#80FF00FF", 9, "ARGB hex format");
        var half = Color.FromScRgb(.5f, .5f, .5f, .5f);
        Require(half.A == 128, 10, "factory alpha rounds half to 128");
        Require(half.R == 188 && half.G == 188 && half.B == 188, 11, "half-linear encodes BC");
        Require(Bits(half.ScA) == 0x3f000000 && Bits(half.ScR) == 0x3f000000 && Bits(half.ScG) == 0x3f000000 && Bits(half.ScB) == 0x3f000000, 12, "half literal bits retained");
        var mixed = Color.FromScRgb(.25f, -.5f, .75f, 2f);
        Require(Bits(mixed.ScA) == 0x3e800000 && Bits(mixed.ScR) == unchecked((int)0xbf000000) && Bits(mixed.ScG) == 0x3f400000 && Bits(mixed.ScB) == 0x40000000, 13, "unbounded literal bits retained");
        Require(mixed.A == 64 && mixed.R == 0 && mixed.B == 255, 14, "unbounded factory bytes clip");
        var below = Color.FromScRgb(-2f, -2f, -2f, -2f);
        Require(below.A == 0 && below.R == 0 && below.G == 0 && below.B == 0, 15, "negative factory bytes clip");
        Require(Bits(below.ScA) == unchecked((int)0xc0000000) && Bits(below.ScR) == unchecked((int)0xc0000000), 16, "negative factory retains channels");
        var above = Color.FromScRgb(2f, 2f, 2f, 2f);
        Require(above.A == 255 && above.R == 255 && above.G == 255 && above.B == 255, 17, "above-one factory bytes clip");
        Require(Bits(above.ScA) == 0x40000000 && Bits(above.ScB) == 0x40000000, 18, "above-one factory retains channels");
        Require(Color.FromArgb(255, 255, 0, 255) == rgb, 19, "RGB and ARGB factories agree");

        // 20-41: all eight setters/getters, alpha truncation and copy semantics.
        Color bytes = default;
        bytes.A = 255;
        Require(bytes.A == 255 && Bits(bytes.ScA) == 0x3f800000, 20, "A setter synchronizes");
        bytes.R = 255;
        Require(bytes.R == 255 && Bits(bytes.ScR) == 0x3f800000, 21, "R setter synchronizes");
        bytes.G = 255;
        Require(bytes.G == 255 && Bits(bytes.ScG) == 0x3f800000, 22, "G setter synchronizes");
        bytes.B = 255;
        Require(bytes.B == 255 && Bits(bytes.ScB) == 0x3f800000, 23, "B setter synchronizes");
        bytes.A = 0; bytes.R = 0; bytes.G = 0; bytes.B = 0;
        Require(bytes == zero && bytes.A == 0 && bytes.R == 0 && bytes.G == 0 && bytes.B == 0, 24, "byte setters reset all channels");
        bytes.ScA = .5f;
        Require(bytes.A == 127 && Bits(bytes.ScA) == 0x3f000000, 25, "ScA setter truncates half to 127");
        bytes.ScR = .5f;
        Require(bytes.R == 188 && Bits(bytes.ScR) == 0x3f000000, 26, "ScR setter synchronizes");
        bytes.ScG = .5f;
        Require(bytes.G == 188 && Bits(bytes.ScG) == 0x3f000000, 27, "ScG setter synchronizes");
        bytes.ScB = .5f;
        Require(bytes.B == 188 && Bits(bytes.ScB) == 0x3f000000, 28, "ScB setter synchronizes");
        Require(bytes == half && bytes.A != half.A, 29, "linear equality ignores distinct alpha bytes");
        Require(bytes.ToString() == "#7FBCBCBC", 30, "setter origin retains hex provenance");
        var copy = half;
        copy.ScA = .5f;
        Require(copy.A == 127 && half.A == 128, 31, "struct copy alpha bytes independent");
        copy.ScR = .25f;
        Require(Bits(copy.ScR) == 0x3e800000 && Bits(half.ScR) == 0x3f000000, 32, "struct copy red independent");
        copy.ScG = -2f;
        Require(copy.G == 0 && Bits(copy.ScG) == unchecked((int)0xc0000000), 33, "negative ScG setter retained");
        copy.ScB = 2f;
        Require(copy.B == 255 && Bits(copy.ScB) == 0x40000000, 34, "above-one ScB setter retained");
        copy.ScA = -2f;
        Require(copy.A == 0 && Bits(copy.ScA) == unchecked((int)0xc0000000), 35, "negative ScA setter retained");
        copy.ScA = 2f;
        Require(copy.A == 255 && Bits(copy.ScA) == 0x40000000, 36, "above-one ScA setter retained");
        copy.R = 0;
        Require(copy.R == 0 && Bits(copy.ScR) == 0, 37, "R setter replaces unrounded linear state");
        copy.G = 255;
        Require(copy.G == 255 && Bits(copy.ScG) == 0x3f800000, 38, "G setter replaces out-of-range state");
        copy.B = 0;
        Require(copy.B == 0 && Bits(copy.ScB) == 0, 39, "B setter replaces out-of-range state");
        copy.A = 128;
        Require(copy.A == 128 && Bits(copy.ScA) == 0x3f008081, 40, "A setter normalized literal bits");
        Require(half.A == 128 && half.R == 188 && half.G == 188 && half.B == 188, 41, "original survives copy mutations");

        // 42-54: Clamp mutates real values, truncates alpha and retains provenance.
        below.Clamp();
        Require(below == zero && below.A == 0 && below.R == 0 && below.G == 0 && below.B == 0, 42, "Clamp negative channels");
        above.Clamp();
        Require(Bits(above.ScA) == 0x3f800000 && Bits(above.ScR) == 0x3f800000 && Bits(above.ScG) == 0x3f800000 && Bits(above.ScB) == 0x3f800000, 43, "Clamp above-one bits");
        Require(above.A == 255 && above.R == 255 && above.G == 255 && above.B == 255, 44, "Clamp above-one bytes");
        mixed.Clamp();
        Require(Bits(mixed.ScA) == 0x3e800000 && Bits(mixed.ScR) == 0 && Bits(mixed.ScG) == 0x3f400000 && Bits(mixed.ScB) == 0x3f800000, 45, "Clamp mixed retained/clipped bits");
        Require(mixed.A == 63 && mixed.R == 0 && mixed.B == 255, 46, "Clamp truncates quarter alpha");
        var clampedHalf = half;
        clampedHalf.Clamp();
        Require(clampedHalf.A == 127 && clampedHalf.R == 188 && clampedHalf.G == 188 && clampedHalf.B == 188, 47, "Clamp half refreshes alpha byte");
        Require(clampedHalf == half, 48, "Clamp half preserves linear equality");
        Require(clampedHalf.ToString(CultureInfo.InvariantCulture) == "sc#0.5, 0.5, 0.5, 0.5", 49, "Clamp preserves sc origin");
        clampedHalf.Clamp();
        Require(clampedHalf.A == 127 && clampedHalf == half, 50, "Clamp idempotent");
        var nanRgb = Color.FromScRgb(1f, float.NaN, float.NaN, float.NaN);
        Require(nanRgb.R == 0 && nanRgb.G == 0 && nanRgb.B == 0, 51, "NaN RGB maps to zero bytes");
        nanRgb.Clamp();
        Require(float.IsNaN(nanRgb.ScR) && float.IsNaN(nanRgb.ScG) && float.IsNaN(nanRgb.ScB), 52, "Clamp retains NaN RGB");
        var infinities = Color.FromScRgb(float.PositiveInfinity, float.NegativeInfinity, float.PositiveInfinity, .5f);
        Require(float.IsPositiveInfinity(infinities.ScA) && float.IsNegativeInfinity(infinities.ScR), 53, "factory retains infinities");
        infinities.Clamp();
        Require(infinities.ScA == 1f && infinities.ScR == 0f && infinities.ScG == 1f && infinities.ScB == .5f && infinities.A == 255 && infinities.R == 0 && infinities.G == 255 && infinities.B == 188, 54, "Clamp infinities and finite channel");

        // 55-74: every equality entry point, each unequal channel and hashes.
        Require(half == bytes && !(half != bytes), 55, "equality and inequality operators");
        Require(Color.Equals(half, bytes), 56, "static Equals");
        Require(half.Equals(bytes), 57, "typed Equals");
        Require(half.Equals((object)bytes), 58, "object Equals color");
        Require(((IEquatable<Color>)half).Equals(bytes), 59, "generic Equals dispatch");
        Require(!half.Equals((object?)null) && !half.Equals((object)"color"), 60, "object Equals rejects null and foreign type");
        Require(Color.FromScRgb(.5f, .25f, .5f, .5f) != half, 61, "different red unequal");
        Require(Color.FromScRgb(.5f, .5f, .25f, .5f) != half, 62, "different green unequal");
        Require(Color.FromScRgb(.5f, .5f, .5f, .25f) != half, 63, "different blue unequal");
        Require(Color.FromScRgb(.25f, .5f, .5f, .5f) != half, 64, "different alpha unequal");
        var clippedOne = Color.FromScRgb(1f, 1f, 0f, 0f);
        var clippedTwo = Color.FromScRgb(1f, 2f, 0f, 0f);
        Require(clippedOne.A == clippedTwo.A && clippedOne.R == clippedTwo.R && clippedOne.G == clippedTwo.G && clippedOne.B == clippedTwo.B && clippedOne != clippedTwo, 65, "equal clipped bytes different linear channels");
        var nanRed = Color.FromScRgb(1f, float.NaN, 0f, 0f);
        var sameNanRed = nanRed;
        Require(nanRed != sameNanRed && !Color.Equals(nanRed, sameNanRed) && !nanRed.Equals(sameNanRed) && !nanRed.Equals((object)sameNanRed), 66, "NaN red unequal through every entry");
        var nanGreen = Color.FromScRgb(1f, 0f, float.NaN, 0f);
        Require(!nanGreen.Equals(nanGreen), 67, "NaN green unequal");
        var nanBlue = Color.FromScRgb(1f, 0f, 0f, float.NaN);
        Require(!nanBlue.Equals(nanBlue), 68, "NaN blue unequal");
        var nanAlpha = Color.FromScRgb(float.NaN, 0f, 0f, 0f);
        Require(!nanAlpha.Equals(nanAlpha), 69, "NaN alpha unequal");
        Require(Color.FromScRgb(-0f, -0f, -0f, -0f) == zero, 70, "signed zero equality");
        Require(half.GetHashCode() == bytes.GetHashCode(), 71, "equal linear values equal hashes despite alpha bytes");
        int expectedHash = 0f.GetHashCode() ^ 1f.GetHashCode() ^ 2f.GetHashCode() ^ 4f.GetHashCode();
        Require(expectedHash != 0 && Color.FromScRgb(0f, 1f, 2f, 4f).GetHashCode() == expectedHash, 72, "nonzero hash from independent literals");
        Require(Color.FromScRgb(.25f, -.5f, .75f, 2f).GetHashCode() == (.25f.GetHashCode() ^ (-.5f).GetHashCode() ^ .75f.GetHashCode() ^ 2f.GetHashCode()), 73, "distinct-channel literal hash");
        Require(zero.GetHashCode() == 0 && Color.FromScRgb(-0f, -0f, -0f, -0f).GetHashCode() == 0, 74, "zero hash normalization");

        // 75-101: construction provenance, cultures, IFormattable and providers.
        var invariant = CultureInfo.InvariantCulture;
        var french = CultureInfo.GetCultureInfo("fr-FR");
        Require(half.ToString(invariant) == "sc#0.5, 0.5, 0.5, 0.5", 75, "sc invariant provider");
        Require(half.ToString(french) == "sc#0,5; 0,5; 0,5; 0,5", 76, "sc French provider");
        Require(argb.ToString(french) == "#80FF00FF", 77, "byte French provider");
        Require(((IFormattable)half).ToString(null, invariant) == "#80BCBCBC", 78, "null format explicitly selects bytes");
        Require(((IFormattable)half).ToString("F1", invariant) == "sc#0.5, 0.5, 0.5, 0.5", 79, "explicit sc format invariant");
        Require(((IFormattable)half).ToString("F1", french) == "sc#0,5; 0,5; 0,5; 0,5", 80, "explicit sc format French");
        Require(((IFormattable)rgb).ToString("F1", invariant) == "sc#1.0, 1.0, 0.0, 1.0", 81, "byte origin explicit sc format");
        Require(((IFormattable)rgb).ToString(null, french) == "#FFFF00FF", 82, "byte origin null format French");
        var changing = new ChangingProvider();
        Require(half.ToString(changing) == "sc#0.5; 0.5; 0.5; 0.5", 83, "stateful provider separator frozen once");
        Require(changing.NumberRequests == 1, 84, "one NumberFormatInfo request on sc route");
        var changingExplicit = new ChangingProvider();
        Require(((IFormattable)half).ToString("F1", changingExplicit) == "sc#0.5; 0.5; 0.5; 0.5", 85, "stateful provider via IFormattable");
        Require(changingExplicit.NumberRequests == 1, 86, "one NumberFormatInfo request via IFormattable");
        var byteProvider = new ByteProvider();
        Require(argb.ToString(byteProvider) == "#80808080", 87, "byte route custom formatter observed");
        Require(byteProvider.Calls == 4 && byteProvider.Formats.All(format => format == "X2"), 88, "byte route four X2 custom calls");
        var byteExplicit = new ByteProvider();
        Require(((IFormattable)half).ToString(null, byteExplicit) == "#80808080", 89, "sc origin null format byte provider route");
        Require(byteExplicit.Calls == 4, 90, "explicit null format four byte custom calls");
        var reset = half;
        reset.A = 0; reset.R = 0; reset.G = 0; reset.B = 0; reset.Clamp();
        Require(reset.ToString(invariant) == "sc#0, 0, 0, 0", 91, "byte setters and Clamp retain sc provenance");
        Require(bytes.ToString(invariant) == "#7FBCBCBC", 92, "sc setters retain default byte provenance");
        var originOnly = Color.FromScRgb(1f, 1f, 0f, 1f);
        Require(originOnly == rgb && originOnly.ToString(invariant) == "sc#1, 1, 0, 1" && rgb.ToString(invariant) == "#FFFF00FF", 93, "equal values retain distinct formatting provenance");
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = french;
            Require(half.ToString() == "sc#0,5; 0,5; 0,5; 0,5", 94, "ambient French sc format");
            Require(half.ToString(null) == "sc#0,5; 0,5; 0,5; 0,5", 95, "null provider uses ambient French");
            Require(((IFormattable)half).ToString("F1", null) == "sc#0,5; 0,5; 0,5; 0,5", 96, "IFormattable null provider ambient French");
            Require(rgb.ToString() == "#FFFF00FF", 97, "ambient French byte format");
            CultureInfo.CurrentCulture = invariant;
            Require(half.ToString() == "sc#0.5, 0.5, 0.5, 0.5", 98, "ambient invariant sc format");
            Require(half.ToString(null) == "sc#0.5, 0.5, 0.5, 0.5", 99, "null provider ambient invariant");
        }
        finally { CultureInfo.CurrentCulture = previousCulture; }
        Require(Color.FromScRgb(.25f, .5f, 0f, 1f).ToString(invariant) == "sc#0.25, 0.5, 0, 1", 100, "literal quarter round-trip formatting");
        Require(((IFormattable)Color.FromScRgb(.25f, .5f, 0f, 1f)).ToString("F2", invariant) == "sc#0.25, 0.50, 0.00, 1.00", 101, "explicit precision formatting");
        // 102-145: seven shared arithmetic/AreClose APIs, literal expectations only.
        var left = Color.FromScRgb(.25f, .25f, .5f, .75f);
        var right = Color.FromScRgb(.5f, .5f, .25f, .25f);
        var sum = Color.Add(left, right);
        Require(Bits(sum.ScA) == 0x3f400000 && Bits(sum.ScR) == 0x3f400000 && Bits(sum.ScG) == 0x3f400000 && Bits(sum.ScB) == 0x3f800000, 102, "Add independent literal channels");
        Require(sum.A == 191 && sum.R == 225 && sum.G == 225 && sum.B == 255, 103, "Add literal saturated encoding");
        Require(sum.ToString(invariant) == "sc#0.75, 0.75, 0.75, 1", 104, "Add sc provenance");
        var sumOperator = left + right;
        Require(sumOperator == sum && sumOperator.ToString(invariant) == "sc#0.75, 0.75, 0.75, 1", 105, "addition operator");
        var difference = Color.Subtract(left, right);
        Require(Bits(difference.ScA) == unchecked((int)0xbe800000) && Bits(difference.ScR) == unchecked((int)0xbe800000) && Bits(difference.ScG) == 0x3e800000 && Bits(difference.ScB) == 0x3f000000, 106, "Subtract independent literal channels");
        Require(difference.A == 0 && difference.R == 0 && difference.G == 137 && difference.B == 188, 107, "Subtract bytes saturate negatives");
        Require(difference.ToString(invariant) == "sc#-0.25, -0.25, 0.25, 0.5", 108, "Subtract sc provenance");
        var differenceOperator = left - right;
        Require(differenceOperator == difference && differenceOperator.ToString(invariant) == "sc#-0.25, -0.25, 0.25, 0.5", 109, "subtraction operator");
        var product = Color.Multiply(left, 2f);
        Require(Bits(product.ScA) == 0x3f000000 && Bits(product.ScR) == 0x3f000000 && Bits(product.ScG) == 0x3f800000 && Bits(product.ScB) == 0x3fc00000, 110, "Multiply independent literal channels");
        Require(product.A == 128 && product.R == 188 && product.G == 255 && product.B == 255, 111, "Multiply bytes saturate above one");
        Require(product.ToString(invariant) == "sc#0.5, 0.5, 1, 1.5", 112, "Multiply sc provenance");
        var productOperator = left * 2f;
        Require(productOperator == product && productOperator.ToString(invariant) == "sc#0.5, 0.5, 1, 1.5", 113, "right multiplication operator");
        Color setterOrigin = default;
        setterOrigin.ScA = .5f;
        setterOrigin.ScR = .25f;
        setterOrigin.ScG = .5f;
        setterOrigin.ScB = .75f;
        var refreshed = Color.Multiply(setterOrigin, 1f);
        Require(setterOrigin.A == 127 && refreshed.A == 128 && Bits(refreshed.ScA) == 0x3f000000, 114, "Multiply one refreshes setter half alpha via factory");
        Require(refreshed.ToString(invariant) == "sc#0.5, 0.25, 0.5, 0.75", 115, "Multiply converts byte provenance to sc");
        Require(setterOrigin.ToString(invariant) == "#7F89BCE1", 116, "Multiply input byte provenance immutable");
        Require(left.ToString(invariant) == "sc#0.25, 0.25, 0.5, 0.75" && right.ToString(invariant) == "sc#0.5, 0.5, 0.25, 0.25", 117, "all arithmetic inputs immutable");
        var extended = Color.Add(Color.FromScRgb(1f, -2f, 2f, .25f), Color.FromScRgb(.5f, -.5f, .5f, .5f));
        Require(Bits(extended.ScA) == 0x3fc00000 && Bits(extended.ScR) == unchecked((int)0xc0200000) && Bits(extended.ScG) == 0x40200000 && Bits(extended.ScB) == 0x3f400000, 118, "Add unbounded stored channels");
        Require(extended.A == 255 && extended.R == 0 && extended.G == 255 && extended.B == 225, 119, "Add unbounded bytes saturate");
        Require(extended.ToString(invariant) == "sc#1.5, -2.5, 2.5, 0.75", 120, "unbounded Add provenance");
        Require(Color.AreClose(left, left), 121, "AreClose identical finite");
        Require(Color.AreClose(zero, Color.FromScRgb(-0f, -0f, -0f, -0f)), 122, "AreClose signed zeros");
        Require(Color.AreClose(zero, Color.FromScRgb(float.Epsilon, float.Epsilon, float.Epsilon, float.Epsilon)), 123, "AreClose subnormal tolerance all channels");
        var special124 = Color.FromScRgb(float.PositiveInfinity, 0f, 0f, 0f);
        Require(Color.AreClose(special124, special124), 124, "AreClose alpha identical positive infinity");
        var special125 = Color.FromScRgb(float.NegativeInfinity, 0f, 0f, 0f);
        Require(Color.AreClose(special125, special125), 125, "AreClose alpha identical negative infinity");
        var special126 = Color.FromScRgb(float.NaN, 0f, 0f, 0f);
        Require(!Color.AreClose(special126, special126), 126, "AreClose alpha identical NaN");
        Require(!Color.AreClose(zero, Color.FromScRgb(.25f, 0f, 0f, 0f)), 127, "AreClose alpha finite difference");
        Require(!Color.AreClose(zero, Color.FromScRgb(float.PositiveInfinity, 0f, 0f, 0f)), 128, "AreClose alpha infinite difference");
        var special129 = Color.FromScRgb(0f, float.PositiveInfinity, 0f, 0f);
        Require(Color.AreClose(special129, special129), 129, "AreClose red identical positive infinity");
        var special130 = Color.FromScRgb(0f, float.NegativeInfinity, 0f, 0f);
        Require(Color.AreClose(special130, special130), 130, "AreClose red identical negative infinity");
        var special131 = Color.FromScRgb(0f, float.NaN, 0f, 0f);
        Require(!Color.AreClose(special131, special131), 131, "AreClose red identical NaN");
        Require(!Color.AreClose(zero, Color.FromScRgb(0f, .25f, 0f, 0f)), 132, "AreClose red finite difference");
        Require(!Color.AreClose(zero, Color.FromScRgb(0f, float.PositiveInfinity, 0f, 0f)), 133, "AreClose red infinite difference");
        var special134 = Color.FromScRgb(0f, 0f, float.PositiveInfinity, 0f);
        Require(Color.AreClose(special134, special134), 134, "AreClose green identical positive infinity");
        var special135 = Color.FromScRgb(0f, 0f, float.NegativeInfinity, 0f);
        Require(Color.AreClose(special135, special135), 135, "AreClose green identical negative infinity");
        var special136 = Color.FromScRgb(0f, 0f, float.NaN, 0f);
        Require(!Color.AreClose(special136, special136), 136, "AreClose green identical NaN");
        Require(!Color.AreClose(zero, Color.FromScRgb(0f, 0f, .25f, 0f)), 137, "AreClose green finite difference");
        Require(!Color.AreClose(zero, Color.FromScRgb(0f, 0f, float.PositiveInfinity, 0f)), 138, "AreClose green infinite difference");
        var special139 = Color.FromScRgb(0f, 0f, 0f, float.PositiveInfinity);
        Require(Color.AreClose(special139, special139), 139, "AreClose blue identical positive infinity");
        var special140 = Color.FromScRgb(0f, 0f, 0f, float.NegativeInfinity);
        Require(Color.AreClose(special140, special140), 140, "AreClose blue identical negative infinity");
        var special141 = Color.FromScRgb(0f, 0f, 0f, float.NaN);
        Require(!Color.AreClose(special141, special141), 141, "AreClose blue identical NaN");
        Require(!Color.AreClose(zero, Color.FromScRgb(0f, 0f, 0f, .25f)), 142, "AreClose blue finite difference");
        Require(!Color.AreClose(zero, Color.FromScRgb(0f, 0f, 0f, float.PositiveInfinity)), 143, "AreClose blue infinite difference");
        Require(Color.AreClose(setterOrigin, refreshed) && setterOrigin.A != refreshed.A, 144, "AreClose ignores alpha byte quantization");
        Require(!Color.AreClose(Color.FromScRgb(1f, 1f, 0f, 0f), Color.FromScRgb(1f, 2f, 0f, 0f)), 145, "AreClose sees unbounded channels despite equal saturated bytes");
        if (checks != ExpectedChecks) throw new InvalidOperationException("Caller final check count mismatch.");
        return checks;
    }

    private static int Bits(float value) => BitConverter.SingleToInt32Bits(value);

    // Retained frozen-test provider pattern: numeric literals come from this provider,
    // so the assertion isolates one NumberFormatInfo request and separator selection.
    private sealed class ChangingProvider : IFormatProvider, ICustomFormatter
    {
        public int NumberRequests { get; private set; }
        public object? GetFormat(Type? type)
        {
            if (type == typeof(ICustomFormatter)) return this;
            if (type != typeof(NumberFormatInfo)) return null;
            NumberRequests++;
            return CultureInfo.GetCultureInfo(NumberRequests == 1 ? "fr-FR" : "en-US").NumberFormat;
        }
        public string Format(string? format, object? arg, IFormatProvider? provider) =>
            arg is char separator ? separator.ToString() : "0.5";
    }

    // Independent custom formatter for the byte (format=null) branch. Every byte
    // receives a fixed literal, making provider participation observable.
    private sealed class ByteProvider : IFormatProvider, ICustomFormatter
    {
        public int Calls { get; private set; }
        public List<string?> Formats { get; } = [];
        public object? GetFormat(Type? type) => type == typeof(ICustomFormatter) ? this : null;
        public string Format(string? format, object? arg, IFormatProvider? provider)
        {
            if (arg is not byte) throw new InvalidOperationException("Expected a byte formatter argument.");
            Calls++;
            Formats.Add(format);
            return "80";
        }
    }
}

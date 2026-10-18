using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

// Expectations are derived from pinned WPF v10.0.13 source, not Windows execution.
// Every FamilyTypeface instance comes from the genuine public parameterless API.
// No reflection, internal interface, private field, source inclusion or substitute owner.
public static class FamilyTypefaceOfficialCallerV2681
{
    public static int Observe()
    {
        var checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }
        var oldCulture = CultureInfo.CurrentCulture;
        var oldUI = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            var face = new FamilyTypeface();
            Check(face.Style == FontStyles.Normal, "default style");
            Check(face.Weight == FontWeights.Normal, "default weight");
            Check(face.Stretch == FontStretches.Normal, "default stretch");
            Check(face.UnderlinePosition == 0, "default underline position");
            Check(face.UnderlineThickness == 0, "default underline thickness bypasses setter");
            Check(face.StrikethroughPosition == 0, "default strikethrough position");
            Check(face.StrikethroughThickness == 0, "default strikethrough thickness bypasses setter");
            Check(face.CapsHeight == 0, "default caps height bypasses setter");
            Check(face.XHeight == 0, "default x height bypasses setter");
            Check(face.DeviceFontName is null, "default device name null");
            Check(face.GetHashCode() == 405, "default canonical hash 0 XOR 400 XOR 5");
            face.DeviceFontName = "device-A";
            Check(face.DeviceFontName == "device-A", "device name roundtrip");
            face.DeviceFontName = "";
            Check(face.DeviceFontName == "", "device name empty accepted");
            face.DeviceFontName = null!;
            Check(face.DeviceFontName is null, "device name null accepted");

            face.UnderlinePosition = .25;
            Check(face.UnderlinePosition == .25, "underline position finite positive");
            face.UnderlinePosition = -.25;
            Check(face.UnderlinePosition == -.25, "underline position finite negative");
            Check(Argument(() => face.UnderlinePosition = double.NaN, "'UnderlinePosition' property value cannot be NaN."), "underline position NaN exact diagnostic");
            Check(face.UnderlinePosition == -.25, "underline position NaN atomicity");
            face.UnderlinePosition = 100;
            Check(face.UnderlinePosition == 100, "underline position exact upper boundary");
            face.UnderlinePosition = 100.125;
            Check(face.UnderlinePosition == 100, "underline position finite upper clamp");
            face.UnderlinePosition = double.PositiveInfinity;
            Check(face.UnderlinePosition == 100, "underline position positive infinity clamp");
            face.UnderlinePosition = -100;
            Check(face.UnderlinePosition == -100, "underline position exact lower boundary");
            face.UnderlinePosition = -100.125;
            Check(face.UnderlinePosition == -100, "underline position finite lower clamp");
            face.UnderlinePosition = double.NegativeInfinity;
            Check(face.UnderlinePosition == -100, "underline position negative infinity clamp");
            face.UnderlinePosition = double.Epsilon;
            Check(face.UnderlinePosition == double.Epsilon, "underline position positive subnormal");
            face.UnderlinePosition = -double.Epsilon;
            Check(face.UnderlinePosition == -double.Epsilon, "underline position negative subnormal");
            face.UnderlinePosition = 0;
            Check(BitConverter.DoubleToInt64Bits(face.UnderlinePosition) == 0, "underline position positive zero");
            face.UnderlinePosition = -0.0;
            Check(BitConverter.DoubleToInt64Bits(face.UnderlinePosition) == long.MinValue, "underline position preserves negative zero");

            face.StrikethroughPosition = .75;
            Check(face.StrikethroughPosition == .75, "strikethrough position finite positive");
            face.StrikethroughPosition = -.75;
            Check(face.StrikethroughPosition == -.75, "strikethrough position finite negative");
            Check(Argument(() => face.StrikethroughPosition = double.NaN, "'StrikethroughPosition' property value cannot be NaN."), "strikethrough position NaN exact diagnostic");
            Check(face.StrikethroughPosition == -.75, "strikethrough position NaN atomicity");
            face.StrikethroughPosition = 100;
            Check(face.StrikethroughPosition == 100, "strikethrough position exact upper boundary");
            face.StrikethroughPosition = 100.125;
            Check(face.StrikethroughPosition == 100, "strikethrough position finite upper clamp");
            face.StrikethroughPosition = double.PositiveInfinity;
            Check(face.StrikethroughPosition == 100, "strikethrough position positive infinity clamp");
            face.StrikethroughPosition = -100;
            Check(face.StrikethroughPosition == -100, "strikethrough position exact lower boundary");
            face.StrikethroughPosition = -100.125;
            Check(face.StrikethroughPosition == -100, "strikethrough position finite lower clamp");
            face.StrikethroughPosition = double.NegativeInfinity;
            Check(face.StrikethroughPosition == -100, "strikethrough position negative infinity clamp");
            face.StrikethroughPosition = double.Epsilon;
            Check(face.StrikethroughPosition == double.Epsilon, "strikethrough position positive subnormal");
            face.StrikethroughPosition = -double.Epsilon;
            Check(face.StrikethroughPosition == -double.Epsilon, "strikethrough position negative subnormal");
            face.StrikethroughPosition = 0;
            Check(BitConverter.DoubleToInt64Bits(face.StrikethroughPosition) == 0, "strikethrough position positive zero");
            face.StrikethroughPosition = -0.0;
            Check(BitConverter.DoubleToInt64Bits(face.StrikethroughPosition) == long.MinValue, "strikethrough position preserves negative zero");

            face.UnderlineThickness = .1;
            Check(face.UnderlineThickness == .1, "underline thickness finite positive");
            Check(Argument(() => face.UnderlineThickness = double.NaN, "'UnderlineThickness' property value cannot be NaN."), "underline thickness NaN exact diagnostic");
            Check(face.UnderlineThickness == .1, "underline thickness NaN atomicity");
            Check(Argument(() => face.UnderlineThickness = 0, "'UnderlineThickness' property value must be greater than zero."), "underline thickness zero exact diagnostic");
            Check(face.UnderlineThickness == .1, "underline thickness zero atomicity");
            Check(Argument(() => face.UnderlineThickness = -0.0, "'UnderlineThickness' property value must be greater than zero."), "underline thickness negative zero rejected");
            Check(Argument(() => face.UnderlineThickness = -.1, "'UnderlineThickness' property value must be greater than zero."), "underline thickness finite negative rejected");
            Check(Argument(() => face.UnderlineThickness = double.NegativeInfinity, "'UnderlineThickness' property value must be greater than zero."), "underline thickness negative infinity rejected");
            Check(face.UnderlineThickness == .1, "underline thickness negative failures atomic");
            face.UnderlineThickness = double.Epsilon;
            Check(face.UnderlineThickness == double.Epsilon, "underline thickness smallest positive accepted");
            face.UnderlineThickness = 100;
            Check(face.UnderlineThickness == 100, "underline thickness exact upper boundary");
            face.UnderlineThickness = 101;
            Check(face.UnderlineThickness == 100, "underline thickness finite upper clamp");
            face.UnderlineThickness = double.PositiveInfinity;
            Check(face.UnderlineThickness == 100, "underline thickness positive infinity clamp");

            face.StrikethroughThickness = .2;
            Check(face.StrikethroughThickness == .2, "strikethrough thickness finite positive");
            Check(Argument(() => face.StrikethroughThickness = double.NaN, "'StrikethroughThickness' property value cannot be NaN."), "strikethrough thickness NaN exact diagnostic");
            Check(face.StrikethroughThickness == .2, "strikethrough thickness NaN atomicity");
            Check(Argument(() => face.StrikethroughThickness = 0, "'StrikethroughThickness' property value must be greater than zero."), "strikethrough thickness zero exact diagnostic");
            Check(face.StrikethroughThickness == .2, "strikethrough thickness zero atomicity");
            Check(Argument(() => face.StrikethroughThickness = -0.0, "'StrikethroughThickness' property value must be greater than zero."), "strikethrough thickness negative zero rejected");
            Check(Argument(() => face.StrikethroughThickness = -.2, "'StrikethroughThickness' property value must be greater than zero."), "strikethrough thickness finite negative rejected");
            Check(Argument(() => face.StrikethroughThickness = double.NegativeInfinity, "'StrikethroughThickness' property value must be greater than zero."), "strikethrough thickness negative infinity rejected");
            Check(face.StrikethroughThickness == .2, "strikethrough thickness negative failures atomic");
            face.StrikethroughThickness = double.Epsilon;
            Check(face.StrikethroughThickness == double.Epsilon, "strikethrough thickness smallest positive accepted");
            face.StrikethroughThickness = 100;
            Check(face.StrikethroughThickness == 100, "strikethrough thickness exact upper boundary");
            face.StrikethroughThickness = 101;
            Check(face.StrikethroughThickness == 100, "strikethrough thickness finite upper clamp");
            face.StrikethroughThickness = double.PositiveInfinity;
            Check(face.StrikethroughThickness == 100, "strikethrough thickness positive infinity clamp");

            face.CapsHeight = .7;
            Check(face.CapsHeight == .7, "caps height finite positive");
            Check(Argument(() => face.CapsHeight = double.NaN, "'CapsHeight' property value cannot be NaN."), "caps height NaN exact diagnostic");
            Check(face.CapsHeight == .7, "caps height NaN atomicity");
            Check(Argument(() => face.CapsHeight = 0, "'CapsHeight' property value must be greater than zero."), "caps height zero exact diagnostic");
            Check(face.CapsHeight == .7, "caps height zero atomicity");
            Check(Argument(() => face.CapsHeight = -0.0, "'CapsHeight' property value must be greater than zero."), "caps height negative zero rejected");
            Check(Argument(() => face.CapsHeight = -.7, "'CapsHeight' property value must be greater than zero."), "caps height finite negative rejected");
            Check(Argument(() => face.CapsHeight = double.NegativeInfinity, "'CapsHeight' property value must be greater than zero."), "caps height negative infinity rejected");
            Check(face.CapsHeight == .7, "caps height negative failures atomic");
            face.CapsHeight = double.Epsilon;
            Check(face.CapsHeight == double.Epsilon, "caps height smallest positive accepted");
            face.CapsHeight = 100;
            Check(face.CapsHeight == 100, "caps height exact upper boundary");
            face.CapsHeight = 101;
            Check(face.CapsHeight == 100, "caps height finite upper clamp");
            face.CapsHeight = double.PositiveInfinity;
            Check(face.CapsHeight == 100, "caps height positive infinity clamp");

            face.XHeight = .5;
            Check(face.XHeight == .5, "x height finite positive");
            Check(Argument(() => face.XHeight = double.NaN, "'XHeight' property value cannot be NaN."), "x height NaN exact diagnostic");
            Check(face.XHeight == .5, "x height NaN atomicity");
            Check(Argument(() => face.XHeight = 0, "'XHeight' property value must be greater than zero."), "x height zero exact diagnostic");
            Check(face.XHeight == .5, "x height zero atomicity");
            Check(Argument(() => face.XHeight = -0.0, "'XHeight' property value must be greater than zero."), "x height negative zero rejected");
            Check(Argument(() => face.XHeight = -.5, "'XHeight' property value must be greater than zero."), "x height finite negative rejected");
            Check(Argument(() => face.XHeight = double.NegativeInfinity, "'XHeight' property value must be greater than zero."), "x height negative infinity rejected");
            Check(face.XHeight == .5, "x height negative failures atomic");
            face.XHeight = double.Epsilon;
            Check(face.XHeight == double.Epsilon, "x height smallest positive accepted");
            face.XHeight = 100;
            Check(face.XHeight == 100, "x height exact upper boundary");
            face.XHeight = 101;
            Check(face.XHeight == 100, "x height finite upper clamp");
            face.XHeight = double.PositiveInfinity;
            Check(face.XHeight == 100, "x height positive infinity clamp");

            var english = XmlLanguage.GetLanguage("en-us");
            var upperEnglish = XmlLanguage.GetLanguage("EN-US");
            var french = XmlLanguage.GetLanguage("fr-FR");
            var normal = new FamilyTypeface();
            var first = normal.AdjustedFaceNames;
            Check(first.Count == 1, "default adjusted names singleton");
            Check(first[english] == "Regular", "default adjusted name exact Regular");
            Check(first.ContainsKey(upperEnglish), "XmlLanguage case-canonical lookup");
            Check(first.Single().Key.IetfLanguageTag == "en-us", "adjusted name exact canonical language tag");
            Check(!first.ContainsKey(french), "adjusted names omit non-English language");
            Check(!first.IsReadOnly, "adjusted name map mutable");
            var second = normal.AdjustedFaceNames;
            Check(!ReferenceEquals(first, second), "adjusted name maps freshly allocated");
            first[english] = "local-edit";
            Check(second[english] == "Regular", "prior map edit leaves other map unchanged");
            first.Add(french, "local-fr");
            Check(normal.AdjustedFaceNames.Count == 1, "added locale does not alter future names");
            first.Clear();
            Check(normal.AdjustedFaceNames[english] == "Regular", "clearing map leaves typeface unchanged");
            normal.Style = FontStyles.Italic;
            Check(normal.Style == FontStyles.Italic, "style setter exact Italic");
            Check(normal.AdjustedFaceNames[english] == "Italic", "style-only adjusted name");
            normal.Style = FontStyles.Normal; normal.Weight = FontWeights.Bold;
            Check(normal.Weight == FontWeights.Bold, "weight setter exact Bold");
            Check(normal.AdjustedFaceNames[english] == "Bold", "weight-only adjusted name");
            normal.Weight = FontWeights.Normal; normal.Stretch = FontStretches.Condensed;
            Check(normal.Stretch == FontStretches.Condensed, "stretch setter exact Condensed");
            Check(normal.AdjustedFaceNames[english] == "Condensed", "stretch-only adjusted name");
            normal.Stretch = FontStretches.Normal; normal.Weight = FontWeights.Bold; normal.Style = FontStyles.Italic;
            Check(normal.AdjustedFaceNames[english] == "Bold Italic", "weight-style name order");
            normal.Weight = FontWeights.Normal; normal.Stretch = FontStretches.Expanded; normal.Style = FontStyles.Oblique;
            Check(normal.AdjustedFaceNames[english] == "Expanded Oblique", "stretch-style name order");
            normal.Style = FontStyles.Normal; normal.Stretch = FontStretches.SemiCondensed; normal.Weight = FontWeights.Light;
            Check(normal.AdjustedFaceNames[english] == "SemiCondensed Light", "stretch-weight name order");
            normal.Style = FontStyles.Italic; normal.Stretch = FontStretches.Condensed; normal.Weight = FontWeights.Bold;
            Check(normal.AdjustedFaceNames[english] == "Condensed Bold Italic", "all differentiators exact name order");
            Check(second[english] == "Regular", "old adjusted name map is detached from property edits");
            normal.Weight = FontWeight.FromOpenTypeWeight(405); normal.Stretch = FontStretches.ExtraExpanded; normal.Style = FontStyles.Oblique;
            Check(normal.Weight.ToOpenTypeWeight() == 405, "nonstandard weight roundtrip");
            Check(normal.AdjustedFaceNames[english] == "ExtraExpanded 405 Oblique", "nonstandard weight numeric invariant name");
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            Check(normal.AdjustedFaceNames[english] == "ExtraExpanded 405 Oblique", "adjusted name invariant under French culture");
            Check(normal.AdjustedFaceNames.Single().Key.IetfLanguageTag == "en-us", "adjusted language invariant under French culture");
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

            var left = new FamilyTypeface();
            var right = new FamilyTypeface();
            Check(left.Equals(left), "typed equality reflexive");
            Check(left.Equals(right) && right.Equals(left), "typed equality symmetric defaults");
            Check(left.Equals((object)right), "object equality default faces");
            Check(!EqualsTypedNull(left), "typed equality null");
            Check(!EqualsObjectNull(left), "object equality null");
            Check(!left.Equals("Regular"), "object equality unrelated type");
            Check(left.GetHashCode() == right.GetHashCode(), "equal faces share hash");
            right.DeviceFontName = "ignored";
            right.UnderlinePosition = -2; right.UnderlineThickness = 2;
            right.StrikethroughPosition = 3; right.StrikethroughThickness = 4;
            right.CapsHeight = 5; right.XHeight = 6;
            right.DeviceFontCharacterMetrics.Add(0x41, new CharacterMetrics("1,2"));
            right.AdjustedFaceNames[english] = "ignored-name-edit";
            Check(left.Equals(right), "equality ignores all metric device and adjusted-name state");
            Check(left.GetHashCode() == right.GetHashCode(), "hash ignores all metric device and adjusted-name state");
            right.Style = FontStyles.Italic;
            Check(!left.Equals(right), "equality detects style mismatch");
            right.Style = FontStyles.Normal; right.Weight = FontWeights.Bold;
            Check(!left.Equals(right), "equality detects weight mismatch");
            right.Weight = FontWeights.Normal; right.Stretch = FontStretches.Expanded;
            Check(!left.Equals(right), "equality detects stretch mismatch");
            right.Stretch = FontStretches.Normal;
            Check(left.Equals(right), "equality restored by differentiators");
            var priorHash = left.GetHashCode();
            left.Style = FontStyles.Oblique; left.Weight = FontWeights.ExtraBold; left.Stretch = FontStretches.SemiExpanded;
            Check(left.GetHashCode() == 807, "custom canonical hash 1 XOR 800 XOR 6");
            Check(left.GetHashCode() != priorHash, "hash changes with selected differentiators");
            right.Style = FontStyles.Oblique; right.Weight = FontWeights.ExtraBold; right.Stretch = FontStretches.SemiExpanded;
            Check(left.Equals(right) && left.Equals((object)right), "custom typed and object equality");
            var derived = new DerivedFace();
            Check(new FamilyTypeface().Equals(derived), "typed equality accepts public derived face");
            Check(derived.Equals((object)new FamilyTypeface()), "inherited object equality accepts base face");

            var owner = new FamilyTypeface();
            var otherOwner = new FamilyTypeface();
            var dictionary = owner.DeviceFontCharacterMetrics;
            Check(dictionary.Count == 0, "public owner creates empty real metrics dictionary");
            Check(ReferenceEquals(dictionary, owner.DeviceFontCharacterMetrics), "owner dictionary identity cached");
            Check(!ReferenceEquals(dictionary, otherOwner.DeviceFontCharacterMetrics), "dictionary allocation isolated by owner");
            Check(!dictionary.IsReadOnly, "owner dictionary mutable");
            var metrics = new CharacterMetrics("1.25,2,,0.25,0.5");
            dictionary.Add(0x41, metrics);
            Check(owner.DeviceFontCharacterMetrics.Count == 1, "owner retains inserted metrics");
            Check(ReferenceEquals(owner.DeviceFontCharacterMetrics[0x41], metrics), "owner retains actual metrics identity");
            Check(owner.DeviceFontCharacterMetrics[0x41].Metrics == "1.25,2,,0.25,0.5", "owner metrics exact string roundtrip");
            Check(otherOwner.DeviceFontCharacterMetrics.Count == 0, "second owner remains empty");
            Check(owner.DeviceFontCharacterMetrics.TryGetValue(0x41, out var found) && ReferenceEquals(found, metrics), "owner dictionary TryGetValue identity");
            var generic = (IDictionary<int, CharacterMetrics>)dictionary;
            var nongeneric = (IDictionary)dictionary;
            Check(ReferenceEquals(generic[0x41], nongeneric[0x41]), "owner dictionary generic and integer-key interfaces share storage");
            var replacement = new CharacterMetrics("3,4");
            nongeneric["0041"] = replacement;
            Check(ReferenceEquals(owner.DeviceFontCharacterMetrics[0x41], replacement), "nongeneric owner overwrite visible through public property");
            Check(dictionary.Count == 1, "owner overwrite preserves entry count");
            generic.Add(0xffff, metrics);
            Check(owner.DeviceFontCharacterMetrics.ContainsKey(0xffff), "owner supports final BMP code");
            Check(dictionary.Select(pair => pair.Key).SequenceEqual(new[] { 0x41, 0xffff }), "owner sparse dictionary ascending enumeration");
            Check(ArgumentNull(() => dictionary.Add(0x42, null!), "value"), "owner dictionary rejects null metric");
            Check(dictionary.Count == 2, "owner rejected null is atomic");
            owner.Style = FontStyles.Italic; owner.DeviceFontName = "owner-device";
            Check(ReferenceEquals(dictionary, owner.DeviceFontCharacterMetrics), "property edits retain owner dictionary");
            Check(dictionary.Remove(0x41), "owner dictionary removes inserted code");
            Check(owner.DeviceFontCharacterMetrics[0x41] is null, "owner property reflects removal");
            dictionary.Clear();
            Check(owner.DeviceFontCharacterMetrics.Count == 0, "owner property reflects dictionary clear");
            Check(ReferenceEquals(dictionary, owner.DeviceFontCharacterMetrics), "cleared dictionary identity remains cached");
            return checks;
        }
        finally
        {
            CultureInfo.CurrentCulture = oldCulture;
            CultureInfo.CurrentUICulture = oldUI;
        }
    }

    // Keep null-argument flow isolated from Observe's known nonnull receiver.
    private static bool EqualsTypedNull(FamilyTypeface face) => face.Equals((FamilyTypeface)null!);
    private static bool EqualsObjectNull(FamilyTypeface face) => face.Equals((object)null!);

    private static bool Argument(Action action, string message)
    {
        try { action(); return false; }
        catch (ArgumentException error)
        {
            return error.GetType() == typeof(ArgumentException) && error.ParamName is null && error.Message == message;
        }
    }

    private static bool ArgumentNull(Action action, string parameter)
    {
        try { action(); return false; }
        catch (ArgumentNullException error) { return error.ParamName == parameter; }
    }

    private sealed class DerivedFace : FamilyTypeface { }
}

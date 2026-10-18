using System.Globalization;
using System.Reflection;
using System.Windows.Media;

// Expectations come from pinned WPF source and metadata, not a Windows execution oracle.
public static class CharacterMetricsOfficialCallerV2500
{
    public static int Observe()
    {
        int checks = 0;
        void Check(int number, bool condition, string label)
        {
            if (number != checks + 1 || !condition)
                throw new InvalidOperationException($"Check {number}: {label}; completed {checks}");
            checks++;
        }

        var previousCulture = CultureInfo.CurrentCulture;
        var previousUI = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            var empty = new CharacterMetrics();
            Check(1, empty.Metrics == "0,0", "default serialization");
            Check(2, empty.BlackBoxWidth == 0, "default width");
            Check(3, empty.BlackBoxHeight == 0, "default height");
            Check(4, empty.Baseline == 0, "default baseline");
            Check(5, empty.LeftSideBearing == 0, "default left");
            Check(6, empty.RightSideBearing == 0, "default right");
            Check(7, empty.TopSideBearing == 0, "default top");
            Check(8, empty.BottomSideBearing == 0, "default bottom");
            Check(9, empty.GetHashCode() == 0, "default hash");
            Check(10, new DerivedMetrics().Metrics == "0,0", "public derivation and inherited constructor");

            var all = new CharacterMetrics(" 1.25 , +2.5 , -.25 , .5 , -.75 , 1 , -2 ");
            Check(11, all.BlackBoxWidth == 1.25, "full width");
            Check(12, all.BlackBoxHeight == 2.5, "full height");
            Check(13, all.Baseline == -0.25, "full baseline");
            Check(14, all.LeftSideBearing == 0.5, "full left");
            Check(15, all.RightSideBearing == -0.75, "full right");
            Check(16, all.TopSideBearing == 1, "full top");
            Check(17, all.BottomSideBearing == -2, "full bottom");
            Check(18, all.Metrics == "1.25,2.5,-0.25,0.5,-0.75,1,-2", "full normalized output");
            Check(19, new CharacterMetrics(all.Metrics).Equals(all), "public roundtrip equality");
            Check(20, new CharacterMetrics("1,2,0.5").Metrics == "1,2,0.5", "baseline optional position");
            Check(21, new CharacterMetrics("1,2,,0.5").Metrics == "1,2,,0.5", "left optional position");
            Check(22, new CharacterMetrics("1,2,,,0.5").Metrics == "1,2,,,0.5", "right optional position");
            Check(23, new CharacterMetrics("1,2,,,,0.5").Metrics == "1,2,,,,0.5", "top optional position");
            Check(24, new CharacterMetrics("1,2,,,,,0.5").Metrics == "1,2,,,,,0.5", "bottom optional position");
            Check(25, new CharacterMetrics("1,2").Metrics == "1,2", "two required fields");
            Check(26, new CharacterMetrics("1,2,").Metrics == "1,2", "empty baseline omitted");
            Check(27, new CharacterMetrics("1,2,,,,,").Metrics == "1,2", "all empty optional fields omitted");
            Check(28, new CharacterMetrics(" 1 , 2 , , , , , ").Metrics == "1,2", "ASCII spaces on empty fields");
            Check(29, new CharacterMetrics("1,2,0,0,0,0,0").Metrics == "1,2", "explicit zero optional fields omitted");
            Check(30, new CharacterMetrics("+1.,.25,-.5").Metrics == "1,0.25,-0.5", "sign and decimal grammar");
            all.Metrics = "1,2";
            Check(31, Values(all, 1, 2, 0, 0, 0, 0, 0), "setter resets all omitted fields");
            all.Metrics = "1,2,3,4,5,6,7";
            Check(32, Values(all, 1, 2, 3, 4, 5, 6, 7), "setter assigns every field");

            Check(33, RejectAtomic(all, ""), "empty input");
            Check(34, RejectAtomic(all, " "), "spaces only input");
            Check(35, RejectAtomic(all, "1"), "missing second field");
            Check(36, RejectAtomic(all, "1,"), "empty second field");
            Check(37, RejectAtomic(all, ",2"), "empty first field");
            Check(38, RejectAtomic(all, "1,2,3,4,5,6,7,"), "eighth empty field");
            Check(39, RejectAtomic(all, "1,2,3,4,5,6,7,8"), "eighth nonempty field");
            Check(40, RejectAtomic(all, "1e0,2"), "width exponent rejected");
            Check(41, RejectAtomic(all, "1,2e0"), "height exponent rejected");
            Check(42, RejectAtomic(all, "1;2"), "semicolon rejected");
            Check(43, RejectAtomic(all, "1,2,wat"), "invalid optional number");
            Check(44, RejectAtomic(all, "\t1,2"), "leading tab rejected");
            Check(45, RejectAtomic(all, "1,2\t"), "trailing tab rejected");
            Check(46, RejectAtomic(all, "1,2,\n"), "optional newline rejected");
            Check(47, RejectAtomic(all, "1,2,1 2"), "embedded spaces rejected");
            Check(48, RejectAtomic(all, "1,2,1+"), "trailing sign rejected");
            Check(49, RejectAtomic(all, "1,2,+"), "sign alone rejected");
            Check(50, RejectAtomic(all, "1,2,."), "decimal point alone rejected");
            Check(51, RejectAtomic(all, "1,2,1e-2"), "optional exponent rejected");
            Check(52, Values(new CharacterMetrics("1,2,1,000"), 1, 2, 1, 0, 0, 0, 0), "comma remains field delimiter");
            Check(53, RejectAtomic(all, "\u00a01,2"), "nonbreaking space rejected");
            Check(54, RejectAtomic(all, "1,2,\t"), "tab optional field rejected");
            var ctorNull = Capture(() => _ = new CharacterMetrics(null!));
            Check(55, ctorNull?.GetType() == typeof(ArgumentNullException), "constructor null exact exception");
            Check(56, (ctorNull as ArgumentNullException)?.ParamName == "metrics", "constructor null parameter");
            var setterNull = Capture(() => all.Metrics = null!);
            Check(57, setterNull?.GetType() == typeof(NullReferenceException), "setter null exact exception");
            Check(58, all.Metrics == "1,2,3,4,5,6,7", "setter null preserves state");
            Check(59, !EqualsNull(all), "null equality");

            Check(60, RejectAtomic(all, "NaN,2,3,4,5,6,7"), "width NaN rejected");
            Check(61, RejectAtomic(all, "1,NaN,3,4,5,6,7"), "height NaN rejected");
            Check(62, RejectAtomic(all, "1,2,NaN,4,5,6,7"), "baseline NaN rejected");
            Check(63, RejectAtomic(all, "1,2,3,NaN,5,6,7"), "left NaN rejected");
            Check(64, RejectAtomic(all, "1,2,3,4,NaN,6,7"), "right NaN rejected");
            Check(65, RejectAtomic(all, "1,2,3,4,5,NaN,7"), "top NaN rejected");
            Check(66, RejectAtomic(all, "1,2,3,4,5,6,NaN"), "bottom NaN rejected");
            Check(67, RejectAtomic(all, "-1,2"), "negative width rejected");
            Check(68, RejectAtomic(all, "1,-2"), "negative height rejected");
            Check(69, RejectAtomic(all, "-Infinity,2"), "negative infinite width rejected");
            Check(70, RejectAtomic(all, "1,-Infinity"), "negative infinite height rejected");
            Check(71, RejectAtomic(all, "1,2,0,-2"), "negative advance via left");
            Check(72, RejectAtomic(all, "1,2,0,0,-2"), "negative advance via right");
            Check(73, RejectAtomic(all, "1,2,0,0,0,-3"), "negative advance via top");
            Check(74, RejectAtomic(all, "1,2,0,0,0,0,-3"), "negative advance via bottom");
            Check(75, Values(new CharacterMetrics("1,2,-3,-1,0,-2,0"), 1, 2, -3, -1, 0, -2, 0), "zero advances accepted");
            Check(76, Values(new CharacterMetrics("100,100,100,100,100,100,100"), 100, 100, 100, 100, 100, 100, 100), "positive bound inclusive");
            Check(77, Values(new CharacterMetrics("101,102,103,104,105,106,107"), 100, 100, 100, 100, 100, 100, 100), "finite excess all fields clamp");
            Check(78, Values(new CharacterMetrics("Infinity,Infinity,Infinity,Infinity,Infinity,Infinity,Infinity"), 100, 100, 100, 100, 100, 100, 100), "positive infinity all fields clamp");
            var overflow = new string('9', 400);
            Check(79, Values(new CharacterMetrics(string.Join(",", Enumerable.Repeat(overflow, 7))), 100, 100, 100, 100, 100, 100, 100), "numeric overflow all fields clamp");
            Check(80, Values(new CharacterMetrics("100,100,-100,-100,100,-100,100"), 100, 100, -100, -100, 100, -100, 100), "negative signed bound inclusive");
            Check(81, Values(new CharacterMetrics("100,100,-101,-102,100,-103,100"), 100, 100, -100, -100, 100, -100, 100), "negative baseline left top clamp");
            Check(82, Values(new CharacterMetrics("100,100,0,100,-101,100,-102"), 100, 100, 0, 100, -100, 100, -100), "negative right bottom clamp");
            Check(83, Values(new CharacterMetrics("100,100,-Infinity,-Infinity,100,-Infinity,100"), 100, 100, -100, -100, 100, -100, 100), "negative infinite signed fields clamp");
            Check(84, Values(new CharacterMetrics($"100,100,-{overflow},100,-{overflow},100,-{overflow}"), 100, 100, -100, 100, -100, 100, -100), "negative overflow signed fields clamp");
            var zero = new CharacterMetrics("-0,-0,-0,-0,-0,-0,-0");
            Check(85, BitConverter.DoubleToInt64Bits(zero.BlackBoxWidth) == long.MinValue && BitConverter.DoubleToInt64Bits(zero.Baseline) == long.MinValue, "signed zero bits preserved");
            Check(86, zero.Metrics == "-0,-0", "signed required zeros output and optional zeros elided");
            Check(87, zero.Equals(empty), "signed zero equality");
            Check(88, zero.GetHashCode() == 0, "signed zero hash");

            Check(89, all.Equals(all), "self equality");
            Check(90, all.Equals(new CharacterMetrics(all.Metrics)), "equal independent instance");
            Check(91, all.Equals(new DerivedMetrics { Metrics = all.Metrics }), "derived instance equality");
            Check(92, !all.Equals("1,2,3,4,5,6,7"), "different object type");
            Check(93, !all.Equals(new CharacterMetrics("9,2,3,4,5,6,7")), "width participates in equality");
            Check(94, !all.Equals(new CharacterMetrics("1,9,3,4,5,6,7")), "height participates in equality");
            Check(95, !all.Equals(new CharacterMetrics("1,2,3,9,5,6,7")), "left participates in equality");
            Check(96, !all.Equals(new CharacterMetrics("1,2,3,4,9,6,7")), "right participates in equality");
            Check(97, !all.Equals(new CharacterMetrics("1,2,3,4,5,9,7")), "top participates in equality");
            Check(98, !all.Equals(new CharacterMetrics("1,2,3,4,5,6,9")), "bottom participates in equality");
            var baseline = new CharacterMetrics("0,0,1");
            Check(99, baseline.Equals(empty) && empty.Equals(baseline), "canonical equality ignores baseline symmetrically");
            Check(100, baseline.GetHashCode() == unchecked(300 * 101 * 101 * 101 * 101), "canonical hash includes baseline");
            Check(101, baseline.GetHashCode() != empty.GetHashCode(), "equal objects retain canonical unequal baseline hash");
            Check(102, all.GetHashCode() == ExpectedHash(1, 2, 3, 4, 5, 6, 7), "seven field integer hash order");
            Check(103, new CharacterMetrics("100,100,100,100,100,100,100").GetHashCode() == ExpectedHash(100, 100, 100, 100, 100, 100, 100), "unchecked overflow hash");
            Check(104, new CharacterMetrics("1,2,-0.12345,-.25,.75,-.5,1.5").GetHashCode() == ExpectedHash(1, 2, -0.12345, -0.25, 0.75, -0.5, 1.5), "signed truncating hash");
            Check(105, new CharacterMetrics(".001,.002,.003,.004,.005,.006,.007").GetHashCode() == ExpectedHash(.001, .002, .003, .004, .005, .006, .007), "sub-ideal-unit truncating hash");
            baseline.Metrics = "0,0,2";
            Check(106, baseline.GetHashCode() == unchecked(600 * 101 * 101 * 101 * 101), "public mutation changes baseline hash");

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Check(107, CultureVector(), "French caller numeric parsing and output invariant");
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Check(108, CultureVector(), "Turkish caller numeric parsing and output invariant");
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            Check(109, CultureVector(), "Arabic caller numeric parsing and output invariant");
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            Check(110, CultureVector(), "English caller numeric parsing and output invariant");
            Check(111, Message("bad,2") == "Cannot convert string value 'bad' to type 'double'.", "neutral conversion diagnostic");
            Check(112, Message("1") == "The Metrics property of CharacterMetrics is missing a required field.", "neutral missing diagnostic");
            Check(113, Message("1,2,0,-2") == "CharacterMetrics is not valid. The horizontal advance (defined as the sum of BlackBoxWidth, LeftSideBearing, and RightSideBearing) cannot be negative.", "neutral horizontal diagnostic");
            Check(114, Message("1,2,0,0,0,-3") == "CharacterMetrics is not valid. The vertical advance (defined as the sum of BlackBoxHeight, TopSideBearing, and BottomSideBearing) cannot be negative.", "neutral vertical diagnostic");
            Check(115, Message("1,2,3,4,5,6,7,8") == "The Metrics property of CharacterMetrics has too many fields.", "neutral excess diagnostic");
            Check(116, Message("-1,2") == "'BlackBoxWidth' property value must be greater than or equal to zero.", "neutral negative diagnostic");
            Check(117, Message("1,2,NaN") == "'Baseline' property value cannot be NaN.", "neutral NaN diagnostic");
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Check(118, Message("1") == "The Metrics property of CharacterMetrics is missing a required field.", "neutral UI diagnostic independent of French numeric culture");
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            Check(119, Message("-1,NaN") == "'BlackBoxWidth' property value must be greater than or equal to zero.", "validation checks width before height");
            Check(120, Message("-1,bad") == "Cannot convert string value 'bad' to type 'double'.", "complete parsing precedes validation");

            var type = typeof(CharacterMetrics);
            const BindingFlags declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            Check(121, type.IsPublic && !type.IsSealed && !type.IsAbstract, "public derivable concrete class");
            Check(122, type.BaseType == typeof(object), "object base type");
            Check(123, type.GetInterfaces().Length == 0, "no interfaces");
            Check(124, type.GetConstructors().Length == 2, "two public constructors");
            Check(125, type.GetConstructor(Type.EmptyTypes) is { IsPublic: true }, "public default constructor shape");
            Check(126, type.GetConstructor([typeof(string)])?.GetParameters()[0].Name == "metrics", "string constructor parameter name");
            Check(127, type.GetProperties(declared).Length == 8, "eight declared public properties");
            Check(128, Property(type, "Metrics", typeof(string), true), "Metrics public getter setter shape");
            Check(129, Property(type, "BlackBoxWidth", typeof(double), false), "width getter-only shape");
            Check(130, Property(type, "BlackBoxHeight", typeof(double), false), "height getter-only shape");
            Check(131, Property(type, "Baseline", typeof(double), false), "baseline getter-only shape");
            Check(132, Property(type, "LeftSideBearing", typeof(double), false), "left getter-only shape");
            Check(133, Property(type, "RightSideBearing", typeof(double), false), "right getter-only shape");
            Check(134, Property(type, "TopSideBearing", typeof(double), false), "top getter-only shape");
            Check(135, Property(type, "BottomSideBearing", typeof(double), false), "bottom getter-only shape");
            Check(136, type.GetProperty("Metrics")?.SetMethod?.GetParameters()[0].Name == "value", "setter parameter name");
            var equals = type.GetMethod("Equals", [typeof(object)])!;
            Check(137, equals.DeclaringType == type && equals.IsVirtual && !equals.IsFinal && equals.GetBaseDefinition().DeclaringType == typeof(object), "public Equals override slot");
            Check(138, equals.GetParameters()[0].Name == "obj", "Equals parameter name");
            var hash = type.GetMethod("GetHashCode", Type.EmptyTypes)!;
            Check(139, hash.DeclaringType == type && hash.IsVirtual && !hash.IsFinal && hash.GetBaseDefinition().DeclaringType == typeof(object), "public GetHashCode override slot");
            Check(140, type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 0 && type.GetMethods(declared).Length == 11, "declared public method count and no public statics");
            return checks;
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUI;
        }
    }

    private static bool EqualsNull(CharacterMetrics value) => value.Equals(null);

    private static bool Values(CharacterMetrics value, params double[] expected) =>
        new[] { value.BlackBoxWidth, value.BlackBoxHeight, value.Baseline, value.LeftSideBearing,
            value.RightSideBearing, value.TopSideBearing, value.BottomSideBearing }.SequenceEqual(expected);

    // The helper calls only the public setter and getters; no private state inspection.
    private static bool RejectAtomic(CharacterMetrics value, string text)
    {
        var before = value.Metrics;
        var error = Capture(() => value.Metrics = text);
        return error?.GetType() == typeof(ArgumentException) &&
            ((ArgumentException)error).ParamName is null && value.Metrics == before;
    }

    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception error) { return error; }
    }

    private static string? Message(string text) => Capture(() => _ = new CharacterMetrics(text))?.Message;

    private static bool CultureVector()
    {
        var value = new CharacterMetrics("1.25,2.5,,0.125");
        return value.Metrics == "1.25,2.5,,0.125" && Values(value, 1.25, 2.5, 0, 0.125, 0, 0, 0);
    }

    private static int ExpectedHash(params double[] values)
    {
        int result = 0;
        foreach (var value in values) result = unchecked(result * 101 + (int)(value * 300));
        return result;
    }

    private static bool Property(Type type, string name, Type propertyType, bool writable)
    {
        var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        return property?.PropertyType == propertyType &&
            property.GetMethod is { IsPublic: true, IsVirtual: false } &&
            property.GetIndexParameters().Length == 0 &&
            (writable ? property.SetMethod is { IsPublic: true, IsVirtual: false } : property.SetMethod is null);
    }

    private sealed class DerivedMetrics : CharacterMetrics { }
}

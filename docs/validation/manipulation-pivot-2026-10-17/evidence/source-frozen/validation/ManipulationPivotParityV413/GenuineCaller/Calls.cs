using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Input.Manipulations;

// Independent public consumer. Compile against the official reference only.
// Guidance and product source are never executable oracle inputs.
public static class PivotReferenceCalls
{
    static readonly string[] Properties = ["X", "Y", "Radius"];
    static readonly uint[] Bits = [0x00000000, 0x80000000, 0x00000001, 0x80000001,
        0x007fffff, 0x807fffff, 0x00800000, 0x80800000, 0x3f000000, 0xbf000000,
        0x3f7fffff, 0x3f800000, 0x3f800001, 0xbf800000, 0x3fc00000, 0xbfc00000,
        0x40000000, 0xc0000000, 0x7f7fffff, 0xff7fffff,
        0x7f800000, 0xff800000, 0x7fc00000, 0xffc00000, 0x7fc12345, 0x7f800001];
    static readonly int[] EnumValues = [int.MinValue, -1, 0, 1, 2, 3, 4, 5, 6, 7, 8,
        9, 10, 11, 12, 13, 14, 15, 16, 17, 31, int.MaxValue];
    static readonly int[] Masks = [0, 1, 2, 3, 4, 8, 15, 16, -1];
    static readonly string?[] ParseInputs = [null, "", " ", "None", "TranslateX", "TranslateY",
        "Translate", "Scale", "Rotate", "All", "translatex", "TRANSLATEY", "all", " TranslateX ",
        "TranslateX, TranslateY", "Rotate, Scale, Translate", "All, None", "None, None",
        "0", "3", "15", "16", "-1", "2147483647", "-2147483648", "2147483648",
        "Unknown", "TranslateX, Unknown", "1, 2", "0x0F"];

    public static string Availability()
    {
        var rows = new Rows();
        rows.Add("construct/pivot", () => State(new ManipulationPivot2D()));
        foreach (var property in Properties)
            rows.Add("set/pivot/" + property, () =>
            {
                var actor = new ManipulationPivot2D();
                var before = State(actor);
                Set(actor, property, 2.5f);
                return new { property, supplied = Float(2.5f), before, after = State(actor) };
            });
        rows.Add("base-public-type", BaseType);
        rows.Add("enum-public-contract", EnumContract);
        rows.Add("enum-public-operations", () => new
        {
            parsed = EnumState(Enum.Parse<Manipulations2D>("TranslateX, TranslateY")),
            formatted = Manipulations2D.All.ToString("F"),
            flag = Manipulations2D.All.HasFlag(Manipulations2D.TranslateX),
        });
        return rows.Json();
    }

    public static string Run()
    {
        var rows = new Rows();
        var oldCulture = CultureInfo.CurrentCulture;
        var oldUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var culture in new[] { "", "en-US", "fr-FR", "tr-TR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                var prefix = "culture/" + (culture.Length == 0 ? "invariant" : culture);
                rows.Add(prefix + "/cultures", () => new { current = CultureInfo.CurrentCulture.Name, ui = CultureInfo.CurrentUICulture.Name });
                rows.Add(prefix + "/base-public-type", BaseType);
                rows.Add(prefix + "/pivot/default", () => State(new ManipulationPivot2D()));
                rows.Add(prefix + "/pivot/new-independent", () =>
                {
                    var first = new ManipulationPivot2D();
                    var second = new ManipulationPivot2D();
                    var firstBefore = State(first); var secondBefore = State(second);
                    var history = History(first, [("X", -3.5f), ("Y", 4.5f), ("Radius", 2.5f)]);
                    return new { firstBefore, secondBefore, history, firstAfter = State(first), secondAfter = State(second), distinct = !ReferenceEquals(first, second) };
                });
                rows.Add(prefix + "/pivot/base-reference-alias", () =>
                {
                    var actor = new ManipulationPivot2D();
                    ManipulationParameters2D alias = actor;
                    var before = State(actor);
                    var history = History((ManipulationPivot2D)alias, [("Y", -2.5f), ("Radius", 1f), ("X", F(0x80000000))]);
                    return new { before, history, sameReference = ReferenceEquals(actor, alias), after = State(actor), aliasAfter = State((ManipulationPivot2D)alias) };
                });
                foreach (var property in Properties)
                {
                    foreach (var mode in new[] { "default", "finite", "nan-payload" })
                    foreach (var bits in Bits)
                        rows.Add($"{prefix}/pivot/set/{property}/{mode}/{Hex(bits)}", () =>
                        {
                            var actor = new ManipulationPivot2D();
                            var seed = Prime(actor, mode);
                            return new { seed, step = Step(actor, property, F(bits)) };
                        });
                    rows.Add($"{prefix}/pivot/history/{property}/repeat-zero-reject-recover", () =>
                    {
                        var actor = new ManipulationPivot2D();
                        var seed = Prime(actor, "finite");
                        return new { seed, history = History(actor, new uint[] {
                            0x40000000, 0x40000000, 0x00000000, 0x80000000, 0x00000000,
                            0x40000000, 0x80000000, 0x00000000, 0x80000000,
                            0x7f800000, 0x40000000, 0xff800000, 0x3f800000, 0x3f800000 }
                            .Select(bits => (property, F(bits)))) };
                    });
                    rows.Add($"{prefix}/pivot/history/{property}/boundary-forward-reverse", () =>
                    {
                        var actor = new ManipulationPivot2D();
                        return History(actor, Bits.Concat(Bits.Reverse()).Concat(new uint[] { 0x3f800000, 0x40000000 })
                            .Select(bits => (property, F(bits))));
                    });
                    rows.Add($"{prefix}/pivot/history/{property}/nan-payload-retention", () =>
                    {
                        var actor = new ManipulationPivot2D();
                        return History(actor, new uint[] { 0x7fc00000, 0xffc00000, 0x7fc12345,
                            0x7fc12345, 0x7f800001, 0x7f800000, 0xff800000, 0x3f800000, 0x7fc12345 }
                            .Select(bits => (property, F(bits))));
                    });
                }
                foreach (var first in Properties)
                foreach (var second in Properties)
                foreach (var bits in new uint[] { 0x80000000, 0x3f7fffff, 0x3f800000, 0x7fc12345 })
                    rows.Add($"{prefix}/pivot/ordered-pair/{first}/{second}/{Hex(bits)}", () =>
                    {
                        var actor = new ManipulationPivot2D();
                        var seed = Prime(actor, "finite");
                        return new { seed, history = History(actor, [
                            (first, F(bits)), (second, 3.5f), (first, F(bits)), (first, F(bits)),
                            (second, F(0xff800000)), (first, F(bits)), (second, F(0x7fc12345)),
                            (first, 1.5f), (second, 2.5f)]) };
                    });
                foreach (var reverse in new[] { false, true })
                    rows.Add($"{prefix}/pivot/history/lifecycle/{reverse}", () =>
                    {
                        var actor = new ManipulationPivot2D();
                        var order = reverse ? Properties.Reverse().ToArray() : Properties;
                        var steps = new List<(string, float)>();
                        foreach (var property in order) steps.Add((property, 2.5f));
                        foreach (var property in order) steps.Add((property, F(0x7fc12345)));
                        foreach (var property in order) steps.Add((property, F(0x7f800000)));
                        foreach (var property in order) steps.Add((property, -1f));
                        foreach (var property in order) steps.Add((property, 1f));
                        return History(actor, steps);
                    });
                rows.Add(prefix + "/enum/contract", EnumContract);
                foreach (var value in EnumValues)
                    rows.Add(prefix + "/enum/value/" + I(value), () => EnumObservation((Manipulations2D)value));
                for (var index = 0; index < ParseInputs.Length; index++)
                foreach (var ignoreCase in new[] { false, true })
                {
                    var input = ParseInputs[index];
                    rows.Add($"{prefix}/enum/parse/{index:D2}/{ignoreCase}", () => new
                    {
                        input, ignoreCase,
                        generic = Attempt(() => EnumState(Enum.Parse<Manipulations2D>(input!, ignoreCase))),
                        nonGeneric = Attempt(() => EnumState((Manipulations2D)Enum.Parse(typeof(Manipulations2D), input!, ignoreCase))),
                        tryParse = TryParse(input, ignoreCase),
                    });
                }
            }
        }
        finally { CultureInfo.CurrentCulture = oldCulture; CultureInfo.CurrentUICulture = oldUiCulture; }
        return rows.Json();
    }

    static object BaseType() => new
    {
        type = typeof(ManipulationParameters2D).FullName,
        isAbstract = typeof(ManipulationParameters2D).IsAbstract,
        pivotType = typeof(ManipulationPivot2D).FullName,
        pivotBase = typeof(ManipulationPivot2D).BaseType?.FullName,
        pivotSealed = typeof(ManipulationPivot2D).IsSealed,
        assignable = (object)new ManipulationPivot2D() is ManipulationParameters2D,
    };
    static object EnumContract() => new
    {
        type = typeof(Manipulations2D).FullName,
        underlyingType = Enum.GetUnderlyingType(typeof(Manipulations2D)).FullName,
        flags = typeof(Manipulations2D).IsDefined(typeof(FlagsAttribute), false),
        names = Enum.GetNames<Manipulations2D>(),
        values = Enum.GetValues<Manipulations2D>().Select(EnumState).ToArray(),
        // Runtime public fields distinguish actor declarations from inlined reference constants.
        runtimeFields = typeof(Manipulations2D).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .OrderBy(field => field.Name, StringComparer.Ordinal)
            .Select(field => new { name = field.Name, value = field.GetRawConstantValue() }).ToArray(),
        compileReferenceConstants = new[] {
            new { name = nameof(Manipulations2D.None), value = (int)Manipulations2D.None },
            new { name = nameof(Manipulations2D.TranslateX), value = (int)Manipulations2D.TranslateX },
            new { name = nameof(Manipulations2D.TranslateY), value = (int)Manipulations2D.TranslateY },
            new { name = nameof(Manipulations2D.Translate), value = (int)Manipulations2D.Translate },
            new { name = nameof(Manipulations2D.Scale), value = (int)Manipulations2D.Scale },
            new { name = nameof(Manipulations2D.Rotate), value = (int)Manipulations2D.Rotate },
            new { name = nameof(Manipulations2D.All), value = (int)Manipulations2D.All } },
    };
    static object EnumObservation(Manipulations2D value) => new
    {
        supplied = EnumState(value), name = Enum.GetName(value), defined = Enum.IsDefined(value),
        defaultText = value.ToString(),
        formats = new string?[] { null, "", "G", "g", "F", "f", "D", "d", "X", "x", "Q", "GG" }
            .Select(format => new { format, instance = Attempt(() => value.ToString(format)),
                bcl = Attempt(() => Enum.Format(typeof(Manipulations2D), value, format!)) }).ToArray(),
        masks = Masks.Select(mask => {
            var other = (Manipulations2D)mask;
            return new { mask = EnumState(other), hasFlag = value.HasFlag(other),
                and = EnumState(value & other), or = EnumState(value | other), xor = EnumState(value ^ other) };
        }).ToArray(),
        complement = EnumState(~value),
        roundTrip = Attempt(() => EnumState(Enum.Parse<Manipulations2D>(value.ToString(), false))),
    };
    static object TryParse(string? input, bool ignoreCase)
    {
        var success = Enum.TryParse<Manipulations2D>(input, ignoreCase, out var value);
        return new { success, value = EnumState(value) };
    }
    static object EnumState(Manipulations2D value) => new
    {
        type = typeof(Manipulations2D).FullName, value = (int)value,
        bits = unchecked((uint)(int)value).ToString("x8", CultureInfo.InvariantCulture),
    };
    static object Prime(ManipulationPivot2D actor, string mode) => mode switch
    {
        "default" => History(actor, []),
        "finite" => History(actor, [("X", -3.5f), ("Y", 4.5f), ("Radius", 2.5f)]),
        "nan-payload" => History(actor, [("X", F(0x7fc12345)), ("Y", F(0xffc00000)), ("Radius", F(0x7f800001))]),
        _ => throw new ArgumentException("Unknown caller seed mode.", nameof(mode)),
    };
    static object History(ManipulationPivot2D actor, IEnumerable<(string property, float value)> steps)
    {
        var before = State(actor);
        var observations = new List<object>();
        foreach (var (property, value) in steps) observations.Add(Step(actor, property, value));
        return new { before, steps = observations, after = State(actor) };
    }
    static object Step(ManipulationPivot2D actor, string property, float value)
    {
        var before = State(actor);
        var assignment = Attempt(() => { Set(actor, property, value); return State(actor); });
        return new { property, supplied = Float(value), before, assignment, after = State(actor) };
    }
    static void Set(ManipulationPivot2D actor, string property, float value)
    {
        switch (property)
        {
            case "X": actor.X = value; break;
            case "Y": actor.Y = value; break;
            case "Radius": actor.Radius = value; break;
            default: throw new ArgumentException("Unknown caller property.", nameof(property));
        }
    }
    static object State(ManipulationPivot2D actor) => new
    {
        type = typeof(ManipulationPivot2D).FullName,
        properties = new[] { new { name = "X", value = Float(actor.X) },
            new { name = "Y", value = Float(actor.Y) }, new { name = "Radius", value = Float(actor.Radius) } },
    };
    static string I(int value) => value.ToString(CultureInfo.InvariantCulture);
    static string Hex(uint bits) => bits.ToString("x8", CultureInfo.InvariantCulture);
    static float F(uint bits) => BitConverter.Int32BitsToSingle(unchecked((int)bits));
    static object Float(float value) => new { type = typeof(float).FullName, value = value.ToString("R", CultureInfo.InvariantCulture), bits = Hex(unchecked((uint)BitConverter.SingleToInt32Bits(value))) };
    static object? Actual(object? value) => value is float f ? Float(f) : value is null ? null : new { type = value.GetType().AssemblyQualifiedName, value = Convert.ToString(value, CultureInfo.InvariantCulture) };
    static object Diagnostic(Exception exception) => new
    {
        type = exception.GetType().AssemblyQualifiedName, message = exception.Message, hresult = exception.HResult,
        parameter = (exception as ArgumentException)?.ParamName,
        actualValue = exception is ArgumentOutOfRangeException range ? Actual(range.ActualValue) : null,
        stack = exception.StackTrace, inner = exception.InnerException is null ? null : Diagnostic(exception.InnerException),
        loaderExceptions = exception is ReflectionTypeLoadException load ? load.LoaderExceptions.Select(e => e is null ? null : Diagnostic(e)).ToArray() : null,
        aggregateExceptions = exception is AggregateException aggregate ? aggregate.InnerExceptions.Select(Diagnostic).ToArray() : null,
    };
    static object Attempt(Func<object?> action)
    {
        try { return new { result = action(), error = (object?)null }; }
        catch (Exception exception) { return new { result = (object?)null, error = Diagnostic(exception) }; }
    }
    sealed class Rows
    {
        readonly List<object> rows = [];
        readonly HashSet<string> ids = new(StringComparer.Ordinal);
        public void Add(string id, Func<object?> action)
        {
            if (!ids.Add(id)) throw new InvalidOperationException("Duplicate observation ID: " + id);
            rows.Add(new { id, observation = Attempt(action) });
        }
        public string Json() => JsonSerializer.Serialize(rows);
    }
}

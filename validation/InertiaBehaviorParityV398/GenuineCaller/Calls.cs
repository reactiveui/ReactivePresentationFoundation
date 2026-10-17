using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Input.Manipulations;

// Independent public caller compiled only against the official reference and BCL.
// No guidance source, product reference, private member, processor, or native entry point.
public static class InertiaReferenceCalls
{
    static readonly string[] Kinds = ["expansion", "rotation", "translation"];
    static readonly uint[] Bits = [0x00000000, 0x80000000, 0x00000001, 0x80000001,
        0x007fffff, 0x807fffff, 0x00800000, 0x80800000, 0x3f000000, 0xbf000000,
        0x3f7fffff, 0x3f800000, 0x3f800001, 0xbf800000, 0x3fc00000, 0xbfc00000,
        0x40000000, 0xc0000000, 0x7f7fffff, 0xff7fffff,
        0x7f800000, 0xff800000, 0x7fc00000, 0xffc00000, 0x7fc12345, 0x7f800001];

    public static string Availability()
    {
        var rows = new Rows();
        foreach (var kind in Kinds)
        {
            rows.Add("construct/" + kind, () => Create(kind).State());
            foreach (var property in Properties(kind))
                rows.Add("set/" + kind + "/" + property, () =>
                {
                    var actor = Create(kind);
                    var before = actor.State();
                    actor.Set(property, 2.5f);
                    return new { before, after = actor.State() };
                });
        }
        rows.Add("base-public-type", () => new
        {
            type = typeof(InertiaParameters2D).FullName,
            isAbstract = typeof(InertiaParameters2D).IsAbstract,
            expansionAssignable = (object)new InertiaExpansionBehavior2D() is InertiaParameters2D,
            rotationAssignable = (object)new InertiaRotationBehavior2D() is InertiaParameters2D,
            translationAssignable = (object)new InertiaTranslationBehavior2D() is InertiaParameters2D,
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
                foreach (var kind in Kinds)
                {
                    rows.Add(prefix + "/" + kind + "/default", () => Create(kind).State());
                    foreach (var property in Properties(kind))
                    {
                        foreach (var mode in new[] { "default", "targets", "deceleration" })
                        foreach (var bits in Bits)
                            rows.Add($"{prefix}/{kind}/set/{property}/{mode}/{Hex(bits)}", () =>
                            {
                                var actor = Create(kind);
                                Prime(actor, mode);
                                return Step(actor, property, F(bits));
                            });
                        rows.Add($"{prefix}/{kind}/history/{property}/repeat-zero-reject-recover", () =>
                        {
                            var actor = Create(kind);
                            Prime(actor, "targets");
                            return History(actor, new uint[] { 0x40000000, 0x40000000, 0x00000000, 0x80000000,
                                0x00000000, 0x40000000, 0x80000000, 0x00000000, 0x80000000, 0x80000001, 0x00000001, 0x7fc12345, 0x40000000, 0x7f7fffff, 0x7f7fffff }
                                .Select(bits => (property, F(bits))));
                        });
                        rows.Add($"{prefix}/{kind}/history/{property}/boundary-forward-reverse", () =>
                        {
                            var actor = Create(kind);
                            Prime(actor, "deceleration");
                            return History(actor, Bits.Concat(Bits.Reverse()).Concat(new uint[] { 0x40000000, 0x40000000 })
                                .Select(bits => (property, F(bits))));
                        });
                    }
                    // Bounded ordered target/deceleration pairs, including same-target assignments.
                    foreach (var first in Desired(kind))
                    foreach (var second in Desired(kind))
                    foreach (var bits in new uint[] { 0x00000000, 0x80000000, 0x3f800000, 0x7f7fffff })
                        rows.Add($"{prefix}/{kind}/reset/{first}/{second}/{Hex(bits)}", () =>
                        {
                            var actor = Create(kind);
                            Prime(actor, "targets");
                            return History(actor, new (string, float)[] {
                                (first, F(bits)), (second, 3.5f), (first, F(bits)),
                                (first, F(bits)), (second, F(0xff800000)), (first, F(bits)),
                                ("DesiredDeceleration", 1.5f), (second, 2.5f), (first, F(bits)),
                            });
                        });
                    rows.Add($"{prefix}/{kind}/history/lifecycle", () => Lifecycle(kind));
                }
                foreach (var pair in new (uint x, uint y)[] {
                    (0x00000000, 0x80000000), (0x3f800000, 0xbf800000),
                    (0x7f7fffff, 0xff7fffff), (0x00000001, 0x80000001) })
                foreach (var reverse in new[] { false, true })
                    rows.Add($"{prefix}/expansion/history/axes/{Hex(pair.x)}/{Hex(pair.y)}/{reverse}", () =>
                    {
                        var actor = Create("expansion");
                        var a = reverse ? "DesiredExpansionY" : "DesiredExpansionX";
                        var b = reverse ? "DesiredExpansionX" : "DesiredExpansionY";
                        return History(actor, new (string, float)[] {
                            ("InitialRadius", 2.5f), ("InitialVelocityX", F(pair.x)), ("InitialVelocityY", F(pair.y)),
                            ("DesiredDeceleration", 0.5f), (a, 4.5f), (b, 7.5f),
                            ("InitialVelocityX", -3.5f), ("InitialVelocityY", 6.5f), (a, 4.5f),
                            ("DesiredDeceleration", 0.5f), (b, 7.5f), ("DesiredDeceleration", 0.5f),
                            ("InitialRadius", F(0x3f7fffff)), ("InitialVelocityX", F(0x7fc12345)),
                            ("InitialVelocityY", F(0x7f800000)), (a, F(0x80000001)), (b, 0),
                            ("InitialRadius", 1), ("InitialVelocityX", F(pair.y)), ("InitialVelocityY", F(pair.x)),
                        });
                    });
            }
        }
        finally { CultureInfo.CurrentCulture = oldCulture; CultureInfo.CurrentUICulture = oldUiCulture; }
        return rows.Json();
    }

    static object Lifecycle(string kind)
    {
        var actor = Create(kind);
        var steps = new List<(string, float)>();
        foreach (var property in Properties(kind)) steps.Add((property, 2.5f));
        foreach (var property in Properties(kind)) steps.Add((property, F(0x7fc12345)));
        foreach (var property in Properties(kind).Reverse()) steps.Add((property, 3.5f));
        foreach (var property in Properties(kind)) steps.Add((property, F(0xff800000)));
        foreach (var property in Desired(kind)) { steps.Add((property, 0)); steps.Add((property, F(0x80000000))); }
        foreach (var property in Properties(kind).Where(p => p.StartsWith("Initial", StringComparison.Ordinal)))
        {
            steps.Add((property, 1)); steps.Add((property, 1));
        }
        return History(actor, steps);
    }

    static object History(Actor actor, IEnumerable<(string property, float value)> steps)
    {
        var before = actor.State();
        var observations = new List<object>();
        foreach (var (property, value) in steps) observations.Add(Step(actor, property, value));
        return new { before, steps = observations, after = actor.State() };
    }
    static object Step(Actor actor, string property, float value)
    {
        var before = actor.State();
        var assignment = Attempt(() => { actor.Set(property, value); return actor.State(); });
        return new { property, supplied = Float(value), before, assignment, after = actor.State() };
    }
    static void Prime(Actor actor, string mode)
    {
        if (mode == "default") return;
        foreach (var property in Properties(actor.Kind).Where(p => p.StartsWith("Initial", StringComparison.Ordinal)))
            actor.Set(property, property == "InitialRadius" ? 2.5f : property.EndsWith("Y", StringComparison.Ordinal) ? -3.5f : 1.5f);
        actor.Set("DesiredDeceleration", 0.5f);
        int index = 0;
        foreach (var property in Desired(actor.Kind).Where(p => p != "DesiredDeceleration")) actor.Set(property, 4.5f + index++);
        if (mode == "deceleration") actor.Set("DesiredDeceleration", 0.5f);
    }
    static string[] Properties(string kind) => kind switch {
        "expansion" => ["InitialRadius", "DesiredDeceleration", "DesiredExpansionX", "DesiredExpansionY", "InitialVelocityX", "InitialVelocityY"],
        "rotation" => ["DesiredDeceleration", "DesiredRotation", "InitialVelocity"],
        "translation" => ["DesiredDeceleration", "DesiredDisplacement", "InitialVelocityX", "InitialVelocityY"],
        _ => throw new ArgumentException("Unknown caller kind.", nameof(kind)),
    };
    static string[] Desired(string kind) => Properties(kind).Where(p => p.StartsWith("Desired", StringComparison.Ordinal)).ToArray();
    static Actor Create(string kind) => kind switch { "expansion" => new Expansion(), "rotation" => new Rotation(), "translation" => new Translation(), _ => throw new ArgumentException("Unknown caller kind.", nameof(kind)) };
    abstract class Actor(string kind)
    {
        public string Kind => kind;
        public abstract void Set(string property, float value);
        public abstract float Get(string property);
        public abstract string TypeName { get; }
        public object State() => new { type = TypeName, properties = Properties(Kind).Select(name => new { name, value = Float(Get(name)) }).ToArray() };
    }
    sealed class Expansion : Actor
    {
        readonly InertiaExpansionBehavior2D value = new();
        public Expansion() : base("expansion") { }
        public override string TypeName => typeof(InertiaExpansionBehavior2D).FullName!;
        public override float Get(string property) => property switch {
            "InitialRadius" => value.InitialRadius, "DesiredDeceleration" => value.DesiredDeceleration,
            "DesiredExpansionX" => value.DesiredExpansionX, "DesiredExpansionY" => value.DesiredExpansionY,
            "InitialVelocityX" => value.InitialVelocityX, "InitialVelocityY" => value.InitialVelocityY,
            _ => throw new ArgumentException("Unknown expansion caller property.", nameof(property)),
        };
        public override void Set(string property, float supplied)
        {
            switch (property) {
                case "InitialRadius": value.InitialRadius = supplied; break;
                case "DesiredDeceleration": value.DesiredDeceleration = supplied; break;
                case "DesiredExpansionX": value.DesiredExpansionX = supplied; break;
                case "DesiredExpansionY": value.DesiredExpansionY = supplied; break;
                case "InitialVelocityX": value.InitialVelocityX = supplied; break;
                case "InitialVelocityY": value.InitialVelocityY = supplied; break;
                default: throw new ArgumentException("Unknown expansion caller property.", nameof(property));
            }
        }
    }
    sealed class Rotation : Actor
    {
        readonly InertiaRotationBehavior2D value = new();
        public Rotation() : base("rotation") { }
        public override string TypeName => typeof(InertiaRotationBehavior2D).FullName!;
        public override float Get(string property) => property switch {
            "DesiredDeceleration" => value.DesiredDeceleration, "DesiredRotation" => value.DesiredRotation,
            "InitialVelocity" => value.InitialVelocity,
            _ => throw new ArgumentException("Unknown rotation caller property.", nameof(property)),
        };
        public override void Set(string property, float supplied)
        {
            switch (property) {
                case "DesiredDeceleration": value.DesiredDeceleration = supplied; break;
                case "DesiredRotation": value.DesiredRotation = supplied; break;
                case "InitialVelocity": value.InitialVelocity = supplied; break;
                default: throw new ArgumentException("Unknown rotation caller property.", nameof(property));
            }
        }
    }
    sealed class Translation : Actor
    {
        readonly InertiaTranslationBehavior2D value = new();
        public Translation() : base("translation") { }
        public override string TypeName => typeof(InertiaTranslationBehavior2D).FullName!;
        public override float Get(string property) => property switch {
            "DesiredDeceleration" => value.DesiredDeceleration, "DesiredDisplacement" => value.DesiredDisplacement,
            "InitialVelocityX" => value.InitialVelocityX, "InitialVelocityY" => value.InitialVelocityY,
            _ => throw new ArgumentException("Unknown translation caller property.", nameof(property)),
        };
        public override void Set(string property, float supplied)
        {
            switch (property) {
                case "DesiredDeceleration": value.DesiredDeceleration = supplied; break;
                case "DesiredDisplacement": value.DesiredDisplacement = supplied; break;
                case "InitialVelocityX": value.InitialVelocityX = supplied; break;
                case "InitialVelocityY": value.InitialVelocityY = supplied; break;
                default: throw new ArgumentException("Unknown translation caller property.", nameof(property));
            }
        }
    }
    static string Hex(uint bits) => bits.ToString("x8", CultureInfo.InvariantCulture);
    static float F(uint bits) => BitConverter.Int32BitsToSingle(unchecked((int)bits));
    static object Float(float value) => new { type = typeof(float).FullName, value = value.ToString("R", CultureInfo.InvariantCulture), bits = Hex(unchecked((uint)BitConverter.SingleToInt32Bits(value))) };
    static object? Actual(object? value) => value is float f ? Float(f) : value is null ? null : new { type = value.GetType().AssemblyQualifiedName, value = Convert.ToString(value, CultureInfo.InvariantCulture) };
    static object Diagnostic(Exception exception) => new {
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

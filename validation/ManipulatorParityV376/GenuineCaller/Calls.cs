using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Input.Manipulations;

// Independent direct public caller. Guidance is not compiled or executed here.
public static class ManipulatorReferenceCalls
{
    static readonly uint[] FiniteBits = [0x00000000, 0x80000000, 0x00000001, 0x80000001,
        0x007fffff, 0x807fffff, 0x00800000, 0x80800000, 0x3f7fffff, 0x3f800000,
        0x3f800001, 0xbf800000, 0x3fc00000, 0xbfc00000, 0x7f7fffff, 0xff7fffff];
    static readonly uint[] InvalidBits = [0x7f800000, 0xff800000, 0x7fc00000, 0xffc00000, 0x7fc12345, 0x7f800001];
    static readonly int[] Ids = [int.MinValue, -1, 0, 1, int.MaxValue];

    public static string Availability()
    {
        var rows = new Rows();
        rows.Add("default", () => State(default));
        rows.Add("constructor", () => State(new Manipulator2D(7, 1.5f, -2.5f)));
        rows.Add("set-id", () => { var a = new Manipulator2D(7, 1.5f, -2.5f); a.Id = int.MinValue; return State(a); });
        rows.Add("set-x", () => { var a = new Manipulator2D(7, 1.5f, -2.5f); a.X = F(0x80000000); return State(a); });
        rows.Add("set-y", () => { var a = new Manipulator2D(7, 1.5f, -2.5f); a.Y = F(0x00000001); return State(a); });
        rows.Add("copy", () => { var a = new Manipulator2D(7, 1.5f, -2.5f); var b = a; b.Id = 8; return new { original = State(a), copy = State(b) }; });
        rows.Add("object-equals", () => new Manipulator2D(7, 1.5f, -2.5f).Equals((object)new Manipulator2D(7, 1.5f, -2.5f)));
        rows.Add("operators", () => { var a = new Manipulator2D(7, 1.5f, -2.5f); var b = new Manipulator2D(8, 1.5f, -2.5f); return new { equal = a == b, unequal = a != b }; });
        rows.Add("hash", () => Hash(new Manipulator2D(7, 1.5f, -2.5f)));
        rows.Add("binding", () => new { type = typeof(Manipulator2D).AssemblyQualifiedName, location = typeof(Manipulator2D).Assembly.Location });
        return rows.Json();
    }

    public static string Run()
    {
        var rows = new Rows();
        var oldCulture = CultureInfo.CurrentCulture;
        var oldUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var cultureName in new[] { "", "en-US", "fr-FR", "tr-TR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
                var prefix = "culture/" + (cultureName.Length == 0 ? "invariant" : cultureName);
                rows.Add(prefix + "/cultures", () => new { current = CultureInfo.CurrentCulture.Name, ui = CultureInfo.CurrentUICulture.Name });
                rows.Add(prefix + "/default", () => State(default));
                rows.Add(prefix + "/new-empty", () => State(new Manipulator2D()));
                // Full ordered coordinate cross product observes both-invalid validation order.
                foreach (var id in Ids)
                foreach (var xb in FiniteBits.Concat(InvalidBits))
                foreach (var yb in FiniteBits.Concat(InvalidBits))
                {
                    var x = F(xb); var y = F(yb);
                    rows.Add($"{prefix}/ctor/{I(id)}/{Hex(xb)}/{Hex(yb)}", () => new
                    {
                        input = InputState(id, x, y), actor = State(new Manipulator2D(id, x, y)),
                    });
                }
                foreach (var bits in FiniteBits.Concat(InvalidBits))
                {
                    var value = F(bits);
                    foreach (var axis in new[] { "X", "Y" })
                    {
                        rows.Add($"{prefix}/set/{axis}/{Hex(bits)}", () =>
                        {
                            var a = new Manipulator2D(17, -1.5f, 2.5f);
                            var before = State(a);
                            var assignment = Attempt(() => { if (axis == "X") a.X = value; else a.Y = value; return State(a); });
                            return new { supplied = Float(value), before, assignment, after = State(a) };
                        });
                    }
                }
                foreach (var id in Ids)
                {
                    rows.Add($"{prefix}/set-id/{I(id)}", () =>
                    {
                        var a = new Manipulator2D(17, F(0x80000000), F(0x80000001));
                        var before = State(a); a.Id = id;
                        return new { supplied = id, before, after = State(a) };
                    });
                }
                var samples = new List<(string name, Manipulator2D value)> { ("default", default) };
                foreach (var bits in FiniteBits)
                {
                    samples.Add(("x/" + Hex(bits), new Manipulator2D(17, F(bits), -2.5f)));
                    samples.Add(("y/" + Hex(bits), new Manipulator2D(17, 1.5f, F(bits))));
                }
                foreach (var id in Ids) samples.Add(("id/" + I(id), new Manipulator2D(id, 1.5f, -2.5f)));
                samples.Add(("both-positive-zero", new Manipulator2D(0, F(0x00000000), F(0x00000000))));
                samples.Add(("both-negative-zero", new Manipulator2D(0, F(0x80000000), F(0x80000000))));
                foreach (var sample in samples)
                {
                    var a = sample.value;
                    rows.Add(prefix + "/state/" + sample.name, () => new { actor = State(a), hash = Hash(a) });
                    rows.Add(prefix + "/object/" + sample.name, () => new
                    {
                        nullValue = a.Equals(null), unrelated = a.Equals(new object()), integer = a.Equals((object)a.Id),
                        text = a.Equals((object)"Manipulator2D"), boxed = a.Equals((object)a),
                    });
                    foreach (var other in samples)
                    {
                        var b = other.value;
                        rows.Add($"{prefix}/equality/{sample.name}/{other.name}", () => new
                        {
                            left = State(a), right = State(b), equal = a == b, unequal = a != b,
                            boxed = a.Equals((object)b), reverseBoxed = b.Equals((object)a),
                            hashEqual = a.GetHashCode() == b.GetHashCode(),
                        });
                    }
                    foreach (var field in new[] { "Id", "X", "Y" })
                    {
                        rows.Add($"{prefix}/copy-box/{sample.name}/{field}", () =>
                        {
                            var original = a; var copy = original; object box = original;
                            var before = State(original);
                            if (field == "Id") original.Id = original.Id == int.MaxValue ? int.MinValue : int.MaxValue;
                            else if (field == "X") original.X = 42.5f;
                            else original.Y = -43.5f;
                            return new { before, original = State(original), copy = State(copy), boxed = State((Manipulator2D)box),
                                copyEqualsBox = copy.Equals(box), originalEqualsBox = original.Equals(box) };
                        });
                    }
                }
            }
        }
        finally { CultureInfo.CurrentCulture = oldCulture; CultureInfo.CurrentUICulture = oldUiCulture; }
        return rows.Json();
    }

    static string I(int value) => value.ToString(CultureInfo.InvariantCulture);
    static string Hex(uint bits) => bits.ToString("x8", CultureInfo.InvariantCulture);
    static float F(uint bits) => BitConverter.Int32BitsToSingle(unchecked((int)bits));
    static object Float(float value) => new { type = typeof(float).FullName, value = value.ToString("R", CultureInfo.InvariantCulture), bits = Hex(unchecked((uint)BitConverter.SingleToInt32Bits(value))) };
    static object InputState(int id, float x, float y) => new { id, x = Float(x), y = Float(y) };
    static object State(Manipulator2D value) => new { type = typeof(Manipulator2D).FullName, id = value.Id, x = Float(value.X), y = Float(value.Y) };
    static object Hash(Manipulator2D value)
    {
        var first = value.GetHashCode(); var second = value.GetHashCode(); var copy = value;
        var idHash = value.Id.GetHashCode(); var xHash = value.X.GetHashCode(); var yHash = value.Y.GetHashCode();
        return new { first, second, copy = copy.GetHashCode(), boxed = ((object)value).GetHashCode(), idHash, xHash, yHash,
            bclFieldXor = idHash ^ xHash ^ yHash, matchesBclFieldXor = first == (idHash ^ xHash ^ yHash) };
    }
    static object? Actual(object? value) => value is float f ? Float(f) : value is null ? null : new { type = value.GetType().AssemblyQualifiedName, value = Convert.ToString(value, CultureInfo.InvariantCulture) };
    static object Diagnostic(Exception exception) => new
    {
        type = exception.GetType().AssemblyQualifiedName, message = exception.Message, hresult = exception.HResult,
        parameter = (exception as ArgumentException)?.ParamName,
        actualValue = exception is ArgumentOutOfRangeException range ? Actual(range.ActualValue) : null,
        stack = exception.StackTrace,
        inner = exception.InnerException is null ? null : Diagnostic(exception.InnerException),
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

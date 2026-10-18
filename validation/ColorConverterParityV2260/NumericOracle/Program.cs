// Source-derived oracle driver. Only CanonicalColor.cs / pinned FloatUtil supply
// expectations. No candidate product assembly is loaded or referenced.
using System.Globalization;
using System.Runtime.InteropServices;
using FrozenNumericVectors;

static class Program
{
    static uint Parse(string value) => uint.Parse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    static float Single(string value) => BitConverter.UInt32BitsToSingle(Parse(value));
    static string Bits(float value) => float.IsNaN(value) ? "nan" : BitConverter.SingleToUInt32Bits(value).ToString("X8", CultureInfo.InvariantCulture);

    static Color Construct(string[] row, int kindIndex)
    {
        string kind = row[kindIndex];
        string a = row[kindIndex + 1], r = row[kindIndex + 2], g = row[kindIndex + 3], b = row[kindIndex + 4];
        if (kind == "D") return default;
        if (kind == "ARGB") return Color.FromArgb((byte)Parse(a), (byte)Parse(r), (byte)Parse(g), (byte)Parse(b));
        if (kind == "SC") return Color.FromScRgb(Single(a), Single(r), Single(g), Single(b));
        if (kind == "SETSC")
        {
            Color value = default;
            value.ScA = Single(a); value.ScR = Single(r); value.ScG = Single(g); value.ScB = Single(b);
            return value;
        }
        if (kind == "SCSETARGB")
        {
            Color value = Color.FromScRgb(0, 0, 0, 0);
            value.A = (byte)Parse(a); value.R = (byte)Parse(r); value.G = (byte)Parse(g); value.B = (byte)Parse(b);
            return value;
        }
        throw new InvalidOperationException(kind);
    }

    static string[] Snapshot(Color value) => new[]
    {
        value.A.ToString(CultureInfo.InvariantCulture), value.R.ToString(CultureInfo.InvariantCulture),
        value.G.ToString(CultureInfo.InvariantCulture), value.B.ToString(CultureInfo.InvariantCulture),
        Bits(value.ScA), Bits(value.ScR), Bits(value.ScG), Bits(value.ScB)
    };

    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        if (Environment.Version != new Version(10, 0, 13))
            throw new InvalidOperationException($"Required runtime 10.0.13, actual {Environment.Version}");
        if (args.Length != 0 && !(args.Length == 1 && args[0] == "--keys"))
            throw new ArgumentException("Supported option: --keys (emit ordered row IDs instead of CSV)");
        Console.Error.WriteLine($"SOURCE-EXTRACTED ORACLE; NOT WINDOWS WPF EXECUTION; runtime={RuntimeInformation.FrameworkDescription}; os={RuntimeInformation.OSDescription}; arch={RuntimeInformation.ProcessArchitecture}");
        bool keysOnly = args.Length == 1;
        if (!keysOnly) Console.WriteLine(VectorSpec.Header);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (string[] prefix in VectorSpec.Rows())
        {
            if (prefix.Length != 15 || !keys.Add(prefix[0])) throw new InvalidOperationException("Malformed or duplicate input specification");
            if (keysOnly) { Console.WriteLine(prefix[0]); continue; }
            Color left = Construct(prefix, 3);
            var output = new List<string>(prefix);
            if (prefix[1] == "AreClose")
            {
                output.Add(Color.AreClose(left, Construct(prefix, 9)) ? "true" : "false");
                output.AddRange(Enumerable.Repeat("-", 17));
            }
            else
            {
                Color result = prefix[1] switch
                {
                    "Add" => Color.Add(left, Construct(prefix, 9)),
                    "Subtract" => Color.Subtract(left, Construct(prefix, 9)),
                    "Plus" => left + Construct(prefix, 9),
                    "Minus" => left - Construct(prefix, 9),
                    "Multiply" => Color.Multiply(left, Single(prefix[14])),
                    "Times" => left * Single(prefix[14]),
                    _ => throw new InvalidOperationException(prefix[1])
                };
                output.Add("-");
                output.AddRange(Snapshot(result));
                output.Add(result.isFromScRgb ? "sc" : "byte");
                result.Clamp();
                output.AddRange(Snapshot(result));
            }
            if (output.Count != 33) throw new InvalidOperationException("Malformed output width");
            Console.WriteLine(string.Join(',', output));
        }
        if (keys.Count != VectorSpec.ExpectedCount) throw new InvalidOperationException("Unexpected vector count");
        Console.Error.WriteLine($"rows={keys.Count}; expected={VectorSpec.ExpectedCount}; NaN outputs use classification; signed zero uses exact bits");
        return 0;
    }
}

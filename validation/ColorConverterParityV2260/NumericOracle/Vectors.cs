// Test-input specification only: no product reference, oracle arithmetic, or expected values.
namespace FrozenNumericVectors;

public static class VectorSpec
{
    public const int ExpectedCount = 1760;
    public const string Header = "id,operation,left_label,left_kind,left_a,left_r,left_g,left_b,right_label,right_kind,right_a,right_r,right_g,right_b,coefficient,expected_close,a,r,g,b,sc_a,sc_r,sc_g,sc_b,origin,clamp_a,clamp_r,clamp_g,clamp_b,clamp_sc_a,clamp_sc_r,clamp_sc_g,clamp_sc_b";

    // label|kind|A|R|G|B; every input number is an exact 32-bit hexadecimal token.
    private static readonly string[] Operands =
    {
        "default|D|00000000|00000000|00000000|00000000",
        "byte_black|ARGB|000000FF|00000000|00000000|00000000",
        "byte_white|ARGB|000000FF|000000FF|000000FF|000000FF",
        "byte_mixed|ARGB|0000007F|0000000A|00000080|000000F0",
        "byte_transparent_white|ARGB|00000000|000000FF|000000FF|000000FF",
        "byte_boundary|ARGB|00000080|0000000B|000000FE|00000001",
        "sc_zero|SC|00000000|00000000|00000000|00000000",
        "sc_negative_zero|SC|80000000|80000000|80000000|80000000",
        "sc_half|SC|3F000000|3F000000|3F000000|3F000000",
        "setter_half|SETSC|3F000000|3F000000|3F000000|3F000000",
        "sc_half_below|SC|3EFFFFFF|3EFFFFFF|3F000000|3F000001",
        "sc_half_above|SC|3F000001|3F000001|3EFFFFFF|3F000000",
        "sc_mixed|SC|3F400000|3E800000|3F000000|3F400000",
        "sc_one|SC|3F800000|3F800000|3F800000|3F800000",
        "sc_negative|SC|BF000000|BF800000|C0000000|BE800000",
        "sc_outside|SC|40000000|C0000000|40400000|BF800000",
        "sc_subnormal|SC|00000001|80000001|007FFFFF|807FFFFF",
        "sc_min_normal|SC|00800000|00800000|80800000|00000001",
        "sc_max|SC|7F7FFFFF|7F7FFFFF|7F7FFFFF|7F7FFFFF",
        "sc_negative_max|SC|FF7FFFFF|FF7FFFFF|FF7FFFFF|FF7FFFFF",
        "sc_half_max|SC|7EFFFFFF|FEFFFFFF|7EFFFFFF|FEFFFFFF",
        "sc_positive_infinity|SC|7F800000|7F800000|7F800000|7F800000",
        "sc_negative_infinity|SC|FF800000|FF800000|FF800000|FF800000",
        "sc_positive_nan|SC|7FC00001|7FC12345|7FC00001|7FFFFFFF",
        "sc_negative_nan|SC|FFC00001|FFC12345|FFFFFFFF|FFC00001",
        "sc_special_mix|SC|80000000|7F800000|FF800000|7FC00001",
        "setter_special_mix|SETSC|7FC00001|80000000|00000001|7F800000",
        "sc_byte_set_mixed|SCSETARGB|0000007F|0000000A|00000080|000000F0",
        "sc_byte_set_white|SCSETARGB|000000FF|000000FF|000000FF|000000FF",
        "setter_outside|SETSC|40000000|BF800000|3F800001|80000001",
        "sc_transfer_boundary|SC|3B008081|3B4D2E1B|3B4D2E1C|3B4D2E1D",
        "setter_alpha_rounding|SETSC|3B008081|3F7FFFFF|3F800001|3EAAAAAB"
    };

    private static readonly int[] PairOffsets = { 0, 1, 7, 17 };
    private static readonly string[] Coefficients =
    {
        "00000000", "80000000", "3F800000", "BF800000",
        "3F000000", "40000000", "00000001", "80000001",
        "00800000", "7F7FFFFF", "FF7FFFFF", "7F800000",
        "FF800000", "7FC00001", "FFC12345", "3EAAAAAB"
    };

    // left,right: 24 probes repeated with only R, G, B, or A varying.
    // At zero the exact strict boundary is 35A00001: adding the small operand
    // rounds 10 + abs(b) up once, and multiplying by FLT_EPSILON is exact.
    private static readonly string[] ClosePairs =
    {
        "00000000|00000000", "00000000|80000000",
        "00000000|00000001", "80000001|00000000",
        "00000000|35A00000", "00000000|35A00001",
        "00000000|35A00002", "35A00001|00000000",
        "00000000|B5A00000", "00000000|B5A00001",
        "00000000|B5A00002", "3F800000|3F800001",
        "3F800000|3F800100", "7F800000|7F800000",
        "FF800000|FF800000", "7F800000|FF800000",
        "7F800000|3F800000", "7FC00001|7FC00001",
        "FFC12345|7FC00001", "7F7FFFFF|7EFFFFFF",
        "7F7FFFFF|FEFFFFFF", "00800000|00000000",
        "7F7FFFFF|7F7FFFFE", "00000000|80000001"
    };

    private static string[] Prefix(string id, string op, string left, string? right, string coefficient)
    {
        var fields = new List<string> { id, op };
        fields.AddRange(left.Split('|'));
        fields.AddRange(right is null ? new[] { "-", "-", "-", "-", "-", "-" } : right.Split('|'));
        fields.Add(coefficient);
        return fields.ToArray();
    }

    public static IEnumerable<string[]> Rows()
    {
        for (int i = 0; i < 32; i++)
            for (int j = 0; j < 4; j++)
                foreach (string op in new[] { "Add", "Subtract", "Plus", "Minus" })
                    yield return Prefix($"B-{i:D2}-{j:D2}-{op}", op, Operands[i], Operands[(i + PairOffsets[j]) % 32], "-");

        for (int i = 0; i < 32; i++)
            for (int j = 0; j < 16; j++)
                foreach (string op in new[] { "Multiply", "Times" })
                    yield return Prefix($"M-{i:D2}-{j:D2}-{op}", op, Operands[i], null, Coefficients[j]);

        for (int i = 0; i < 32; i++)
            for (int j = 0; j < 4; j++)
                yield return Prefix($"C-P-{i:D2}-{j:D2}", "AreClose", Operands[i], Operands[(i + PairOffsets[j]) % 32], "-");

        foreach (string channel in new[] { "R", "G", "B", "A" })
        {
            int slot = channel switch { "A" => 0, "R" => 1, "G" => 2, _ => 3 };
            for (int k = 0; k < 24; k++)
            {
                var pair = ClosePairs[k].Split('|');
                var left = new[] { "3F000000", "3F000000", "3F000000", "3F000000" };
                var right = (string[])left.Clone();
                left[slot] = pair[0];
                right[slot] = pair[1];
                yield return Prefix($"C-T-{channel}-{k:D2}", "AreClose",
                    $"close_{channel}_{k:D2}_left|SC|{string.Join('|', left)}",
                    $"close_{channel}_{k:D2}_right|SC|{string.Join('|', right)}", "-");
            }
        }
    }
}

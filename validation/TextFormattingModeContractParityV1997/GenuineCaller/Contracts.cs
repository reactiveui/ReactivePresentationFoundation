using System.Windows.Media;

public static class TextFormattingModeContractReferenceCallerV1997
{
    public static void VerifyAll()
    {
        if ((int)TextFormattingMode.Ideal != 0 || (int)TextFormattingMode.Display != 1)
            throw new InvalidOperationException("SDK enum constant values differ.");
        if (!Enum.GetNames<TextFormattingMode>().SequenceEqual(new[] { "Ideal", "Display" }))
            throw new InvalidOperationException("SDK enum names differ.");
        foreach (var value in new[] { int.MinValue, -1, 0, 1, 2, int.MaxValue })
            if (RoundTrip((TextFormattingMode)value) != value)
                throw new InvalidOperationException("SDK enum round-trip changed bits.");
#if UNKNOWN_NAME
        _ = TextFormattingMode.MissingMode;
#endif
        Console.WriteLine("PASS SDK enum names, constant values, and six Int32 round-trips; no text formatting engine claim.");
    }

    private static int RoundTrip<T>(T value) where T : struct, Enum => Convert.ToInt32(value);
}

using System.Windows.Xps.Packaging;

namespace ReachSpotLocationParityV3766;

/// <summary>An unchanged caller compiled against the genuine reference and the candidate owner.</summary>
public static class Caller
{
    /// <summary>Exercises only passive construction and mutable property storage.</summary>
    /// <returns>The success marker, or zero.</returns>
    public static int Run()
    {
        var value = new SpotLocation();
        if (value.PageUri is not null || BitConverter.DoubleToInt64Bits(value.StartX) != 0L || BitConverter.DoubleToInt64Bits(value.StartY) != 0L)
        {
            return 0;
        }

        var uri = new Uri("pages/3.fpage", UriKind.Relative);
        const long XBits = unchecked((long)0x8000000000000000UL);
        const long YBits = 0x7ff8000000000042L;
        value.PageUri = uri;
        value.StartX = BitConverter.Int64BitsToDouble(XBits);
        value.StartY = BitConverter.Int64BitsToDouble(YBits);
        if (!ReferenceEquals(value.PageUri, uri)
            || BitConverter.DoubleToInt64Bits(value.StartX) != XBits
            || BitConverter.DoubleToInt64Bits(value.StartY) != YBits)
        {
            return 0;
        }

        SpotLocation derived = new DerivedSpotLocation
        {
            PageUri = null!,
            StartX = double.NegativeInfinity,
            StartY = double.PositiveInfinity,
        };
        return derived.PageUri is null
            && double.IsNegativeInfinity(derived.StartX)
            && double.IsPositiveInfinity(derived.StartY)
            ? 43
            : 0;
    }

    private sealed class DerivedSpotLocation : SpotLocation
    {
    }
}

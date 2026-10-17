using System.Globalization;
using System.Windows;

public sealed class CornerRadiusValueContracts
{
    [Test]
    public void PublishedFourComponentFormattingAndReferenceCalls()
    {
        // Source-published contract: four corners in clockwise order, including uniform radii.
        Equal("1,2,3,4", new CornerRadius(1, 2, 3, 4).ToString());
        Equal("7,7,7,7", new CornerRadius(7).ToString());
        Equal("0,0,0,0", new CornerRadius().ToString());
        Equal("NaN,Infinity,-Infinity,-0", new CornerRadius(double.NaN, double.PositiveInfinity, double.NegativeInfinity, -0.0).ToString());
        Equal("1.5,2.25,3.75,4.5", CornerRadiusReferenceCalls.Mutate());
    }

    [Test]
    public void CultureCannotChangeInvariantText()
    {
        var prior = CultureInfo.CurrentCulture;
        var priorUi = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var name in new[] { "en-US", "fr-FR", "de-DE", "ar-SA" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
                Equal("1.5,2.25,3.75,4.5", new CornerRadius(1.5, 2.25, 3.75, 4.5).ToString());
                Equal("1.5,2.25,3.75,4.5", CornerRadiusReferenceCalls.Text(1.5, 2.25, 3.75, 4.5));
                Equal("NaN,Infinity,-Infinity,0", CornerRadiusReferenceCalls.Text(double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0));
            }
        }
        finally { CultureInfo.CurrentCulture = prior; CultureInfo.CurrentUICulture = priorUi; }
    }

    [Test]
    public void HashHasCanonicalCancellationPermutationAndIdentity()
    {
        foreach (var component in new[] { 0.0, -0.0, 1.5, -123.25, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            Equal(0, new CornerRadius(component).GetHashCode());
            Equal(0, new CornerRadius(component, 7, component, 7).GetHashCode());
            Equal(component.GetHashCode(), new CornerRadius(component, 0, 0, 0).GetHashCode());
            Equal(component.GetHashCode(), CornerRadiusReferenceCalls.Hash(0, 0, component, 0));
        }
        var canonical = new CornerRadius(1, 2, 3, 4).GetHashCode();
        Equal(2145910784, canonical); // Published XOR formula applied to exact IEEE-754 integers.
        foreach (var permutation in new[] { new CornerRadius(4, 3, 2, 1), new CornerRadius(2, 4, 1, 3), new CornerRadius(3, 1, 4, 2) })
            Equal(canonical, permutation.GetHashCode());
        Equal(canonical, CornerRadiusReferenceCalls.Hash(1, 2, 3, 4));
        Equal(new CornerRadius(0).GetHashCode(), new CornerRadius(-0.0).GetHashCode());
        var nan = new CornerRadius(double.NaN, 1, 2, 3);
        var otherNan = new CornerRadius(BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000001)), 1, 2, 3);
        Equal(true, nan.Equals(otherNan));
        Equal(nan.GetHashCode(), otherNan.GetHashCode());
    }

    [Test]
    public void MutationsRecomputeTextAndHashFromCurrentComponents()
    {
        var value = new CornerRadius(1);
        var original = value;
        value.TopLeft = 2;
        Equal("2,1,1,1", value.ToString());
        Equal(new CornerRadius(2, 1, 1, 1).GetHashCode(), value.GetHashCode());
        value.TopRight = 3;
        value.BottomRight = 4;
        value.BottomLeft = 5;
        Equal("2,3,4,5", value.ToString());
        Equal(CornerRadiusReferenceCalls.Hash(2, 3, 4, 5), value.GetHashCode());
        Equal("1,1,1,1", original.ToString());
        value.Deconstruct(out var a, out var b, out var c, out var d);
        Equal("2,3,4,5", CornerRadiusReferenceCalls.Text(a, b, c, d));
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"Expected {expected}; got {actual}.");
    }
}

using System.Globalization;
using System.Windows.Controls.Primitives;

public static class GeneratorPositionReferenceCaller
{
    public static void Verify()
    {
        ConstructionAndMutation();
        BoundariesAndEquality();
        InvariantFormatting();
    }

    public static void ConstructionAndMutation()
    {
        var zero = default(GeneratorPosition);
        Require(zero.Index == 0 && zero.Offset == 0, "Default zero state");
        var first = new GeneratorPosition(index: -1, offset: 7);
        Require(first.Index == -1 && first.Offset == 7, "Named constructor parameters");
        Require(first.GetType().Assembly.GetName().Name == "PresentationFramework", "Physical owner");
        var copy = first;
        object boxed = first;
        first.Index = int.MaxValue;
        Require(first.Offset == 7, "Index setter preserves offset");
        first.Offset = int.MinValue;
        Require(first.Index == int.MaxValue && first.Offset == int.MinValue, "Independent mutable components");
        Require(copy == new GeneratorPosition(-1, 7) && boxed.Equals(copy), "Copies and boxed snapshots retain their state");
        var values = new[] { first };
        values[0].Index = -1;
        values[0].Offset = 0;
        Require(values[0] == new GeneratorPosition(-1, 0), "Array element mutation");
    }

    public static void BoundariesAndEquality()
    {
        int[] boundaries = [int.MinValue, -1, 0, 1, int.MaxValue];
        foreach (var index in boundaries)
        foreach (var offset in boundaries)
        {
            var value = new GeneratorPosition(index, offset);
            Require(value.Index == index && value.Offset == offset, "Unrestricted integer values");
            Require(value.GetHashCode() == unchecked(index + offset), "Unchecked additive hash, including overflow");
            foreach (var otherIndex in boundaries)
            foreach (var otherOffset in boundaries)
            {
                var other = new GeneratorPosition(otherIndex, otherOffset);
                var equal = index == otherIndex && offset == otherOffset;
                Require((value == other) == equal && (value != other) == !equal, "Both operator branches and each component");
                Require(value.Equals((object)other) == equal, "Boxed equality");
            }

            Require(!value.Equals(null) && !value.Equals(index) && !value.Equals("GeneratorPosition"), "Null and wrong types");
            value.Index = offset;
            value.Offset = index;
            Require(value.Index == offset && value.Offset == index, "Boundary setter retention");
        }

        Require(new GeneratorPosition(1, 2).GetHashCode() == new GeneratorPosition(2, 1).GetHashCode(), "Additive hash collision");
        Require(new GeneratorPosition(1, 2) != new GeneratorPosition(2, 1), "Hash collision does not imply equality");
    }

    public static void InvariantFormatting()
    {
        var saved = CultureInfo.CurrentCulture;
        var savedUi = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var name in new[] { "en-US", "fr-FR", "ar-SA", "tr-TR" })
            {
                var culture = (CultureInfo)CultureInfo.GetCultureInfo(name).Clone();
                culture.NumberFormat.NegativeSign = "NEG";
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
                Require(new GeneratorPosition(-1, 0).ToString() == "GeneratorPosition (-1,0)", "Invariant negative sign and exact spacing");
                Require(new GeneratorPosition(int.MinValue, int.MaxValue).ToString() == "GeneratorPosition (-2147483648,2147483647)", "Boundary formatting");
                Require(default(GeneratorPosition).ToString() == "GeneratorPosition (0,0)", "Zero formatting");
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
            CultureInfo.CurrentUICulture = savedUi;
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

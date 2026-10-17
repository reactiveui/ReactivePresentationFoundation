using System.Reflection;
using System.Windows.Controls;

public static class Calls
{
    public static object Run()
    {
        var type = typeof(KeyTipVerticalPlacement);
        string[] names = ["KeyTipTopAtTargetTop", "KeyTipTopAtTargetCenter", "KeyTipTopAtTargetBottom", "KeyTipCenterAtTargetTop", "KeyTipCenterAtTargetCenter", "KeyTipCenterAtTargetBottom", "KeyTipBottomAtTargetTop", "KeyTipBottomAtTargetCenter", "KeyTipBottomAtTargetBottom"];
        KeyTipVerticalPlacement[] literals = [KeyTipVerticalPlacement.KeyTipTopAtTargetTop, KeyTipVerticalPlacement.KeyTipTopAtTargetCenter, KeyTipVerticalPlacement.KeyTipTopAtTargetBottom, KeyTipVerticalPlacement.KeyTipCenterAtTargetTop, KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter, KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom, KeyTipVerticalPlacement.KeyTipBottomAtTargetTop, KeyTipVerticalPlacement.KeyTipBottomAtTargetCenter, KeyTipVerticalPlacement.KeyTipBottomAtTargetBottom];
        void Require(bool value, string label) { if (!value) throw new InvalidOperationException(label); }
        Require(Enum.GetUnderlyingType(type) == typeof(int), "underlying Int32");
        Require(type.IsEnum && type.IsPublic && type.IsSealed && type.Namespace == "System.Windows.Controls", "type shape");
        Require(type.GetCustomAttributesData().Count == 0, "no attributes including Flags");
        Require(Enum.GetNames<KeyTipVerticalPlacement>().SequenceEqual(names), "all names");
        Require(Enum.GetValues<KeyTipVerticalPlacement>().SequenceEqual(literals), "all values");
        for (var i = 0; i < names.Length; i++)
        {
            var value = (KeyTipVerticalPlacement)i;
            Require((int)literals[i] == i, "literal " + names[i]);
            Require(Enum.GetName(value) == names[i] && value.ToString() == names[i], "name " + i);
            Require(Enum.IsDefined(value) && Enum.IsDefined(type, names[i]), "defined " + i);
            Require(Enum.Parse<KeyTipVerticalPlacement>(names[i]) == value && Enum.Parse<KeyTipVerticalPlacement>(names[i].ToLowerInvariant(), true) == value, "parse name " + i);
            Require(Enum.Parse<KeyTipVerticalPlacement>(i.ToString()) == value && Enum.TryParse<KeyTipVerticalPlacement>(names[i], out var parsed) && parsed == value, "parse value " + i);
        }
        foreach (var i in new[] { int.MinValue, -1, 9, int.MaxValue })
        {
            var value = (KeyTipVerticalPlacement)i;
            Require((int)value == i && !Enum.IsDefined(value) && Enum.GetName(value) is null, "undefined cast " + i);
            Require(Enum.Parse<KeyTipVerticalPlacement>(i.ToString()) == value && value.ToString() == i.ToString(), "undefined parse " + i);
        }
        Require(!Enum.TryParse<KeyTipVerticalPlacement>("unknown", out _), "invalid name");
        Require(type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0, "zero declared methods");
        return new { passed = true, literals = names.Length, undefinedCasts = 4, declaredMethods = 0, lineCoverage = "not applicable: enum constants have no executable methods or sequence points" };
    }
}

using System.Reflection;
using System.Text.Json;
using E = System.Windows.Controls.KeyTipHorizontalPlacement;

public static class Caller
{
    public static string Run()
    {
        string[] names = ["KeyTipLeftAtTargetLeft", "KeyTipLeftAtTargetCenter", "KeyTipLeftAtTargetRight", "KeyTipCenterAtTargetLeft", "KeyTipCenterAtTargetCenter", "KeyTipCenterAtTargetRight", "KeyTipRightAtTargetLeft", "KeyTipRightAtTargetCenter", "KeyTipRightAtTargetRight"];
        E[] constants = [E.KeyTipLeftAtTargetLeft, E.KeyTipLeftAtTargetCenter, E.KeyTipLeftAtTargetRight, E.KeyTipCenterAtTargetLeft, E.KeyTipCenterAtTargetCenter, E.KeyTipCenterAtTargetRight, E.KeyTipRightAtTargetLeft, E.KeyTipRightAtTargetCenter, E.KeyTipRightAtTargetRight];
        void Require(bool condition) { if (!condition) throw new InvalidOperationException("Enum contract mismatch"); }
        Require(Enum.GetNames<E>().SequenceEqual(names));
        Require(Enum.GetValues<E>().SequenceEqual(constants));
        Require(Enum.GetUnderlyingType(typeof(E)) == typeof(int));
        Require(typeof(E).GetCustomAttributesData().Count == 0);
        Require(typeof(E).Assembly.GetName().Name == "System.Windows.Controls.Ribbon");
        Require(typeof(E).Assembly.GetName().Version == new Version(10, 0, 0, 0));
        Require(Convert.ToHexString(typeof(E).Assembly.GetName().GetPublicKeyToken()!).ToLowerInvariant() == "b77a5c561934e089");
        for (int i = 0; i < names.Length; i++)
        {
            Require((int)constants[i] == i && Enum.Parse<E>(names[i]) == constants[i]);
            Require(Enum.Parse<E>(names[i].ToLowerInvariant(), true) == constants[i]);
            Require(Enum.Parse<E>(i.ToString()) == constants[i]);
            Require(Enum.GetName(constants[i]) == names[i] && Enum.IsDefined(constants[i]));
            Require(constants[i].ToString() == names[i]);
        }
        foreach (int i in new[] { int.MinValue, -1, 9, int.MaxValue })
        {
            E value = (E)i;
            Require((int)value == i && !Enum.IsDefined(value) && Enum.GetName(value) is null);
            Require(value.ToString() == i.ToString() && Enum.Parse<E>(i.ToString()) == value);
        }
        Require(!Enum.TryParse<E>("missing", out _) && !Enum.TryParse<E>("keytipleftattargetleft", out _));
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        Require(typeof(E).GetMethods(flags).Length == 0 && typeof(E).GetConstructors(flags).Length == 0);
        var literals = typeof(E).GetFields(flags).Where(f => f.IsLiteral).ToArray();
        Require(literals.Length == 9 && literals.All(f => f.IsPublic && f.IsStatic && (int)f.GetRawConstantValue()! == Array.IndexOf(names, f.Name)));
        return JsonSerializer.Serialize(new { passed = true, names, values = constants.Select(x => (int)x), literalFields = 9, declaredMethods = 0, executableCoverage = "not applicable: enum contains no executable methods" });
    }
}

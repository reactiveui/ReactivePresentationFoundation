using System.Reflection;
using System.Windows.Controls.Ribbon;

public static class RibbonDismissPopupModeReferenceCalls
{
    public static void Run()
    {
        var type = typeof(RibbonDismissPopupMode);
        Require(type.IsPublic && type.IsEnum && Enum.GetUnderlyingType(type) == typeof(int), "public Int32 enum");
        Require(type.Assembly.GetName().Name == "System.Windows.Controls.Ribbon", "assembly identity name");
        Require(type.GetCustomAttributesData().Count == 0, "no type attributes, including Flags");
        string[] names = ["Always", "MousePhysicallyNotOver"];
        Require(Enum.GetNames<RibbonDismissPopupMode>().SequenceEqual(names), "exhaustive names/order");
        Require(Enum.GetValues<RibbonDismissPopupMode>().Select(v => (int)v).SequenceEqual(new[] { 0, 1 }), "exhaustive values");
        Require((int)RibbonDismissPopupMode.Always == 0 && (int)RibbonDismissPopupMode.MousePhysicallyNotOver == 1, "every compiled literal");
        for (var i = 0; i < names.Length; i++)
        {
            Require((int)Enum.Parse<RibbonDismissPopupMode>(names[i]) == i, "Parse name");
            Require((int)Enum.Parse<RibbonDismissPopupMode>(names[i].ToLowerInvariant(), true) == i, "Parse case-insensitive");
            Require((int)Enum.Parse<RibbonDismissPopupMode>(i.ToString()) == i, "Parse numeric");
            Require(Enum.GetName((RibbonDismissPopupMode)i) == names[i], "GetName");
            Require(Enum.IsDefined((RibbonDismissPopupMode)i) && Enum.IsDefined(type, names[i]), "IsDefined");
        }
        foreach (var value in new[] { int.MinValue, -1, 2, 3, int.MaxValue })
        {
            var cast = (RibbonDismissPopupMode)value;
            Require((int)cast == value && Enum.GetName(cast) is null && !Enum.IsDefined(cast), "undefined cast");
            Require((int)Enum.Parse<RibbonDismissPopupMode>(value.ToString()) == value, "undefined numeric Parse");
        }
        Require(!Enum.TryParse<RibbonDismissPopupMode>("Missing", out _), "invalid Parse");
        try { Enum.Parse<RibbonDismissPopupMode>("Missing"); throw new InvalidOperationException("invalid Parse accepted"); }
        catch (ArgumentException) { }
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        Require(type.GetMethods(flags).Length == 0 && type.GetConstructors(flags).Length == 0, "zero declared executable methods");
        Require(type.GetFields(flags).Count(f => f.IsLiteral) == 2, "every literal accounted for");
        Console.WriteLine("PASS enum contracts; coverage N/A: zero declared method definitions and both literals asserted. Popup behavior is outside scope.");
    }

    private static void Require(bool passed, string message)
    {
        if (!passed) throw new InvalidOperationException(message);
    }
}

using System.Reflection;
using System.Windows.Media;

// Genuine SDK consumer: no stand-in API types. All 141 getter calls and literal
// expected values are source-fixed independently of the candidate schema/runtime.
public static class ColorsContractCalls
{
    public static int Observe()
    {
        int checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }
        void Named(Color actual, uint expected, string name)
        {
            uint argb = ((uint)actual.A << 24) | ((uint)actual.R << 16) | ((uint)actual.G << 8) | actual.B;
            Check(argb == expected, name + " fixed ARGB");
        }
        Named(Colors.AliceBlue, 0xFFF0F8FFU, "AliceBlue");
        Named(Colors.AntiqueWhite, 0xFFFAEBD7U, "AntiqueWhite");
        Named(Colors.Aqua, 0xFF00FFFFU, "Aqua");
        Named(Colors.Aquamarine, 0xFF7FFFD4U, "Aquamarine");
        Named(Colors.Azure, 0xFFF0FFFFU, "Azure");
        Named(Colors.Beige, 0xFFF5F5DCU, "Beige");
        Named(Colors.Bisque, 0xFFFFE4C4U, "Bisque");
        Named(Colors.Black, 0xFF000000U, "Black");
        Named(Colors.BlanchedAlmond, 0xFFFFEBCDU, "BlanchedAlmond");
        Named(Colors.Blue, 0xFF0000FFU, "Blue");
        Named(Colors.BlueViolet, 0xFF8A2BE2U, "BlueViolet");
        Named(Colors.Brown, 0xFFA52A2AU, "Brown");
        Named(Colors.BurlyWood, 0xFFDEB887U, "BurlyWood");
        Named(Colors.CadetBlue, 0xFF5F9EA0U, "CadetBlue");
        Named(Colors.Chartreuse, 0xFF7FFF00U, "Chartreuse");
        Named(Colors.Chocolate, 0xFFD2691EU, "Chocolate");
        Named(Colors.Coral, 0xFFFF7F50U, "Coral");
        Named(Colors.CornflowerBlue, 0xFF6495EDU, "CornflowerBlue");
        Named(Colors.Cornsilk, 0xFFFFF8DCU, "Cornsilk");
        Named(Colors.Crimson, 0xFFDC143CU, "Crimson");
        Named(Colors.Cyan, 0xFF00FFFFU, "Cyan");
        Named(Colors.DarkBlue, 0xFF00008BU, "DarkBlue");
        Named(Colors.DarkCyan, 0xFF008B8BU, "DarkCyan");
        Named(Colors.DarkGoldenrod, 0xFFB8860BU, "DarkGoldenrod");
        Named(Colors.DarkGray, 0xFFA9A9A9U, "DarkGray");
        Named(Colors.DarkGreen, 0xFF006400U, "DarkGreen");
        Named(Colors.DarkKhaki, 0xFFBDB76BU, "DarkKhaki");
        Named(Colors.DarkMagenta, 0xFF8B008BU, "DarkMagenta");
        Named(Colors.DarkOliveGreen, 0xFF556B2FU, "DarkOliveGreen");
        Named(Colors.DarkOrange, 0xFFFF8C00U, "DarkOrange");
        Named(Colors.DarkOrchid, 0xFF9932CCU, "DarkOrchid");
        Named(Colors.DarkRed, 0xFF8B0000U, "DarkRed");
        Named(Colors.DarkSalmon, 0xFFE9967AU, "DarkSalmon");
        Named(Colors.DarkSeaGreen, 0xFF8FBC8FU, "DarkSeaGreen");
        Named(Colors.DarkSlateBlue, 0xFF483D8BU, "DarkSlateBlue");
        Named(Colors.DarkSlateGray, 0xFF2F4F4FU, "DarkSlateGray");
        Named(Colors.DarkTurquoise, 0xFF00CED1U, "DarkTurquoise");
        Named(Colors.DarkViolet, 0xFF9400D3U, "DarkViolet");
        Named(Colors.DeepPink, 0xFFFF1493U, "DeepPink");
        Named(Colors.DeepSkyBlue, 0xFF00BFFFU, "DeepSkyBlue");
        Named(Colors.DimGray, 0xFF696969U, "DimGray");
        Named(Colors.DodgerBlue, 0xFF1E90FFU, "DodgerBlue");
        Named(Colors.Firebrick, 0xFFB22222U, "Firebrick");
        Named(Colors.FloralWhite, 0xFFFFFAF0U, "FloralWhite");
        Named(Colors.ForestGreen, 0xFF228B22U, "ForestGreen");
        Named(Colors.Fuchsia, 0xFFFF00FFU, "Fuchsia");
        Named(Colors.Gainsboro, 0xFFDCDCDCU, "Gainsboro");
        Named(Colors.GhostWhite, 0xFFF8F8FFU, "GhostWhite");
        Named(Colors.Gold, 0xFFFFD700U, "Gold");
        Named(Colors.Goldenrod, 0xFFDAA520U, "Goldenrod");
        Named(Colors.Gray, 0xFF808080U, "Gray");
        Named(Colors.Green, 0xFF008000U, "Green");
        Named(Colors.GreenYellow, 0xFFADFF2FU, "GreenYellow");
        Named(Colors.Honeydew, 0xFFF0FFF0U, "Honeydew");
        Named(Colors.HotPink, 0xFFFF69B4U, "HotPink");
        Named(Colors.IndianRed, 0xFFCD5C5CU, "IndianRed");
        Named(Colors.Indigo, 0xFF4B0082U, "Indigo");
        Named(Colors.Ivory, 0xFFFFFFF0U, "Ivory");
        Named(Colors.Khaki, 0xFFF0E68CU, "Khaki");
        Named(Colors.Lavender, 0xFFE6E6FAU, "Lavender");
        Named(Colors.LavenderBlush, 0xFFFFF0F5U, "LavenderBlush");
        Named(Colors.LawnGreen, 0xFF7CFC00U, "LawnGreen");
        Named(Colors.LemonChiffon, 0xFFFFFACDU, "LemonChiffon");
        Named(Colors.LightBlue, 0xFFADD8E6U, "LightBlue");
        Named(Colors.LightCoral, 0xFFF08080U, "LightCoral");
        Named(Colors.LightCyan, 0xFFE0FFFFU, "LightCyan");
        Named(Colors.LightGoldenrodYellow, 0xFFFAFAD2U, "LightGoldenrodYellow");
        Named(Colors.LightGray, 0xFFD3D3D3U, "LightGray");
        Named(Colors.LightGreen, 0xFF90EE90U, "LightGreen");
        Named(Colors.LightPink, 0xFFFFB6C1U, "LightPink");
        Named(Colors.LightSalmon, 0xFFFFA07AU, "LightSalmon");
        Named(Colors.LightSeaGreen, 0xFF20B2AAU, "LightSeaGreen");
        Named(Colors.LightSkyBlue, 0xFF87CEFAU, "LightSkyBlue");
        Named(Colors.LightSlateGray, 0xFF778899U, "LightSlateGray");
        Named(Colors.LightSteelBlue, 0xFFB0C4DEU, "LightSteelBlue");
        Named(Colors.LightYellow, 0xFFFFFFE0U, "LightYellow");
        Named(Colors.Lime, 0xFF00FF00U, "Lime");
        Named(Colors.LimeGreen, 0xFF32CD32U, "LimeGreen");
        Named(Colors.Linen, 0xFFFAF0E6U, "Linen");
        Named(Colors.Magenta, 0xFFFF00FFU, "Magenta");
        Named(Colors.Maroon, 0xFF800000U, "Maroon");
        Named(Colors.MediumAquamarine, 0xFF66CDAAU, "MediumAquamarine");
        Named(Colors.MediumBlue, 0xFF0000CDU, "MediumBlue");
        Named(Colors.MediumOrchid, 0xFFBA55D3U, "MediumOrchid");
        Named(Colors.MediumPurple, 0xFF9370DBU, "MediumPurple");
        Named(Colors.MediumSeaGreen, 0xFF3CB371U, "MediumSeaGreen");
        Named(Colors.MediumSlateBlue, 0xFF7B68EEU, "MediumSlateBlue");
        Named(Colors.MediumSpringGreen, 0xFF00FA9AU, "MediumSpringGreen");
        Named(Colors.MediumTurquoise, 0xFF48D1CCU, "MediumTurquoise");
        Named(Colors.MediumVioletRed, 0xFFC71585U, "MediumVioletRed");
        Named(Colors.MidnightBlue, 0xFF191970U, "MidnightBlue");
        Named(Colors.MintCream, 0xFFF5FFFAU, "MintCream");
        Named(Colors.MistyRose, 0xFFFFE4E1U, "MistyRose");
        Named(Colors.Moccasin, 0xFFFFE4B5U, "Moccasin");
        Named(Colors.NavajoWhite, 0xFFFFDEADU, "NavajoWhite");
        Named(Colors.Navy, 0xFF000080U, "Navy");
        Named(Colors.OldLace, 0xFFFDF5E6U, "OldLace");
        Named(Colors.Olive, 0xFF808000U, "Olive");
        Named(Colors.OliveDrab, 0xFF6B8E23U, "OliveDrab");
        Named(Colors.Orange, 0xFFFFA500U, "Orange");
        Named(Colors.OrangeRed, 0xFFFF4500U, "OrangeRed");
        Named(Colors.Orchid, 0xFFDA70D6U, "Orchid");
        Named(Colors.PaleGoldenrod, 0xFFEEE8AAU, "PaleGoldenrod");
        Named(Colors.PaleGreen, 0xFF98FB98U, "PaleGreen");
        Named(Colors.PaleTurquoise, 0xFFAFEEEEU, "PaleTurquoise");
        Named(Colors.PaleVioletRed, 0xFFDB7093U, "PaleVioletRed");
        Named(Colors.PapayaWhip, 0xFFFFEFD5U, "PapayaWhip");
        Named(Colors.PeachPuff, 0xFFFFDAB9U, "PeachPuff");
        Named(Colors.Peru, 0xFFCD853FU, "Peru");
        Named(Colors.Pink, 0xFFFFC0CBU, "Pink");
        Named(Colors.Plum, 0xFFDDA0DDU, "Plum");
        Named(Colors.PowderBlue, 0xFFB0E0E6U, "PowderBlue");
        Named(Colors.Purple, 0xFF800080U, "Purple");
        Named(Colors.Red, 0xFFFF0000U, "Red");
        Named(Colors.RosyBrown, 0xFFBC8F8FU, "RosyBrown");
        Named(Colors.RoyalBlue, 0xFF4169E1U, "RoyalBlue");
        Named(Colors.SaddleBrown, 0xFF8B4513U, "SaddleBrown");
        Named(Colors.Salmon, 0xFFFA8072U, "Salmon");
        Named(Colors.SandyBrown, 0xFFF4A460U, "SandyBrown");
        Named(Colors.SeaGreen, 0xFF2E8B57U, "SeaGreen");
        Named(Colors.SeaShell, 0xFFFFF5EEU, "SeaShell");
        Named(Colors.Sienna, 0xFFA0522DU, "Sienna");
        Named(Colors.Silver, 0xFFC0C0C0U, "Silver");
        Named(Colors.SkyBlue, 0xFF87CEEBU, "SkyBlue");
        Named(Colors.SlateBlue, 0xFF6A5ACDU, "SlateBlue");
        Named(Colors.SlateGray, 0xFF708090U, "SlateGray");
        Named(Colors.Snow, 0xFFFFFAFAU, "Snow");
        Named(Colors.SpringGreen, 0xFF00FF7FU, "SpringGreen");
        Named(Colors.SteelBlue, 0xFF4682B4U, "SteelBlue");
        Named(Colors.Tan, 0xFFD2B48CU, "Tan");
        Named(Colors.Teal, 0xFF008080U, "Teal");
        Named(Colors.Thistle, 0xFFD8BFD8U, "Thistle");
        Named(Colors.Tomato, 0xFFFF6347U, "Tomato");
        Named(Colors.Transparent, 0x00FFFFFFU, "Transparent");
        Named(Colors.Turquoise, 0xFF40E0D0U, "Turquoise");
        Named(Colors.Violet, 0xFFEE82EEU, "Violet");
        Named(Colors.Wheat, 0xFFF5DEB3U, "Wheat");
        Named(Colors.White, 0xFFFFFFFFU, "White");
        Named(Colors.WhiteSmoke, 0xFFF5F5F5U, "WhiteSmoke");
        Named(Colors.Yellow, 0xFFFFFF00U, "Yellow");
        Named(Colors.YellowGreen, 0xFF9ACD32U, "YellowGreen");
        // Static classes cannot be variable or generic argument types: this must
        // compile against genuine Colors as a sealed, non-static reference class.
        Colors? instance = null;
        List<Colors?> instances = [instance];
        Check(instances.Count == 1 && instances[0] is null, "class variable and generic usage");
        Type type = typeof(Colors);
        Check(type.IsClass && type.IsPublic && type.IsSealed && !type.IsAbstract &&
            type.BaseType == typeof(object) && !type.IsGenericType && type.GetInterfaces().Length == 0 &&
            (type.Attributes & TypeAttributes.BeforeFieldInit) != 0 && type.GetCustomAttributesData().Count == 0,
            "canonical Colors class shape");
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Check(constructors.All(c => !c.IsPublic && !c.IsFamily && !c.IsFamilyOrAssembly && !c.IsFamilyAndAssembly),
            "no public or protected constructors");
        bool prevented = false;
        try { _ = Activator.CreateInstance(type); }
        catch (MissingMethodException) { prevented = true; }
        Check(prevented, "public Activator construction fails");
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        Check(properties.Length == 141 && properties.All(p => p.PropertyType == typeof(Color) &&
            p.GetIndexParameters().Length == 0 && p.GetSetMethod(true) is null &&
            p.GetGetMethod(true) is { IsPublic: true, IsStatic: true } getter && getter.GetParameters().Length == 0),
            "141 declared getter-only public static Color properties");
        Check(Colors.Aqua == Colors.Cyan && Colors.Fuchsia == Colors.Magenta, "canonical aliases");
        Color copy = Colors.AliceBlue;
        copy.A = 17; copy.R = 23; copy.G = 29; copy.B = 31;
        Color unchanged = Colors.AliceBlue;
        Check(copy.A == 17 && copy.R == 23 && copy.G == 29 && copy.B == 31 &&
            unchanged.A == 255 && unchanged.R == 240 && unchanged.G == 248 && unchanged.B == 255,
            "modified returned value does not mutate named property state");
        return checks;
    }
}

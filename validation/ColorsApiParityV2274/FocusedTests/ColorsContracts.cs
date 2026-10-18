using System.Reflection;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

public sealed class ColorsContracts
{
    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    // Literal ARGB expectations extracted from retained v10.0.13 WPF KnownColor
    // enum source; not computed from the candidate or its schema. See evidence/license.
    static readonly (string Name, uint Argb)[] Expected =
    [
        ("AliceBlue", 0xFFF0F8FFU),
        ("AntiqueWhite", 0xFFFAEBD7U),
        ("Aqua", 0xFF00FFFFU),
        ("Aquamarine", 0xFF7FFFD4U),
        ("Azure", 0xFFF0FFFFU),
        ("Beige", 0xFFF5F5DCU),
        ("Bisque", 0xFFFFE4C4U),
        ("Black", 0xFF000000U),
        ("BlanchedAlmond", 0xFFFFEBCDU),
        ("Blue", 0xFF0000FFU),
        ("BlueViolet", 0xFF8A2BE2U),
        ("Brown", 0xFFA52A2AU),
        ("BurlyWood", 0xFFDEB887U),
        ("CadetBlue", 0xFF5F9EA0U),
        ("Chartreuse", 0xFF7FFF00U),
        ("Chocolate", 0xFFD2691EU),
        ("Coral", 0xFFFF7F50U),
        ("CornflowerBlue", 0xFF6495EDU),
        ("Cornsilk", 0xFFFFF8DCU),
        ("Crimson", 0xFFDC143CU),
        ("Cyan", 0xFF00FFFFU),
        ("DarkBlue", 0xFF00008BU),
        ("DarkCyan", 0xFF008B8BU),
        ("DarkGoldenrod", 0xFFB8860BU),
        ("DarkGray", 0xFFA9A9A9U),
        ("DarkGreen", 0xFF006400U),
        ("DarkKhaki", 0xFFBDB76BU),
        ("DarkMagenta", 0xFF8B008BU),
        ("DarkOliveGreen", 0xFF556B2FU),
        ("DarkOrange", 0xFFFF8C00U),
        ("DarkOrchid", 0xFF9932CCU),
        ("DarkRed", 0xFF8B0000U),
        ("DarkSalmon", 0xFFE9967AU),
        ("DarkSeaGreen", 0xFF8FBC8FU),
        ("DarkSlateBlue", 0xFF483D8BU),
        ("DarkSlateGray", 0xFF2F4F4FU),
        ("DarkTurquoise", 0xFF00CED1U),
        ("DarkViolet", 0xFF9400D3U),
        ("DeepPink", 0xFFFF1493U),
        ("DeepSkyBlue", 0xFF00BFFFU),
        ("DimGray", 0xFF696969U),
        ("DodgerBlue", 0xFF1E90FFU),
        ("Firebrick", 0xFFB22222U),
        ("FloralWhite", 0xFFFFFAF0U),
        ("ForestGreen", 0xFF228B22U),
        ("Fuchsia", 0xFFFF00FFU),
        ("Gainsboro", 0xFFDCDCDCU),
        ("GhostWhite", 0xFFF8F8FFU),
        ("Gold", 0xFFFFD700U),
        ("Goldenrod", 0xFFDAA520U),
        ("Gray", 0xFF808080U),
        ("Green", 0xFF008000U),
        ("GreenYellow", 0xFFADFF2FU),
        ("Honeydew", 0xFFF0FFF0U),
        ("HotPink", 0xFFFF69B4U),
        ("IndianRed", 0xFFCD5C5CU),
        ("Indigo", 0xFF4B0082U),
        ("Ivory", 0xFFFFFFF0U),
        ("Khaki", 0xFFF0E68CU),
        ("Lavender", 0xFFE6E6FAU),
        ("LavenderBlush", 0xFFFFF0F5U),
        ("LawnGreen", 0xFF7CFC00U),
        ("LemonChiffon", 0xFFFFFACDU),
        ("LightBlue", 0xFFADD8E6U),
        ("LightCoral", 0xFFF08080U),
        ("LightCyan", 0xFFE0FFFFU),
        ("LightGoldenrodYellow", 0xFFFAFAD2U),
        ("LightGray", 0xFFD3D3D3U),
        ("LightGreen", 0xFF90EE90U),
        ("LightPink", 0xFFFFB6C1U),
        ("LightSalmon", 0xFFFFA07AU),
        ("LightSeaGreen", 0xFF20B2AAU),
        ("LightSkyBlue", 0xFF87CEFAU),
        ("LightSlateGray", 0xFF778899U),
        ("LightSteelBlue", 0xFFB0C4DEU),
        ("LightYellow", 0xFFFFFFE0U),
        ("Lime", 0xFF00FF00U),
        ("LimeGreen", 0xFF32CD32U),
        ("Linen", 0xFFFAF0E6U),
        ("Magenta", 0xFFFF00FFU),
        ("Maroon", 0xFF800000U),
        ("MediumAquamarine", 0xFF66CDAAU),
        ("MediumBlue", 0xFF0000CDU),
        ("MediumOrchid", 0xFFBA55D3U),
        ("MediumPurple", 0xFF9370DBU),
        ("MediumSeaGreen", 0xFF3CB371U),
        ("MediumSlateBlue", 0xFF7B68EEU),
        ("MediumSpringGreen", 0xFF00FA9AU),
        ("MediumTurquoise", 0xFF48D1CCU),
        ("MediumVioletRed", 0xFFC71585U),
        ("MidnightBlue", 0xFF191970U),
        ("MintCream", 0xFFF5FFFAU),
        ("MistyRose", 0xFFFFE4E1U),
        ("Moccasin", 0xFFFFE4B5U),
        ("NavajoWhite", 0xFFFFDEADU),
        ("Navy", 0xFF000080U),
        ("OldLace", 0xFFFDF5E6U),
        ("Olive", 0xFF808000U),
        ("OliveDrab", 0xFF6B8E23U),
        ("Orange", 0xFFFFA500U),
        ("OrangeRed", 0xFFFF4500U),
        ("Orchid", 0xFFDA70D6U),
        ("PaleGoldenrod", 0xFFEEE8AAU),
        ("PaleGreen", 0xFF98FB98U),
        ("PaleTurquoise", 0xFFAFEEEEU),
        ("PaleVioletRed", 0xFFDB7093U),
        ("PapayaWhip", 0xFFFFEFD5U),
        ("PeachPuff", 0xFFFFDAB9U),
        ("Peru", 0xFFCD853FU),
        ("Pink", 0xFFFFC0CBU),
        ("Plum", 0xFFDDA0DDU),
        ("PowderBlue", 0xFFB0E0E6U),
        ("Purple", 0xFF800080U),
        ("Red", 0xFFFF0000U),
        ("RosyBrown", 0xFFBC8F8FU),
        ("RoyalBlue", 0xFF4169E1U),
        ("SaddleBrown", 0xFF8B4513U),
        ("Salmon", 0xFFFA8072U),
        ("SandyBrown", 0xFFF4A460U),
        ("SeaGreen", 0xFF2E8B57U),
        ("SeaShell", 0xFFFFF5EEU),
        ("Sienna", 0xFFA0522DU),
        ("Silver", 0xFFC0C0C0U),
        ("SkyBlue", 0xFF87CEEBU),
        ("SlateBlue", 0xFF6A5ACDU),
        ("SlateGray", 0xFF708090U),
        ("Snow", 0xFFFFFAFAU),
        ("SpringGreen", 0xFF00FF7FU),
        ("SteelBlue", 0xFF4682B4U),
        ("Tan", 0xFFD2B48CU),
        ("Teal", 0xFF008080U),
        ("Thistle", 0xFFD8BFD8U),
        ("Tomato", 0xFFFF6347U),
        ("Transparent", 0x00FFFFFFU),
        ("Turquoise", 0xFF40E0D0U),
        ("Violet", 0xFFEE82EEU),
        ("Wheat", 0xFFF5DEB3U),
        ("White", 0xFFFFFFFFU),
        ("WhiteSmoke", 0xFFF5F5F5U),
        ("Yellow", 0xFFFFFF00U),
        ("YellowGreen", 0xFF9ACD32U),
    ];

    [Test]
    public void WholeColorsTypeAndEveryNamedGetter()
    {
        Type type = typeof(Colors);
        Require(type.IsPublic && type.IsSealed && !type.IsAbstract && type.BaseType == typeof(object), "Colors class shape");
        Require((type.Attributes & TypeAttributes.BeforeFieldInit) != 0, "BeforeFieldInit");
        Require(type.GetCustomAttributesData().Count == 0, "type attributes");
        Require(type.GetInterfaces().Length == 0 && !type.IsGenericType, "interfaces/generics");
        ConstructorInfo[] constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        Require(constructors.Length == 1 && constructors[0].IsPrivate && constructors[0].GetParameters().Length == 0, "exact private constructor");
        Require(constructors[0].GetCustomAttributesData().Count == 0, "constructor attributes");
        bool prevented = false;
        try { _ = Activator.CreateInstance(type); }
        catch (MissingMethodException) { prevented = true; }
        Require(prevented, "public construction must fail");
        Require(constructors[0].Invoke(null)?.GetType() == type, "private constructor body");
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        Require(Expected.Length == 141 && properties.Length == 141 && methods.Length == 141, "exact member counts");
        Require(properties.Select(p => p.Name).Order().SequenceEqual(Expected.Select(p => p.Name).Order()), "exact property names");
        foreach (var expected in Expected)
        {
            PropertyInfo property = properties.Single(p => p.Name == expected.Name);
            MethodInfo getter = property.GetMethod ?? throw new InvalidOperationException(expected.Name);
            Require(property.PropertyType == typeof(Color) && property.SetMethod == null && property.Attributes == PropertyAttributes.None && property.GetIndexParameters().Length == 0, expected.Name + " property shape");
            Require(property.GetCustomAttributesData().Count == 0 && property.GetRequiredCustomModifiers().Length == 0 && property.GetOptionalCustomModifiers().Length == 0, expected.Name + " property attributes/modifiers");
            Require(getter.Name == "get_" + expected.Name && getter.Attributes == (MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig | MethodAttributes.SpecialName), expected.Name + " getter flags");
            Require(getter.GetMethodImplementationFlags() == MethodImplAttributes.IL && getter.CallingConvention == CallingConventions.Standard && getter.GetParameters().Length == 0 && !getter.IsGenericMethod, expected.Name + " getter shape");
            Require(getter.GetCustomAttributesData().Count == 0 && getter.ReturnParameter.GetCustomAttributesData().Count == 0 && getter.ReturnParameter.GetRequiredCustomModifiers().Length == 0 && getter.ReturnParameter.GetOptionalCustomModifiers().Length == 0, expected.Name + " getter attributes/modifiers");
            Color actual = (Color)getter.Invoke(null, null)!;
            uint argb = ((uint)actual.A << 24) | ((uint)actual.R << 16) | ((uint)actual.G << 8) | actual.B;
            Require(argb == expected.Argb, expected.Name + " fixed canonical ARGB");
            Color reconstructed = Color.FromArgb((byte)(expected.Argb >> 24), (byte)(expected.Argb >> 16), (byte)(expected.Argb >> 8), (byte)expected.Argb);
            Require(actual.Equals(reconstructed) && actual == reconstructed && actual.GetHashCode() == reconstructed.GetHashCode(), expected.Name + " Color value state");
            Require(BitConverter.SingleToInt32Bits(actual.ScA) == BitConverter.SingleToInt32Bits(reconstructed.ScA) && BitConverter.SingleToInt32Bits(actual.ScR) == BitConverter.SingleToInt32Bits(reconstructed.ScR) && BitConverter.SingleToInt32Bits(actual.ScG) == BitConverter.SingleToInt32Bits(reconstructed.ScG) && BitConverter.SingleToInt32Bits(actual.ScB) == BitConverter.SingleToInt32Bits(reconstructed.ScB), expected.Name + " linear channel state");
        }
    }
}

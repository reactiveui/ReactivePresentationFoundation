using System.Globalization;
namespace FrozenConverterInputs;

// Inputs only: this file never computes expected parse success, bytes, or exceptions.
internal sealed record ParseVector(string Id, string Entry, string Culture, string CurrentCulture, string? Text);

internal static class Vectors
{
    private static readonly string[] Names = {
        "Transparent",
        "Black",
        "Navy",
        "DarkBlue",
        "MediumBlue",
        "Blue",
        "DarkGreen",
        "Green",
        "Teal",
        "DarkCyan",
        "DeepSkyBlue",
        "DarkTurquoise",
        "MediumSpringGreen",
        "Lime",
        "SpringGreen",
        "Cyan",
        "Aqua",
        "MidnightBlue",
        "DodgerBlue",
        "LightSeaGreen",
        "ForestGreen",
        "SeaGreen",
        "DarkSlateGray",
        "LimeGreen",
        "MediumSeaGreen",
        "Turquoise",
        "RoyalBlue",
        "SteelBlue",
        "DarkSlateBlue",
        "MediumTurquoise",
        "Indigo",
        "DarkOliveGreen",
        "CadetBlue",
        "CornflowerBlue",
        "MediumAquamarine",
        "DimGray",
        "SlateBlue",
        "OliveDrab",
        "SlateGray",
        "LightSlateGray",
        "MediumSlateBlue",
        "LawnGreen",
        "Chartreuse",
        "Aquamarine",
        "Maroon",
        "Purple",
        "Olive",
        "Gray",
        "SkyBlue",
        "LightSkyBlue",
        "BlueViolet",
        "DarkRed",
        "DarkMagenta",
        "SaddleBrown",
        "DarkSeaGreen",
        "LightGreen",
        "MediumPurple",
        "DarkViolet",
        "PaleGreen",
        "DarkOrchid",
        "YellowGreen",
        "Sienna",
        "Brown",
        "DarkGray",
        "LightBlue",
        "GreenYellow",
        "PaleTurquoise",
        "LightSteelBlue",
        "PowderBlue",
        "Firebrick",
        "DarkGoldenrod",
        "MediumOrchid",
        "RosyBrown",
        "DarkKhaki",
        "Silver",
        "MediumVioletRed",
        "IndianRed",
        "Peru",
        "Chocolate",
        "Tan",
        "LightGray",
        "Thistle",
        "Orchid",
        "Goldenrod",
        "PaleVioletRed",
        "Crimson",
        "Gainsboro",
        "Plum",
        "BurlyWood",
        "LightCyan",
        "Lavender",
        "DarkSalmon",
        "Violet",
        "PaleGoldenrod",
        "LightCoral",
        "Khaki",
        "AliceBlue",
        "Honeydew",
        "Azure",
        "SandyBrown",
        "Wheat",
        "Beige",
        "WhiteSmoke",
        "MintCream",
        "GhostWhite",
        "Salmon",
        "AntiqueWhite",
        "Linen",
        "LightGoldenrodYellow",
        "OldLace",
        "Red",
        "Fuchsia",
        "Magenta",
        "DeepPink",
        "OrangeRed",
        "Tomato",
        "HotPink",
        "Coral",
        "DarkOrange",
        "LightSalmon",
        "Orange",
        "LightPink",
        "Pink",
        "Gold",
        "PeachPuff",
        "NavajoWhite",
        "Moccasin",
        "Bisque",
        "MistyRose",
        "BlanchedAlmond",
        "PapayaWhip",
        "LavenderBlush",
        "SeaShell",
        "Cornsilk",
        "LemonChiffon",
        "FloralWhite",
        "Snow",
        "Yellow",
        "LightYellow",
        "Ivory",
        "White",
    };
    internal static CultureInfo? Culture(string key)
    {
        if (key == "null") return null;
        if (key == "invariant") return CultureInfo.InvariantCulture;
        if (key == "custom-list")
        {
            var result = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
            result.TextInfo.ListSeparator = "|";
            return result;
        }
        if (key == "custom-decimal-comma")
        {
            var result = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            result.NumberFormat.NumberDecimalSeparator = ",,";
            result.NumberFormat.NumberGroupSeparator = "_";
            result.TextInfo.ListSeparator = "|";
            return result;
        }
        if (key == "custom-decimal-dot")
        {
            var result = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            result.NumberFormat.NumberDecimalSeparator = ".,";
            result.NumberFormat.NumberGroupSeparator = "_";
            result.TextInfo.ListSeparator = ";";
            return result;
        }
        return CultureInfo.GetCultureInfo(key);
    }

    internal static IEnumerable<ParseVector> All()
    {
        int id = 0;
        ParseVector Make(string? text, string culture = "invariant", string current = "en-US", string entry = "instance")
            => new ParseVector((++id).ToString("D6", CultureInfo.InvariantCulture), entry, culture, current, text);

        foreach (string entry in new[] { "static", "instance", "inherited" })
        foreach (string current in new[] { "en-US", "de-DE" })
        foreach (string? text in new string?[] { null, "", " ", "Red", "sc#0.1,0.2,0.3", "sc#0,1;0,2;0,3" })
            yield return Make(text, "null", current, entry);

        foreach (string name in Names)
        {
            yield return Make(name);
            yield return Make(name.ToLowerInvariant());
            yield return Make(name.ToUpperInvariant());
            yield return Make(string.Concat(name.Select((c, i) => i % 2 == 0 ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c))));
            yield return Make("\t\u00a0" + name + "\u2003\r\n");
        }

        for (int value = 0; value < 4096; value++)
            yield return Make("#" + value.ToString("X3", CultureInfo.InvariantCulture));
        for (int position = 0; position < 4; position++)
        for (int nibble = 0; nibble < 16; nibble++)
        {
            var digits = "a5F0".ToCharArray();
            digits[position] = "0123456789abcdef"[nibble];
            yield return Make("#" + new string(digits));
        }
        for (int channel = 0; channel < 4; channel++)
        for (int value = 0; value < 256; value++)
        {
            byte[] channels = { 128, 26, 127, 240 };
            channels[channel] = (byte)value;
            yield return Make("#" + string.Concat(channels.Select(b => b.ToString("x2", CultureInfo.InvariantCulture))));
        }
        foreach (string text in new[] { "#abcdef", "#ABCDEF", "#123456", "\t#8aBc\r\n", " #12345678 ", "#00000000", "#ffffffff", "#00FFFFFF" })
            yield return Make(text);
        for (int length = 0; length <= 20; length++)
            yield return Make("#" + new string('1', length));
        foreach (int length in new[] { 3, 4, 6, 8 })
        foreach (int position in Enumerable.Range(0, length))
        foreach (char invalid in new[] { 'g', 'G', '/', ':', '@', '`', '+', '-', ' ', '\t', '\0', '\uff11', '\u0661' })
        {
            var chars = new string('A', length).ToCharArray();
            chars[position] = invalid;
            yield return Make("#" + new string(chars));
        }

        foreach (string text in new[] { "rebeccapurple", "Grey", "DarkGrey", "LightSlateGrey", "UnknownColor", "0xFFFF0000", "4294901760", "Red Blue", "Red\0", "\u200bRed", "\ufeffRed", "red,", "\"Red\"", "Khaki", "ſalmon", "İndigo", "ıvory", "SC#1,0,0", "Sc#1,0,0", "sC#1,0,0", "sc #1,0,0", "sc＃1,0,0", "ContextColor", "ContextColor ", "ContextColor\tprofile.icc 1,0,0", "ContextColor profile.icc 1,0,0", "contextcolor bad", " CONTEXTCOLOR profile.icc 1 " })
            yield return Make(text);

        string[] commonSc = {
            "sc#", "sc# ", "sc#0", "sc#0 1", "sc#0,1", "sc#0,1,2", "sc#0,1,2,3", "sc#0,1,2,3,4",
            "sc#0,1,2,3,no", "sc#0,1,2,3,4,", "sc#0,1,2,3,4,,", "sc#0,1,2,3,,4", "sc#no,1,2", "sc#0,no,2", "sc#0,1,no", "sc#0,1,2,no",
            "sc#,0,1,2", "sc#0,,1,2", "sc#0,1,,2", "sc#0,1,2,", "sc#0, ,1,2", "sc#0 , 1 , 2", "sc#0  1  2", "sc# 0 1 2 ",
            "sc#0\t1\r\n2", "sc#0\u00a01\u20032", "sc#0\v1\f2", "sc#0\u200b1\u200b2", "sc#'0',1,2", "sc#\"0\",1,2",
            "sc#0.1,0.2,0.3", "sc#0.1;0.2;0.3", "sc#0,1;0,2;0,3", "sc#0,1 0,2 0,3", "sc#1_234;0;0", "sc#1,234 0 0",
            "sc#+0,-0,1", "sc#-0,0,-0,0", "sc#1e-45,1e-40,1e-20", "sc#1e-3,2E+0,-3e1", "sc#1e1000,0,0", "sc#-1e1000,0,0",
            "sc#NaN,0,1", "sc#1,NaN,0,1", "sc#Infinity,-Infinity,NaN", "sc#∞,-∞,NaN", "sc#0x1,0,0", "sc#1f,0,0",
            "sc#1.0000001,0.0031308,0.04045,-0.25", "sc#-0.25,2,-1,0.49999997", "sc#0,1,2\0", "sc#0|1|2",
            "sc#0,,1;0,,2;0,,3", "sc#0.,1,0.,2,0.,3", "sc#0.,1 0.,2 0.,3", "sc#1_234,0,0"
        };
        foreach (string current in new[] { "en-US", "de-DE" })
        foreach (string culture in new[] { "invariant", "en-US", "de-DE", "fr-FR", "null", "custom-list", "custom-decimal-comma", "custom-decimal-dot" })
        foreach (string text in commonSc)
            yield return Make(text, culture, current);

        // Move the same special value through all four channels to preserve alpha-specific behavior.
        foreach (string scalar in new[] { "0", "-0", "0.5", "-1", "1.1", "NaN", "Infinity", "-Infinity", "3.4028235E38", "-3.4028235E38", "1.40129846E-45", "1E-999", "0.49999997", "0.0031308" })
        for (int position = 0; position < 4; position++)
        {
            string[] tokens = { "0.5", "0.25", "0.75", "0.125" };
            tokens[position] = scalar;
            yield return Make("sc#" + string.Join(",", tokens));
        }
    }
}

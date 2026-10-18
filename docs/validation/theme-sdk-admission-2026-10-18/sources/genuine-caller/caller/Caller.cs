// SPDX-License-Identifier: MIT
extern alias Aero;
extern alias Aero2;
extern alias AeroLite;
extern alias Classic;
extern alias Luna;
extern alias Royale;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

// Compile once against six genuine REF owners; retain this caller unchanged.
public sealed class EnumSignatures
{
    public Aero::Microsoft.Windows.Themes.ScrollGlyph AeroScrollGlyph;
    public Aero2::Microsoft.Windows.Themes.ScrollGlyph Aero2ScrollGlyph;
    public AeroLite::Microsoft.Windows.Themes.ScrollGlyph AeroLiteScrollGlyph;
    public Classic::Microsoft.Windows.Themes.ClassicBorderStyle ClassicBorderStyle;
    public Luna::Microsoft.Windows.Themes.ScrollGlyph LunaScrollGlyph;
    public Luna::Microsoft.Windows.Themes.ThemeColor LunaThemeColor;
    public Royale::Microsoft.Windows.Themes.ScrollGlyph RoyaleScrollGlyph;

    public static Aero::Microsoft.Windows.Themes.ScrollGlyph Identity(Aero::Microsoft.Windows.Themes.ScrollGlyph value) => value;
    public static Aero2::Microsoft.Windows.Themes.ScrollGlyph Identity(Aero2::Microsoft.Windows.Themes.ScrollGlyph value) => value;
    public static AeroLite::Microsoft.Windows.Themes.ScrollGlyph Identity(AeroLite::Microsoft.Windows.Themes.ScrollGlyph value) => value;
    public static Classic::Microsoft.Windows.Themes.ClassicBorderStyle Identity(Classic::Microsoft.Windows.Themes.ClassicBorderStyle value) => value;
    public static Luna::Microsoft.Windows.Themes.ScrollGlyph Identity(Luna::Microsoft.Windows.Themes.ScrollGlyph value) => value;
    public static Luna::Microsoft.Windows.Themes.ThemeColor Identity(Luna::Microsoft.Windows.Themes.ThemeColor value) => value;
    public static Royale::Microsoft.Windows.Themes.ScrollGlyph Identity(Royale::Microsoft.Windows.Themes.ScrollGlyph value) => value;
}

public static class EnumExercise
{
    public static string Run()
    {
        Type[] types =
        [
            typeof(Aero::Microsoft.Windows.Themes.ScrollGlyph),
            typeof(Aero2::Microsoft.Windows.Themes.ScrollGlyph),
            typeof(AeroLite::Microsoft.Windows.Themes.ScrollGlyph),
            typeof(Classic::Microsoft.Windows.Themes.ClassicBorderStyle),
            typeof(Luna::Microsoft.Windows.Themes.ScrollGlyph),
            typeof(Luna::Microsoft.Windows.Themes.ThemeColor),
            typeof(Royale::Microsoft.Windows.Themes.ScrollGlyph),
        ];
        string[] expectedOwners =
        [
            "PresentationFramework.Aero", "PresentationFramework.Aero2", "PresentationFramework.AeroLite",
            "PresentationFramework.Classic", "PresentationFramework.Luna", "PresentationFramework.Luna", "PresentationFramework.Royale",
        ];
        string[] slots =
        [
            "AeroScrollGlyph", "Aero2ScrollGlyph", "AeroLiteScrollGlyph", "ClassicBorderStyle",
            "LunaScrollGlyph", "LunaThemeColor", "RoyaleScrollGlyph",
        ];
        int[] literalCounts = [7, 7, 3, 17, 7, 3, 7];
        if (types.Length != 7 || types.Distinct().Count() != 7 ||
            types.Select(t => t.AssemblyQualifiedName).Distinct(StringComparer.Ordinal).Count() != 7)
            throw new InvalidDataException("Exactly seven distinct owner-qualified enum types required.");
        var observations = types.Select((t, index) =>
        {
            if (!t.IsEnum || Enum.GetUnderlyingType(t) != typeof(int) || t.Assembly.GetName().Name != expectedOwners[index])
                throw new InvalidDataException("Enum owner or Int32 backing type mismatch: " + t);
            var identity = typeof(EnumSignatures).GetMethod("Identity", [t])
                ?? throw new MissingMethodException("Missing typed Identity: " + t);
            var slot = typeof(EnumSignatures).GetField(slots[index])
                ?? throw new MissingFieldException("Missing owner-specific typed field: " + t);
            if (slot.FieldType != t || identity.ReturnType != t || identity.GetParameters()[0].ParameterType != t)
                throw new InvalidDataException("Genuine-compiled typed signature did not bind.");
            var holder = new EnumSignatures();
            var names = Enum.GetNames(t);
            var values = Enum.GetValues(t);
            if (names.Length != values.Length || names.Length != literalCounts[index])
                throw new InvalidDataException("Enum names/value count mismatch.");
            var members = names.Select((name, i) =>
            {
                var value = values.GetValue(i)!;
                var field = t.GetField(name)!;
                if (Convert.ToInt32(value, CultureInfo.InvariantCulture) != (int)field.GetRawConstantValue()! ||
                    !Enum.Parse(t, name).Equals(value) || !identity.Invoke(null, [value])!.Equals(value))
                    throw new InvalidDataException("Enum literal, parse or typed Identity mismatch: " + t + "." + name);
                slot.SetValue(holder, value);
                if (!slot.GetValue(holder)!.Equals(value)) throw new InvalidDataException("Typed field roundtrip failed.");
                return new { name, value = Convert.ToInt32(value, CultureInfo.InvariantCulture),
                    flags = (int)field.Attributes, attributes = Attributes(field) };
            }).ToArray();
            var valueField = t.GetField("value__")!;
            return new { name = t.FullName, owner = t.Assembly.FullName, flags = (int)t.Attributes,
                attributes = Attributes(t), members,
                valueField = new { flags = (int)valueField.Attributes, attributes = Attributes(valueField) } };
        }).ToArray();
        var owners = types.Select(t => t.Assembly).Distinct().Select(a =>
            new { identity = a.FullName, path = a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray();
        return JsonSerializer.Serialize(new { owners, observations });
    }

    private static object[] Attributes(MemberInfo member) => member.GetCustomAttributesData().Select(a => (object)new
    {
        type = a.AttributeType.FullName,
        arguments = a.ConstructorArguments.Select(v => new { type = v.ArgumentType.FullName,
            value = Convert.ToString(v.Value, CultureInfo.InvariantCulture) }).ToArray(),
        named = a.NamedArguments.Select(v => new { v.MemberName, v.IsField, type = v.TypedValue.ArgumentType.FullName,
            value = Convert.ToString(v.TypedValue.Value, CultureInfo.InvariantCulture) }).ToArray()
    }).ToArray();
}

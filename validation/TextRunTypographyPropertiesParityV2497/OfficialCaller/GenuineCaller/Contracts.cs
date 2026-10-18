using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media.TextFormatting;

public static class TextRunTypographyPropertiesOfficialCallerV2397
{
    public static int Observe()
    {
        int checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }

        var firstDerived = new DerivedTypography(alternate: false);
        TextRunTypographyProperties first = firstDerived;
        Check(first.StandardLigatures == true, "first StandardLigatures dispatch"); // 1
        Check(first.ContextualLigatures == false, "first ContextualLigatures dispatch"); // 2
        Check(first.DiscretionaryLigatures == true, "first DiscretionaryLigatures dispatch"); // 3
        Check(first.HistoricalLigatures == false, "first HistoricalLigatures dispatch"); // 4
        Check(first.ContextualAlternates == true, "first ContextualAlternates dispatch"); // 5
        Check(first.HistoricalForms == false, "first HistoricalForms dispatch"); // 6
        Check(first.Kerning == true, "first Kerning dispatch"); // 7
        Check(first.CapitalSpacing == false, "first CapitalSpacing dispatch"); // 8
        Check(first.CaseSensitiveForms == true, "first CaseSensitiveForms dispatch"); // 9
        Check(first.StylisticSet1 == false, "first StylisticSet1 dispatch"); // 10
        Check(first.StylisticSet2 == true, "first StylisticSet2 dispatch"); // 11
        Check(first.StylisticSet3 == false, "first StylisticSet3 dispatch"); // 12
        Check(first.StylisticSet4 == true, "first StylisticSet4 dispatch"); // 13
        Check(first.StylisticSet5 == false, "first StylisticSet5 dispatch"); // 14
        Check(first.StylisticSet6 == true, "first StylisticSet6 dispatch"); // 15
        Check(first.StylisticSet7 == false, "first StylisticSet7 dispatch"); // 16
        Check(first.StylisticSet8 == true, "first StylisticSet8 dispatch"); // 17
        Check(first.StylisticSet9 == false, "first StylisticSet9 dispatch"); // 18
        Check(first.StylisticSet10 == true, "first StylisticSet10 dispatch"); // 19
        Check(first.StylisticSet11 == false, "first StylisticSet11 dispatch"); // 20
        Check(first.StylisticSet12 == true, "first StylisticSet12 dispatch"); // 21
        Check(first.StylisticSet13 == false, "first StylisticSet13 dispatch"); // 22
        Check(first.StylisticSet14 == true, "first StylisticSet14 dispatch"); // 23
        Check(first.StylisticSet15 == false, "first StylisticSet15 dispatch"); // 24
        Check(first.StylisticSet16 == true, "first StylisticSet16 dispatch"); // 25
        Check(first.StylisticSet17 == false, "first StylisticSet17 dispatch"); // 26
        Check(first.StylisticSet18 == true, "first StylisticSet18 dispatch"); // 27
        Check(first.StylisticSet19 == false, "first StylisticSet19 dispatch"); // 28
        Check(first.StylisticSet20 == true, "first StylisticSet20 dispatch"); // 29
        Check(first.SlashedZero == false, "first SlashedZero dispatch"); // 30
        Check(first.MathematicalGreek == true, "first MathematicalGreek dispatch"); // 31
        Check(first.EastAsianExpertForms == false, "first EastAsianExpertForms dispatch"); // 32
        Check(first.Variants == (FontVariants)(-101), "first undefined signed Variants dispatch"); // 33
        Check(first.Capitals == (FontCapitals)102, "first undefined Capitals dispatch"); // 34
        Check(first.Fraction == (FontFraction)(-103), "first undefined signed Fraction dispatch"); // 35
        Check(first.NumeralStyle == (FontNumeralStyle)104, "first undefined NumeralStyle dispatch"); // 36
        Check(first.NumeralAlignment == (FontNumeralAlignment)(-105), "first undefined signed NumeralAlignment dispatch"); // 37
        Check(first.EastAsianWidths == (FontEastAsianWidths)106, "first undefined EastAsianWidths dispatch"); // 38
        Check(first.EastAsianLanguage == (FontEastAsianLanguage)(-107), "first undefined signed EastAsianLanguage dispatch"); // 39
        Check(first.StandardSwashes == int.MinValue, "first StandardSwashes dispatch"); // 40
        Check(first.ContextualSwashes == -17, "first ContextualSwashes dispatch"); // 41
        Check(first.StylisticAlternates == 23, "first StylisticAlternates dispatch"); // 42
        Check(first.AnnotationAlternates == int.MaxValue, "first AnnotationAlternates dispatch"); // 43

        var secondDerived = new DerivedTypography(alternate: true);
        TextRunTypographyProperties second = secondDerived;
        Check(second.StandardLigatures == false, "second StandardLigatures dispatch"); // 44
        Check(second.ContextualLigatures == true, "second ContextualLigatures dispatch"); // 45
        Check(second.DiscretionaryLigatures == false, "second DiscretionaryLigatures dispatch"); // 46
        Check(second.HistoricalLigatures == true, "second HistoricalLigatures dispatch"); // 47
        Check(second.ContextualAlternates == false, "second ContextualAlternates dispatch"); // 48
        Check(second.HistoricalForms == true, "second HistoricalForms dispatch"); // 49
        Check(second.Kerning == false, "second Kerning dispatch"); // 50
        Check(second.CapitalSpacing == true, "second CapitalSpacing dispatch"); // 51
        Check(second.CaseSensitiveForms == false, "second CaseSensitiveForms dispatch"); // 52
        Check(second.StylisticSet1 == true, "second StylisticSet1 dispatch"); // 53
        Check(second.StylisticSet2 == false, "second StylisticSet2 dispatch"); // 54
        Check(second.StylisticSet3 == true, "second StylisticSet3 dispatch"); // 55
        Check(second.StylisticSet4 == false, "second StylisticSet4 dispatch"); // 56
        Check(second.StylisticSet5 == true, "second StylisticSet5 dispatch"); // 57
        Check(second.StylisticSet6 == false, "second StylisticSet6 dispatch"); // 58
        Check(second.StylisticSet7 == true, "second StylisticSet7 dispatch"); // 59
        Check(second.StylisticSet8 == false, "second StylisticSet8 dispatch"); // 60
        Check(second.StylisticSet9 == true, "second StylisticSet9 dispatch"); // 61
        Check(second.StylisticSet10 == false, "second StylisticSet10 dispatch"); // 62
        Check(second.StylisticSet11 == true, "second StylisticSet11 dispatch"); // 63
        Check(second.StylisticSet12 == false, "second StylisticSet12 dispatch"); // 64
        Check(second.StylisticSet13 == true, "second StylisticSet13 dispatch"); // 65
        Check(second.StylisticSet14 == false, "second StylisticSet14 dispatch"); // 66
        Check(second.StylisticSet15 == true, "second StylisticSet15 dispatch"); // 67
        Check(second.StylisticSet16 == false, "second StylisticSet16 dispatch"); // 68
        Check(second.StylisticSet17 == true, "second StylisticSet17 dispatch"); // 69
        Check(second.StylisticSet18 == false, "second StylisticSet18 dispatch"); // 70
        Check(second.StylisticSet19 == true, "second StylisticSet19 dispatch"); // 71
        Check(second.StylisticSet20 == false, "second StylisticSet20 dispatch"); // 72
        Check(second.SlashedZero == true, "second SlashedZero dispatch"); // 73
        Check(second.MathematicalGreek == false, "second MathematicalGreek dispatch"); // 74
        Check(second.EastAsianExpertForms == true, "second EastAsianExpertForms dispatch"); // 75
        Check(second.Variants == (FontVariants)201, "second undefined Variants dispatch"); // 76
        Check(second.Capitals == (FontCapitals)(-202), "second undefined signed Capitals dispatch"); // 77
        Check(second.Fraction == (FontFraction)203, "second undefined Fraction dispatch"); // 78
        Check(second.NumeralStyle == (FontNumeralStyle)(-204), "second undefined signed NumeralStyle dispatch"); // 79
        Check(second.NumeralAlignment == (FontNumeralAlignment)205, "second undefined NumeralAlignment dispatch"); // 80
        Check(second.EastAsianWidths == (FontEastAsianWidths)(-206), "second undefined signed EastAsianWidths dispatch"); // 81
        Check(second.EastAsianLanguage == (FontEastAsianLanguage)207, "second undefined EastAsianLanguage dispatch"); // 82
        Check(second.StandardSwashes == int.MaxValue, "second StandardSwashes dispatch"); // 83
        Check(second.ContextualSwashes == 31, "second ContextualSwashes dispatch"); // 84
        Check(second.StylisticAlternates == -47, "second StylisticAlternates dispatch"); // 85
        Check(second.AnnotationAlternates == int.MinValue, "second AnnotationAlternates dispatch"); // 86

        TextRunTypographyProperties alias = first;
        Check(ReferenceEquals(first, alias) && first.Equals(alias) && object.Equals(first, alias), "same reference equality"); // 87
        var sameValues = new DerivedTypography(alternate: false);
        Check(!ReferenceEquals(first, sameValues), "equal property profiles remain different instances"); // 88
        Check(!first.Equals(sameValues) && !object.Equals(first, sameValues), "equal profiles do not imply value equality"); // 89
        Check(!first.Equals(null) && !first.Equals(new object()), "reference equality rejects null and other object"); // 90
        Check(first!.GetHashCode() == RuntimeHelpers.GetHashCode(first) && first!.GetHashCode() == alias.GetHashCode(), "inherited identity hash"); // 91
        firstDerived.NotifyPropertiesChanged();
        Check(first.StandardLigatures && first.StandardSwashes == int.MinValue && first.Variants == (FontVariants)(-101), "protected notification callable through derived wrapper without changing supplied getters"); // 92
        secondDerived.NotifyPropertiesChanged();
        secondDerived.NotifyPropertiesChanged();
        Check(second.ContextualLigatures && second.ContextualSwashes == 31 && second.Capitals == (FontCapitals)(-202), "repeated protected notification remains callable through consumer wrapper"); // 93

        Type type = typeof(TextRunTypographyProperties);
        const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        const BindingFlags declaredProtected = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Check(type.IsPublic && type.IsClass && type.IsAbstract && !type.IsSealed && !type.IsGenericType && type.BaseType == typeof(object) && type.IsAutoLayout && (type.Attributes & TypeAttributes.BeforeFieldInit) != 0, "public abstract class flags"); // 94
        Check(type.GetCustomAttributesData().Count == 0 && type.GetInterfaces().Length == 0, "no class attributes or interfaces"); // 95
        var constructors = type.GetConstructors(declaredProtected).Where(c => c.IsFamily || c.IsFamilyOrAssembly).ToArray();
        Check(constructors.Length == 1 && constructors[0].IsFamily && !constructors[0].IsStatic && !constructors[0].IsVirtual && constructors[0].IsSpecialName && (constructors[0].Attributes & MethodAttributes.RTSpecialName) != 0, "single protected constructor"); // 96
        Check(type.GetConstructors(declaredPublic).Length == 0 && type.GetConstructor(Type.EmptyTypes) is null, "no public constructor"); // 97
        Check(constructors[0].GetParameters().Length == 0 && constructors[0].GetCustomAttributesData().Count == 0 && constructors[0].CallingConvention == (CallingConventions.Standard | CallingConventions.HasThis), "protected constructor exact parameterless signature"); // 98
        (string Name, Type Type)[] expectedProperties =
        [
            ("StandardLigatures", typeof(bool)), ("ContextualLigatures", typeof(bool)), ("DiscretionaryLigatures", typeof(bool)),
            ("HistoricalLigatures", typeof(bool)), ("ContextualAlternates", typeof(bool)), ("HistoricalForms", typeof(bool)),
            ("Kerning", typeof(bool)), ("CapitalSpacing", typeof(bool)), ("CaseSensitiveForms", typeof(bool)),
            ("StylisticSet1", typeof(bool)), ("StylisticSet2", typeof(bool)), ("StylisticSet3", typeof(bool)),
            ("StylisticSet4", typeof(bool)), ("StylisticSet5", typeof(bool)), ("StylisticSet6", typeof(bool)),
            ("StylisticSet7", typeof(bool)), ("StylisticSet8", typeof(bool)), ("StylisticSet9", typeof(bool)),
            ("StylisticSet10", typeof(bool)), ("StylisticSet11", typeof(bool)), ("StylisticSet12", typeof(bool)),
            ("StylisticSet13", typeof(bool)), ("StylisticSet14", typeof(bool)), ("StylisticSet15", typeof(bool)),
            ("StylisticSet16", typeof(bool)), ("StylisticSet17", typeof(bool)), ("StylisticSet18", typeof(bool)),
            ("StylisticSet19", typeof(bool)), ("StylisticSet20", typeof(bool)), ("SlashedZero", typeof(bool)),
            ("MathematicalGreek", typeof(bool)), ("EastAsianExpertForms", typeof(bool)),
            ("Variants", typeof(FontVariants)), ("Capitals", typeof(FontCapitals)), ("Fraction", typeof(FontFraction)),
            ("NumeralStyle", typeof(FontNumeralStyle)), ("NumeralAlignment", typeof(FontNumeralAlignment)),
            ("EastAsianWidths", typeof(FontEastAsianWidths)), ("EastAsianLanguage", typeof(FontEastAsianLanguage)),
            ("StandardSwashes", typeof(int)), ("ContextualSwashes", typeof(int)),
            ("StylisticAlternates", typeof(int)), ("AnnotationAlternates", typeof(int)),
        ];
        var properties = type.GetProperties(declaredPublic).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
        Check(properties.Length == 43 && properties.Select(p => (p.Name, p.PropertyType)).SequenceEqual(expectedProperties.OrderBy(p => p.Name, StringComparer.Ordinal)), "exact 43 public property names and types"); // 99
        Check(properties.All(p => p.GetSetMethod(true) is null && p.GetIndexParameters().Length == 0 && p.GetCustomAttributesData().Count == 0), "getter-only nonindexed properties without attributes"); // 100
        Check(properties.All(p => p.GetGetMethod(true) is { IsPublic: true, IsStatic: false, IsAbstract: true, IsVirtual: true, IsFinal: false, IsSpecialName: true } getter && (getter.Attributes & MethodAttributes.NewSlot) != 0 && getter.IsHideBySig), "abstract public virtual newslot getters"); // 101
        var methods = type.GetMethods(declaredPublic);
        Check(methods.Length == 43 && methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(expectedProperties.Select(p => "get_" + p.Name).OrderBy(n => n, StringComparer.Ordinal)) && methods.All(m => m.GetParameters().Length == 0 && !m.IsGenericMethod && m.GetCustomAttributesData().Count == 0), "only 43 declared public getter methods"); // 102
        var protectedMethods = type.GetMethods(declaredProtected).Where(m => m.IsFamily || m.IsFamilyOrAssembly).ToArray();
        Check(protectedMethods.Length == 1 && protectedMethods[0].Name == "OnPropertiesChanged" && protectedMethods[0].IsFamily && protectedMethods[0].ReturnType == typeof(void) && protectedMethods[0].GetParameters().Length == 0 && !protectedMethods[0].IsStatic && !protectedMethods[0].IsVirtual && !protectedMethods[0].IsAbstract, "exact protected OnPropertiesChanged callable shape"); // 103
        var changed = protectedMethods[0];
        Check(!changed.IsGenericMethod && changed.IsHideBySig && !changed.IsSpecialName && changed.GetCustomAttributesData().Count == 0 && changed.ReturnParameter.Attributes == ParameterAttributes.None && changed.ReturnParameter.GetCustomAttributesData().Count == 0 && changed.ReturnParameter.GetRequiredCustomModifiers().Length == 0 && changed.ReturnParameter.GetOptionalCustomModifiers().Length == 0, "notification has no attributes generic parameters or return modifiers"); // 104
        Check(type.GetMethod("Equals", new[] { typeof(object) })!.DeclaringType == typeof(object) && type.GetMethod("GetHashCode", Type.EmptyTypes)!.DeclaringType == typeof(object), "Equals and GetHashCode inherited from object"); // 105
        Check(type.GetFields(declaredPublic).Length == 0 && type.GetEvents(declaredPublic).Length == 0 && type.GetNestedTypes(BindingFlags.Public).Length == 0, "no public fields events or nested types"); // 106
        Check(methods.All(m => m.ReturnParameter.Attributes == ParameterAttributes.None && m.ReturnParameter.GetCustomAttributesData().Count == 0 && m.ReturnParameter.GetRequiredCustomModifiers().Length == 0 && m.ReturnParameter.GetOptionalCustomModifiers().Length == 0) && properties.All(p => p.GetRequiredCustomModifiers().Length == 0 && p.GetOptionalCustomModifiers().Length == 0), "getter returns and properties have no attributes or custom modifiers"); // 107
        return checks;
    }

    private sealed class DerivedTypography(bool alternate) : TextRunTypographyProperties
    {
        public override bool StandardLigatures => !alternate;
        public override bool ContextualLigatures => alternate;
        public override bool DiscretionaryLigatures => !alternate;
        public override bool HistoricalLigatures => alternate;
        public override bool ContextualAlternates => !alternate;
        public override bool HistoricalForms => alternate;
        public override bool Kerning => !alternate;
        public override bool CapitalSpacing => alternate;
        public override bool CaseSensitiveForms => !alternate;
        public override bool StylisticSet1 => alternate;
        public override bool StylisticSet2 => !alternate;
        public override bool StylisticSet3 => alternate;
        public override bool StylisticSet4 => !alternate;
        public override bool StylisticSet5 => alternate;
        public override bool StylisticSet6 => !alternate;
        public override bool StylisticSet7 => alternate;
        public override bool StylisticSet8 => !alternate;
        public override bool StylisticSet9 => alternate;
        public override bool StylisticSet10 => !alternate;
        public override bool StylisticSet11 => alternate;
        public override bool StylisticSet12 => !alternate;
        public override bool StylisticSet13 => alternate;
        public override bool StylisticSet14 => !alternate;
        public override bool StylisticSet15 => alternate;
        public override bool StylisticSet16 => !alternate;
        public override bool StylisticSet17 => alternate;
        public override bool StylisticSet18 => !alternate;
        public override bool StylisticSet19 => alternate;
        public override bool StylisticSet20 => !alternate;
        public override bool SlashedZero => alternate;
        public override bool MathematicalGreek => !alternate;
        public override bool EastAsianExpertForms => alternate;
        public override FontVariants Variants => alternate ? (FontVariants)201 : (FontVariants)(-101);
        public override FontCapitals Capitals => alternate ? (FontCapitals)(-202) : (FontCapitals)102;
        public override FontFraction Fraction => alternate ? (FontFraction)203 : (FontFraction)(-103);
        public override FontNumeralStyle NumeralStyle => alternate ? (FontNumeralStyle)(-204) : (FontNumeralStyle)104;
        public override FontNumeralAlignment NumeralAlignment => alternate ? (FontNumeralAlignment)205 : (FontNumeralAlignment)(-105);
        public override FontEastAsianWidths EastAsianWidths => alternate ? (FontEastAsianWidths)(-206) : (FontEastAsianWidths)106;
        public override FontEastAsianLanguage EastAsianLanguage => alternate ? (FontEastAsianLanguage)207 : (FontEastAsianLanguage)(-107);
        public override int StandardSwashes => alternate ? int.MaxValue : int.MinValue;
        public override int ContextualSwashes => alternate ? 31 : -17;
        public override int StylisticAlternates => alternate ? -47 : 23;
        public override int AnnotationAlternates => alternate ? int.MinValue : int.MaxValue;
        internal void NotifyPropertiesChanged() => OnPropertiesChanged();
    }
}

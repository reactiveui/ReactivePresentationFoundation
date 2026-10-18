using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Media;

public static class NumberSubstitutionOfficialCallerV2382
{
    public static int Observe()
    {
        int checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }

        NumberSubstitution defaults = new();
        Check(defaults.CultureSource == NumberCultureSource.Text, "default CLR culture source"); // 1
        Check(defaults.CultureOverride is null, "default CLR culture override"); // 2
        Check(defaults.Substitution == NumberSubstitutionMethod.AsCulture, "default CLR substitution"); // 3
        Check((int)NumberCultureSource.Text == 0 && (int)NumberCultureSource.User == 1 && (int)NumberCultureSource.Override == 2, "culture enum values"); // 4
        Check((int)NumberSubstitutionMethod.AsCulture == 0 && (int)NumberSubstitutionMethod.Context == 1 && (int)NumberSubstitutionMethod.European == 2 && (int)NumberSubstitutionMethod.NativeNational == 3 && (int)NumberSubstitutionMethod.Traditional == 4, "substitution enum values"); // 5
        CultureInfo specific = new("en-US");
        NumberSubstitution explicitValue = new(source: NumberCultureSource.Override, cultureOverride: specific, substitution: NumberSubstitutionMethod.Traditional);
        Check(explicitValue.CultureSource == NumberCultureSource.Override && ReferenceEquals(explicitValue.CultureOverride, specific) && explicitValue.Substitution == NumberSubstitutionMethod.Traditional, "named constructor stores exact values"); // 6
        NumberSubstitution odd = new(source: (NumberCultureSource)(-1), cultureOverride: null!, substitution: (NumberSubstitutionMethod)5);
        Check((int)odd.CultureSource == -1 && odd.CultureOverride is null && (int)odd.Substitution == 5, "constructor accepts enum values rejected by setters"); // 7
        NumberSubstitution extreme = new(source: (NumberCultureSource)int.MinValue, cultureOverride: specific, substitution: (NumberSubstitutionMethod)int.MaxValue);
        Check((int)extreme.CultureSource == int.MinValue && ReferenceEquals(extreme.CultureOverride, specific) && (int)extreme.Substitution == int.MaxValue, "constructor accepts extreme signed enums"); // 8
        defaults.CultureSource = NumberCultureSource.User;
        Check(defaults.CultureSource == NumberCultureSource.User, "CLR source User setter"); // 9
        defaults.CultureSource = NumberCultureSource.Override;
        Check(defaults.CultureSource == NumberCultureSource.Override, "CLR source upper bound setter"); // 10
        Check(Throws<InvalidEnumArgumentException>(() => defaults.CultureSource = (NumberCultureSource)(-1), "CultureSource", true) && defaults.CultureSource == NumberCultureSource.Override, "source negative rejected without mutation"); // 11
        Check(Throws<InvalidEnumArgumentException>(() => defaults.CultureSource = (NumberCultureSource)3, "CultureSource", true) && defaults.CultureSource == NumberCultureSource.Override, "source first value above range rejected"); // 12
        Check(Throws<InvalidEnumArgumentException>(() => defaults.CultureSource = (NumberCultureSource)int.MinValue, "CultureSource", true) && defaults.CultureSource == NumberCultureSource.Override, "source minimum rejected"); // 13
        Check(Throws<InvalidEnumArgumentException>(() => defaults.CultureSource = (NumberCultureSource)int.MaxValue, "CultureSource", true) && defaults.CultureSource == NumberCultureSource.Override, "source maximum rejected"); // 14
        defaults.CultureSource = NumberCultureSource.Text;
        Check(defaults.CultureSource == NumberCultureSource.Text, "CLR source lower bound setter"); // 15
        defaults.Substitution = NumberSubstitutionMethod.Context;
        Check(defaults.Substitution == NumberSubstitutionMethod.Context, "CLR substitution Context setter"); // 16
        defaults.Substitution = NumberSubstitutionMethod.European;
        Check(defaults.Substitution == NumberSubstitutionMethod.European, "CLR substitution European setter"); // 17
        defaults.Substitution = NumberSubstitutionMethod.NativeNational;
        Check(defaults.Substitution == NumberSubstitutionMethod.NativeNational, "CLR substitution NativeNational setter"); // 18
        defaults.Substitution = NumberSubstitutionMethod.Traditional;
        Check(defaults.Substitution == NumberSubstitutionMethod.Traditional, "CLR substitution upper bound setter"); // 19
        Check(Throws<InvalidEnumArgumentException>(() => defaults.Substitution = (NumberSubstitutionMethod)(-1), "Substitution", true) && defaults.Substitution == NumberSubstitutionMethod.Traditional, "substitution negative rejected without mutation"); // 20
        Check(Throws<InvalidEnumArgumentException>(() => defaults.Substitution = (NumberSubstitutionMethod)5, "Substitution", true) && defaults.Substitution == NumberSubstitutionMethod.Traditional, "substitution first value above range rejected"); // 21
        Check(Throws<InvalidEnumArgumentException>(() => defaults.Substitution = (NumberSubstitutionMethod)int.MinValue, "Substitution", true) && Throws<InvalidEnumArgumentException>(() => defaults.Substitution = (NumberSubstitutionMethod)int.MaxValue, "Substitution", true) && defaults.Substitution == NumberSubstitutionMethod.Traditional, "substitution signed extremes rejected"); // 22
        defaults.Substitution = NumberSubstitutionMethod.AsCulture;
        Check(defaults.Substitution == NumberSubstitutionMethod.AsCulture, "CLR substitution lower bound setter"); // 23
        defaults.CultureOverride = specific;
        Check(ReferenceEquals(defaults.CultureOverride, specific), "specific culture setter retains instance"); // 24
        CultureInfo neutral = new("en");
        Check(Throws<ArgumentException>(() => defaults.CultureOverride = neutral, null, true) && ReferenceEquals(defaults.CultureOverride, specific), "neutral CLR culture rejected without mutation or parameter name"); // 25
        Check(Throws<ArgumentException>(() => defaults.CultureOverride = CultureInfo.InvariantCulture, null, true) && ReferenceEquals(defaults.CultureOverride, specific), "invariant CLR culture rejected without mutation or parameter name"); // 26
        Check(Throws<ArgumentException>(() => _ = new NumberSubstitution(NumberCultureSource.Text, neutral, NumberSubstitutionMethod.Context), null, true), "constructor validates neutral culture even for Text source"); // 27
        Check(Throws<ArgumentException>(() => _ = new NumberSubstitution((NumberCultureSource)int.MaxValue, CultureInfo.InvariantCulture, (NumberSubstitutionMethod)int.MinValue), null, true), "constructor validates culture while accepting arbitrary enum integers"); // 28
        defaults.CultureOverride = null!;
        Check(defaults.CultureOverride is null && defaults.CultureSource == NumberCultureSource.Text && defaults.Substitution == NumberSubstitutionMethod.AsCulture, "null culture accepted independently of other CLR state"); // 29
        CultureInfo clone = (CultureInfo)specific.Clone();
        defaults.CultureOverride = clone;
        Check(!ReferenceEquals(clone, specific) && clone.Equals(specific) && ReferenceEquals(defaults.CultureOverride, clone), "equal specific culture clone retained"); // 30
        ProbeCulture neutralProbe = new(neutral: true, invariantEqual: false, hash: 23);
        Check(Throws<ArgumentException>(() => _ = new NumberSubstitution(NumberCultureSource.Override, neutralProbe, NumberSubstitutionMethod.Context), null, true) && neutralProbe.NeutralCalls == 1 && neutralProbe.EqualsCalls == 0, "neutral culture short circuit skips Equals"); // 31
        ProbeCulture invariantProbe = new(neutral: false, invariantEqual: true, hash: 29);
        Check(Throws<ArgumentException>(() => defaults.CultureOverride = invariantProbe, null, true) && invariantProbe.NeutralCalls == 1 && invariantProbe.EqualsCalls == 1 && ReferenceEquals(defaults.CultureOverride, clone), "culture validation dispatches virtual invariant equality"); // 32
        ProbeCulture acceptedProbe = new(neutral: false, invariantEqual: false, hash: 31);
        NumberSubstitution probeValue = new(NumberCultureSource.User, acceptedProbe, NumberSubstitutionMethod.Context);
        Check(ReferenceEquals(probeValue.CultureOverride, acceptedProbe) && acceptedProbe.NeutralCalls == 1 && acceptedProbe.EqualsCalls == 1, "constructor culture validation uses virtual public culture members"); // 33
        defaults.CultureOverride = acceptedProbe;
        Check(ReferenceEquals(defaults.CultureOverride, acceptedProbe) && acceptedProbe.NeutralCalls == 2 && acceptedProbe.EqualsCalls == 2, "CLR culture setter repeats canonical validation"); // 34
        NumberSubstitution plain = new();
        Check(plain.Equals(new NumberSubstitution()) && !ReferenceEquals(plain, new NumberSubstitution()), "equal default values on distinct references"); // 35
        Check(!plain.Equals(null) && !plain.Equals(new object()), "number equality rejects null and unrelated object"); // 36
        Check(explicitValue.Equals(new NumberSubstitution(NumberCultureSource.Override, clone, NumberSubstitutionMethod.Traditional)), "culture equality is structural"); // 37
        Check(!explicitValue.Equals(new NumberSubstitution(NumberCultureSource.Text, clone, NumberSubstitutionMethod.Traditional)), "source mismatch breaks equality"); // 38
        Check(!explicitValue.Equals(new NumberSubstitution(NumberCultureSource.Override, clone, NumberSubstitutionMethod.Context)), "substitution mismatch breaks equality"); // 39
        Check(!plain!.Equals(new NumberSubstitution(NumberCultureSource.Text, specific, NumberSubstitutionMethod.AsCulture)), "null left culture differs from nonnull right culture"); // 40
        Check(!explicitValue.Equals(new NumberSubstitution(NumberCultureSource.Override, null!, NumberSubstitutionMethod.Traditional)), "nonnull left culture differs from null right culture"); // 41
        Check(!explicitValue.Equals(new NumberSubstitution(NumberCultureSource.Override, new CultureInfo("ar-SA"), NumberSubstitutionMethod.Traditional)), "different specific cultures differ"); // 42
        DerivedSubstitution derived = new(NumberCultureSource.Override, clone, NumberSubstitutionMethod.Traditional);
        Check(explicitValue.Equals(derived) && derived.Equals(explicitValue) && explicitValue.GetHashCode() == derived.GetHashCode(), "derived NumberSubstitution participates in structural equality and hashing"); // 43
        Check(odd.Equals(new NumberSubstitution((NumberCultureSource)(-1), null!, (NumberSubstitutionMethod)5)), "invalid enum constructor state participates in equality"); // 44
        ProbeCulture equalProbe = new(neutral: false, invariantEqual: false, hash: 31);
        NumberSubstitution equalProbeValue = new(NumberCultureSource.User, equalProbe, NumberSubstitutionMethod.Context);
        acceptedProbe.ResetCalls();
        Check(probeValue.Equals(equalProbeValue) && acceptedProbe.EqualsCalls == 1, "number equality dispatches custom culture equality"); // 45
        acceptedProbe.ResetCalls();
        Check(!probeValue.Equals(new NumberSubstitution(NumberCultureSource.Text, equalProbe, NumberSubstitutionMethod.Context)) && acceptedProbe.EqualsCalls == 0, "source mismatch skips culture equality"); // 46
        acceptedProbe.ResetCalls();
        Check(!probeValue.Equals(new NumberSubstitution(NumberCultureSource.User, equalProbe, NumberSubstitutionMethod.Traditional)) && acceptedProbe.EqualsCalls == 0, "substitution mismatch skips culture equality"); // 47
        acceptedProbe.ResetCalls();
        Check(probeValue.Equals(probeValue) && acceptedProbe.EqualsCalls == 1, "self equality still follows canonical culture dispatch"); // 48
        Check(new NumberSubstitution().GetHashCode() == 0, "default exact hash"); // 49
        NumberSubstitution nullCultureHash = new(NumberCultureSource.Override, null!, NumberSubstitutionMethod.Traditional);
        Check(nullCultureHash.GetHashCode() == ExpectedHash(2, 4, null), "exact null-culture hash multiplication and scramble"); // 50
        Check(odd.GetHashCode() == ExpectedHash(-1, 5, null), "negative enum hash uses unchecked arithmetic"); // 51
        Check(extreme.GetHashCode() == ExpectedHash(int.MinValue, int.MaxValue, specific.GetHashCode()), "extreme enum hash includes actual culture hash"); // 52
        Check(explicitValue.GetHashCode() == ExpectedHash(2, 4, specific.GetHashCode()), "specific culture hash uses canonical arithmetic"); // 53
        acceptedProbe.ResetCalls();
        Check(probeValue.GetHashCode() == ExpectedHash(1, 1, 31) && acceptedProbe.HashCalls == 1 && acceptedProbe.EqualsCalls == 0 && acceptedProbe.NeutralCalls == 0, "hash dispatches culture GetHashCode once without revalidation"); // 54
        NumberSubstitution negativeHash = new((NumberCultureSource)int.MaxValue, new ProbeCulture(false, false, int.MinValue), (NumberSubstitutionMethod)int.MinValue);
        Check(negativeHash.GetHashCode() == ExpectedHash(int.MaxValue, int.MinValue, int.MinValue), "signed culture hash and accumulation overflow"); // 55
        Check(equalProbeValue.GetHashCode() == probeValue.GetHashCode(), "equal custom cultures have equal number hashes"); // 56
        NumberSubstitution mutableHash = new();
        mutableHash.CultureSource = NumberCultureSource.Override;
        mutableHash.Substitution = NumberSubstitutionMethod.Traditional;
        Check(mutableHash.GetHashCode() == nullCultureHash.GetHashCode(), "hash reflects mutable CLR state"); // 57

        DependencyObject target = new();
        DependencyObject other = new();
        Check(NumberSubstitution.GetCultureSource(target) == NumberCultureSource.Text, "attached source default"); // 58
        Check(NumberSubstitution.GetCultureOverride(target) is null, "attached culture default"); // 59
        Check(NumberSubstitution.GetSubstitution(target) == NumberSubstitutionMethod.AsCulture, "attached substitution default"); // 60
        Check(NumberSubstitution.CultureSourceProperty.Name == "CultureSource" && NumberSubstitution.CultureSourceProperty.PropertyType == typeof(NumberCultureSource) && NumberSubstitution.CultureSourceProperty.OwnerType == typeof(NumberSubstitution) && !NumberSubstitution.CultureSourceProperty.ReadOnly, "source DP registration"); // 61
        Check(NumberSubstitution.CultureOverrideProperty.Name == "CultureOverride" && NumberSubstitution.CultureOverrideProperty.PropertyType == typeof(CultureInfo) && NumberSubstitution.CultureOverrideProperty.OwnerType == typeof(NumberSubstitution) && !NumberSubstitution.CultureOverrideProperty.ReadOnly, "culture DP registration"); // 62
        Check(NumberSubstitution.SubstitutionProperty.Name == "Substitution" && NumberSubstitution.SubstitutionProperty.PropertyType == typeof(NumberSubstitutionMethod) && NumberSubstitution.SubstitutionProperty.OwnerType == typeof(NumberSubstitution) && !NumberSubstitution.SubstitutionProperty.ReadOnly, "substitution DP registration"); // 63
        Check(NumberSubstitution.CultureSourceProperty.ValidateValueCallback is null && NumberSubstitution.SubstitutionProperty.ValidateValueCallback is null && NumberSubstitution.CultureOverrideProperty.ValidateValueCallback is not null, "only culture DP supplies a validator"); // 64
        Check(Equals(NumberSubstitution.CultureSourceProperty.DefaultMetadata.DefaultValue, NumberCultureSource.Text) && NumberSubstitution.CultureOverrideProperty.DefaultMetadata.DefaultValue is null && Equals(NumberSubstitution.SubstitutionProperty.DefaultMetadata.DefaultValue, NumberSubstitutionMethod.AsCulture), "attached DP metadata defaults"); // 65
        Check(Throws<ArgumentNullException>(() => NumberSubstitution.GetCultureSource(null!), "target", true), "attached source getter guards target"); // 66
        Check(Throws<ArgumentNullException>(() => NumberSubstitution.SetCultureSource(null!, (NumberCultureSource)int.MinValue), "target", true), "attached source setter guards target first"); // 67
        Check(Throws<ArgumentNullException>(() => NumberSubstitution.GetCultureOverride(null!), "target", true), "attached culture getter guards target"); // 68
        Check(Throws<ArgumentNullException>(() => NumberSubstitution.SetCultureOverride(null!, neutral), "target", true), "attached culture setter guards target before culture validation"); // 69
        Check(Throws<ArgumentNullException>(() => NumberSubstitution.GetSubstitution(null!), "target", true), "attached substitution getter guards target"); // 70
        Check(Throws<ArgumentNullException>(() => NumberSubstitution.SetSubstitution(null!, (NumberSubstitutionMethod)int.MaxValue), "target", true), "attached substitution setter guards target first"); // 71
        NumberSubstitution.SetCultureSource(target, (NumberCultureSource)(-1));
        Check((int)NumberSubstitution.GetCultureSource(target) == -1, "attached source accepts negative enum unlike CLR setter"); // 72
        NumberSubstitution.SetCultureSource(target, (NumberCultureSource)int.MaxValue);
        Check((int)NumberSubstitution.GetCultureSource(target) == int.MaxValue, "attached source accepts maximum enum"); // 73
        NumberSubstitution.SetCultureSource(target, (NumberCultureSource)int.MinValue);
        Check((int)NumberSubstitution.GetCultureSource(target) == int.MinValue, "attached source accepts minimum enum"); // 74
        NumberSubstitution.SetSubstitution(target, (NumberSubstitutionMethod)5);
        Check((int)NumberSubstitution.GetSubstitution(target) == 5, "attached substitution accepts enum above CLR range"); // 75
        NumberSubstitution.SetSubstitution(target, (NumberSubstitutionMethod)(-1));
        Check((int)NumberSubstitution.GetSubstitution(target) == -1, "attached substitution accepts negative enum"); // 76
        NumberSubstitution.SetSubstitution(target, (NumberSubstitutionMethod)int.MaxValue);
        Check((int)NumberSubstitution.GetSubstitution(target) == int.MaxValue, "attached substitution accepts maximum enum"); // 77
        NumberSubstitution.SetSubstitution(target, (NumberSubstitutionMethod)int.MinValue);
        Check((int)NumberSubstitution.GetSubstitution(target) == int.MinValue, "attached substitution accepts minimum enum"); // 78
        NumberSubstitution.SetCultureOverride(target, specific);
        Check(ReferenceEquals(NumberSubstitution.GetCultureOverride(target), specific), "attached culture retains specific instance"); // 79
        Check(Throws<ArgumentException>(() => NumberSubstitution.SetCultureOverride(target, neutral)) && ReferenceEquals(NumberSubstitution.GetCultureOverride(target), specific), "attached culture rejects neutral without mutation"); // 80
        Check(Throws<ArgumentException>(() => NumberSubstitution.SetCultureOverride(target, CultureInfo.InvariantCulture)) && ReferenceEquals(NumberSubstitution.GetCultureOverride(target), specific), "attached culture rejects invariant without mutation"); // 81
        NumberSubstitution.SetCultureOverride(target, null!);
        Check(NumberSubstitution.GetCultureOverride(target) is null && target.ReadLocalValue(NumberSubstitution.CultureOverrideProperty) is null, "attached null culture is an explicit local value"); // 82
        NumberSubstitution.SetCultureOverride(target, clone);
        Check(ReferenceEquals(NumberSubstitution.GetCultureOverride(target), clone), "attached equal culture clone retained"); // 83
        Check(NumberSubstitution.GetCultureSource(other) == NumberCultureSource.Text && NumberSubstitution.GetSubstitution(other) == NumberSubstitutionMethod.AsCulture && NumberSubstitution.GetCultureOverride(other) is null, "attached values are isolated per target"); // 84
        Check(explicitValue.CultureSource == NumberCultureSource.Override && explicitValue.Substitution == NumberSubstitutionMethod.Traditional && ReferenceEquals(explicitValue.CultureOverride, specific), "attached storage does not mutate CLR NumberSubstitution"); // 85
        target.SetValue(NumberSubstitution.CultureSourceProperty, NumberCultureSource.User);
        target.SetValue(NumberSubstitution.SubstitutionProperty, NumberSubstitutionMethod.Context);
        target.SetValue(NumberSubstitution.CultureOverrideProperty, specific);
        Check(NumberSubstitution.GetCultureSource(target) == NumberCultureSource.User && NumberSubstitution.GetSubstitution(target) == NumberSubstitutionMethod.Context && ReferenceEquals(NumberSubstitution.GetCultureOverride(target), specific), "ordinary public DP SetValue agrees with attached getters"); // 86
        Check(Throws<ArgumentException>(() => target.SetValue(NumberSubstitution.CultureOverrideProperty, neutral)) && ReferenceEquals(NumberSubstitution.GetCultureOverride(target), specific), "direct DP write uses culture validator"); // 87
        target.ClearValue(NumberSubstitution.CultureSourceProperty);
        target.ClearValue(NumberSubstitution.SubstitutionProperty);
        target.ClearValue(NumberSubstitution.CultureOverrideProperty);
        Check(NumberSubstitution.GetCultureSource(target) == NumberCultureSource.Text && NumberSubstitution.GetSubstitution(target) == NumberSubstitutionMethod.AsCulture && NumberSubstitution.GetCultureOverride(target) is null, "ClearValue restores all attached defaults"); // 88
        Check(ReferenceEquals(target.ReadLocalValue(NumberSubstitution.CultureSourceProperty), DependencyProperty.UnsetValue) && ReferenceEquals(target.ReadLocalValue(NumberSubstitution.CultureOverrideProperty), DependencyProperty.UnsetValue) && ReferenceEquals(target.ReadLocalValue(NumberSubstitution.SubstitutionProperty), DependencyProperty.UnsetValue), "ClearValue removes attached local entries"); // 89
        ProbeCulture attachedNeutral = new(true, false, 37);
        Check(Throws<ArgumentException>(() => NumberSubstitution.SetCultureOverride(target, attachedNeutral)) && attachedNeutral.NeutralCalls == 1 && attachedNeutral.EqualsCalls == 0, "attached neutral culture validation preserves short circuit"); // 90
        ProbeCulture attachedInvariant = new(false, true, 41);
        Check(Throws<ArgumentException>(() => NumberSubstitution.SetCultureOverride(target, attachedInvariant)) && attachedInvariant.NeutralCalls == 1 && attachedInvariant.EqualsCalls == 1, "attached validation dispatches invariant equality"); // 91
        ProbeCulture attachedAccepted = new(false, false, 43);
        NumberSubstitution.SetCultureOverride(target, attachedAccepted);
        Check(ReferenceEquals(NumberSubstitution.GetCultureOverride(target), attachedAccepted) && attachedAccepted.NeutralCalls >= 1 && attachedAccepted.EqualsCalls >= 1, "attached accepted custom culture survives public property engine"); // 92

        Check(Throws<ArgumentNullException>(() => _ = new AttachedPropertyBrowsableForTypeAttribute(targetType: null!), "targetType", true), "attribute constructor null guard"); // 93
        AttachedPropertyBrowsableForTypeAttribute attr = new(targetType: typeof(DependencyObject));
        Check(attr.TargetType == typeof(DependencyObject), "attribute retains public constructor target type"); // 94
        Check(ReferenceEquals(attr.TypeId, attr), "attribute TypeId returns its own instance"); // 95
        AttachedPropertyBrowsableAttribute attrBase = attr;
        Check(ReferenceEquals(attrBase.TypeId, attr) && attrBase is Attribute, "base public Attribute dispatch preserves TypeId"); // 96
        AttachedPropertyBrowsableForTypeAttribute equalAttr = new(typeof(DependencyObject));
        Check(!ReferenceEquals(attr, equalAttr) && attr.Equals(equalAttr) && equalAttr.Equals(attr), "attribute structural target equality on distinct instances"); // 97
        Check(attr.Equals(attr) && !attr.Equals(null) && !attr.Equals(new object()), "attribute equality self null and unrelated branches"); // 98
        Check(!attr!.Equals(new AttachedPropertyBrowsableForTypeAttribute(typeof(OtherDependencyObject))), "different derived target types are unequal"); // 99
        Check(attr.GetHashCode() == typeof(DependencyObject).GetHashCode() && attr.GetHashCode() == equalAttr.GetHashCode(), "attribute hash delegates to target type"); // 100
        AttachedPropertyBrowsableForTypeAttribute interfaceAttr = new(typeof(IDisposable));
        Check(interfaceAttr.TargetType == typeof(IDisposable) && ReferenceEquals(interfaceAttr.TypeId, interfaceAttr), "attribute constructor accepts interface without public browsability claim"); // 101
        AttachedPropertyBrowsableForTypeAttribute valueAttr = new(typeof(int));
        Check(valueAttr.TargetType == typeof(int) && valueAttr.GetHashCode() == typeof(int).GetHashCode(), "attribute constructor accepts unrelated value type"); // 102
        AttachedPropertyBrowsableForTypeAttribute voidAttr = new(typeof(void));
        Check(voidAttr.TargetType == typeof(void), "attribute constructor accepts void type"); // 103
        Check(attrBase.Equals(equalAttr) && attrBase.GetHashCode() == typeof(DependencyObject).GetHashCode(), "attribute equality and hash virtual dispatch through base"); // 104

        Type numberType = typeof(NumberSubstitution);
        const BindingFlags declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Check(numberType.IsPublic && numberType.IsClass && !numberType.IsSealed && !numberType.IsAbstract && numberType.BaseType == typeof(object) && numberType.GetInterfaces().Length == 0, "NumberSubstitution public class shape"); // 105
        var constructors = numberType.GetConstructors(declared);
        Check(constructors.Length == 2 && numberType.GetConstructor(Type.EmptyTypes) is not null, "exact two public NumberSubstitution constructors"); // 106
        var explicitParameters = numberType.GetConstructor([typeof(NumberCultureSource), typeof(CultureInfo), typeof(NumberSubstitutionMethod)])!.GetParameters();
        Check(explicitParameters.Select(p => p.Name).SequenceEqual(new[] { "source", "cultureOverride", "substitution" }) && explicitParameters.All(p => !p.IsOptional && !p.HasDefaultValue && p.GetCustomAttributesData().Count == 0), "exact required constructor parameters without custom attributes"); // 107
        var properties = numberType.GetProperties(declared).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
        Check(properties.Select(p => p.Name).SequenceEqual(new[] { "CultureOverride", "CultureSource", "Substitution" }) && properties.Select(p => p.PropertyType).SequenceEqual(new[] { typeof(CultureInfo), typeof(NumberCultureSource), typeof(NumberSubstitutionMethod) }) && properties.All(p => p.GetGetMethod() is { IsStatic: false, IsVirtual: false } && p.GetSetMethod() is { IsStatic: false, IsVirtual: false }), "exact mutable CLR property shape"); // 108
        var fields = numberType.GetFields(declared).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
        Check(fields.Select(f => f.Name).SequenceEqual(new[] { "CultureOverrideProperty", "CultureSourceProperty", "SubstitutionProperty" }) && fields.All(f => f.IsStatic && f.IsInitOnly && f.FieldType == typeof(DependencyProperty)), "exact three public static readonly DP fields"); // 109
        Check(numberType.GetMethods(declared).Length == 14 && numberType.GetEvents(declared).Length == 0 && numberType.GetNestedTypes(BindingFlags.Public).Length == 0, "bounded declared public method count and no added public events or nested types"); // 110
        Check(numberType.GetMethod(nameof(NumberSubstitution.Equals), [typeof(object)])!.GetBaseDefinition().DeclaringType == typeof(object) && numberType.GetMethod(nameof(NumberSubstitution.GetHashCode), Type.EmptyTypes)!.GetBaseDefinition().DeclaringType == typeof(object), "number equality and hash override Object slots"); // 111
        Check(BrowsableGetter(nameof(NumberSubstitution.GetCultureSource)), "typed browsability attribute on source getter"); // 112
        Check(BrowsableGetter(nameof(NumberSubstitution.GetCultureOverride)), "typed browsability attribute on culture getter"); // 113
        Check(BrowsableGetter(nameof(NumberSubstitution.GetSubstitution)), "typed browsability attribute on substitution getter"); // 114
        Check(ConverterIsCanonical(numberType.GetProperty(nameof(NumberSubstitution.CultureOverride))!), "typed canonical converter on CLR culture property"); // 115
        Check(ConverterIsCanonical(numberType.GetMethod(nameof(NumberSubstitution.GetCultureOverride))!), "typed canonical converter on attached culture getter in contextual reflection scope"); // 116
        Check(AttachedParameters(nameof(NumberSubstitution.GetCultureSource), false) && AttachedParameters(nameof(NumberSubstitution.SetCultureSource), true) && AttachedParameters(nameof(NumberSubstitution.GetCultureOverride), false) && AttachedParameters(nameof(NumberSubstitution.SetCultureOverride), true) && AttachedParameters(nameof(NumberSubstitution.GetSubstitution), false) && AttachedParameters(nameof(NumberSubstitution.SetSubstitution), true), "attached accessor exact target and value parameter names"); // 117
        Type baseAttribute = typeof(AttachedPropertyBrowsableAttribute);
        Check(baseAttribute.IsPublic && baseAttribute.IsAbstract && !baseAttribute.IsSealed && baseAttribute.BaseType == typeof(Attribute), "abstract browsability base public shape"); // 118
        var protectedConstructors = baseAttribute.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance);
        Check(baseAttribute.GetConstructors().Length == 0 && protectedConstructors.Length == 1 && protectedConstructors[0].IsFamily && protectedConstructors[0].GetParameters().Length == 0, "browsability base only protected parameterless constructor metadata; no construction"); // 119
        Check(baseAttribute.GetMethods(declared).Length == 0 && baseAttribute.GetProperties(declared).Length == 0 && baseAttribute.GetFields(declared).Length == 0 && baseAttribute.GetCustomAttributesData().Count == 0, "browsability base declares no public members or own attributes"); // 120
        Type attributeType = typeof(AttachedPropertyBrowsableForTypeAttribute);
        Check(attributeType.IsPublic && attributeType.IsSealed && attributeType.BaseType == baseAttribute && attributeType.GetInterfaces().Length == 0, "sealed browsability target attribute public shape"); // 121
        var attributeConstructors = attributeType.GetConstructors();
        Check(attributeConstructors.Length == 1 && attributeConstructors[0].GetParameters() is [{ Name: "targetType", ParameterType: var targetParameterType, IsOptional: false, HasDefaultValue: false }] && targetParameterType == typeof(Type), "attribute exact constructor parameter"); // 122
        var targetProperty = attributeType.GetProperty(nameof(AttachedPropertyBrowsableForTypeAttribute.TargetType))!;
        Check(targetProperty.PropertyType == typeof(Type) && targetProperty.GetGetMethod() is { IsVirtual: false, IsStatic: false } && targetProperty.GetSetMethod(true) is null, "attribute TargetType getter-only public shape"); // 123
        Check(attributeType.GetProperties(declared).Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(new[] { "TargetType", "TypeId" }) && attributeType.GetMethods(declared).Length == 4 && attributeType.GetFields(declared).Length == 0, "attribute bounded declared public surface"); // 124
        var usage = attributeType.GetCustomAttribute<AttributeUsageAttribute>(inherit: false)!;
        Check(usage.ValidOn == AttributeTargets.Method && usage.AllowMultiple && usage.Inherited, "attribute exact public AttributeUsage"); // 125
        Check(attributeType.GetProperty(nameof(Attribute.TypeId))!.GetGetMethod()!.GetBaseDefinition().DeclaringType == typeof(Attribute) && attributeType.GetMethod(nameof(object.Equals), [typeof(object)])!.GetBaseDefinition().DeclaringType == typeof(object) && attributeType.GetMethod(nameof(object.GetHashCode), Type.EmptyTypes)!.GetBaseDefinition().DeclaringType == typeof(object), "attribute TypeId overrides Attribute slot and equality/hash override Object slots"); // 126
        var nullability = new NullabilityInfoContext();
        Check(nullability.Create(numberType.GetProperty(nameof(NumberSubstitution.CultureOverride))!).ReadState == NullabilityState.Unknown && nullability.Create(explicitParameters[1]).ReadState == NullabilityState.Unknown && nullability.Create(targetProperty).ReadState == NullabilityState.Unknown, "canonical oblivious reference nullability for selected public members"); // 127
        Check(numberType.Assembly.GetName().Name == "PresentationCore" && baseAttribute.Assembly.GetName().Name == "WindowsBase" && attributeType.Assembly == baseAttribute.Assembly, "canonical public type assembly ownership"); // 128
        return checks;
    }

    private static bool Throws<T>(Action action, string? parameterName = null, bool requireParameterName = false) where T : Exception
    {
        try { action(); return false; }
        catch (Exception exception)
        {
            return exception.GetType() == typeof(T) && (!requireParameterName || exception is ArgumentException argument && argument.ParamName == parameterName);
        }
    }

    private static int ExpectedHash(int source, int substitution, int? cultureHash)
    {
        int hash = unchecked(source * 101 + substitution);
        if (cultureHash.HasValue) hash = unchecked(hash * 101 + cultureHash.Value);
        return (int)(unchecked((uint)(314159269 * hash)) % 1000000007u);
    }

    private static bool BrowsableGetter(string name)
    {
        var attributes = typeof(NumberSubstitution).GetMethod(name)!.GetCustomAttributes<AttachedPropertyBrowsableForTypeAttribute>(inherit: false).ToArray();
        return attributes.Length == 1 && attributes[0].TargetType == typeof(DependencyObject);
    }

    private static bool ConverterIsCanonical(MemberInfo member)
    {
        var attributes = member.GetCustomAttributes<TypeConverterAttribute>(inherit: false).ToArray();
        return attributes.Length == 1 && Type.GetType(attributes[0].ConverterTypeName, throwOnError: true) == typeof(CultureInfoIetfLanguageTagConverter);
    }

    private static bool AttachedParameters(string name, bool setter)
    {
        var method = typeof(NumberSubstitution).GetMethod(name)!;
        var parameters = method.GetParameters();
        return method.IsStatic && !method.IsVirtual && parameters.Length == (setter ? 2 : 1) && parameters[0].Name == "target" && parameters[0].ParameterType == typeof(DependencyObject) && (!setter || parameters[1].Name == "value") && parameters.All(p => !p.IsOptional && !p.HasDefaultValue);
    }

    private sealed class DerivedSubstitution : NumberSubstitution
    {
        internal DerivedSubstitution(NumberCultureSource source, CultureInfo cultureOverride, NumberSubstitutionMethod substitution)
            : base(source, cultureOverride, substitution) { }
    }

    private sealed class OtherDependencyObject : DependencyObject { }

    private sealed class ProbeCulture(bool neutral, bool invariantEqual, int hash) : CultureInfo("en-US")
    {
        internal int NeutralCalls { get; private set; }
        internal int EqualsCalls { get; private set; }
        internal int HashCalls { get; private set; }
        public override bool IsNeutralCulture { get { NeutralCalls++; return neutral; } }
        public override bool Equals(object? value)
        {
            EqualsCalls++;
            return value is ProbeCulture probe ? hash == probe.GetControlledHash() : invariantEqual && ReferenceEquals(value, InvariantCulture);
        }
        public override int GetHashCode() { HashCalls++; return hash; }
        private int GetControlledHash() => hash;
        internal void ResetCalls() { NeutralCalls = 0; EqualsCalls = 0; HashCalls = 0; }
    }
}

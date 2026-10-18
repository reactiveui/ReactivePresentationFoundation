// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the complete typography contract and its actual internal cache representation.</summary>
public sealed class TextRunTypographyPropertiesTests
{
    /// <summary>The number of canonical public typography properties.</summary>
    private const int PublicPropertyCount = 43;

    /// <summary>The property getters plus the protected invalidation hook.</summary>
    private const int VisibleMethodCount = 44;

    /// <summary>The number of canonical native feature tags.</summary>
    private const int CanonicalTagCount = 79;

    /// <summary>The literal fields plus the enum storage field.</summary>
    private const int EnumFieldCount = 80;

    /// <summary>The native feature size in bytes.</summary>
    private const int FeatureByteSize = 8;

    /// <summary>The byte offset of the native feature parameter.</summary>
    private const int ParameterByteOffset = 4;

    /// <summary>The two fields and two constructor parameters of a native feature.</summary>
    private const int FeatureFieldCount = 2;

    /// <summary>A sample unsigned parameter written through an array reference.</summary>
    private const uint AliasParameter = 71;

    /// <summary>A sample unsigned parameter written through the original array.</summary>
    private const uint CallerParameter = 99;

    /// <summary>The original parameter used to distinguish copied values.</summary>
    private const uint OriginalParameter = 7;

    /// <summary>The replacement parameter used to mutate an original boxed value.</summary>
    private const uint MutatedOriginalParameter = 8;

    /// <summary>The replacement parameter used to mutate a retrieved boxed copy.</summary>
    private const uint MutatedCopyParameter = 9;

    /// <summary>The independently pinned OpenType kerning identifier.</summary>
    private const int KerningTag = 0x6e72_656b;

    /// <summary>The independently pinned OpenType standard ligature identifier.</summary>
    private const int StandardLigaturesTag = 0x6167_696c;

    /// <summary>Selects all instance declarations without inherited members.</summary>
    private const BindingFlags DeclaredInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>The public typography contract under examination.</summary>
    private static readonly Type _contract = typeof(TextRunTypographyProperties);

    /// <summary>The actual internal native feature type.</summary>
    private static readonly Type _feature = _contract.Assembly.GetType("MS.Internal.Text.TextInterface.DWriteFontFeature", true)!;

    /// <summary>The actual internal native feature tag type.</summary>
    private static readonly Type _tag = _contract.Assembly.GetType("MS.Internal.Text.TextInterface.DWriteFontFeatureTag", true)!;

    /// <summary>The actual internal typed cache property.</summary>
    private static readonly PropertyInfo _cache = _contract.GetProperty("CachedFeatureSet", DeclaredInstance)!;

    /// <summary>The actual mutable native feature identifier field.</summary>
    private static readonly FieldInfo _nameTag = _feature.GetField("nameTag", DeclaredInstance)!;

    /// <summary>The actual mutable native feature parameter field.</summary>
    private static readonly FieldInfo _parameter = _feature.GetField("parameter", DeclaredInstance)!;

    /// <summary>The actual constructor accepting the native tag and unsigned parameter.</summary>
    private static readonly ConstructorInfo _featureConstructor = _feature.GetConstructor(DeclaredInstance, null, [_tag, typeof(uint)], null)!;

    /// <summary>The independently pinned names of all Boolean typography properties.</summary>
    private static readonly string[] _booleanNames =
    [
        "StandardLigatures", "ContextualLigatures", "DiscretionaryLigatures", "HistoricalLigatures",
        "ContextualAlternates", "HistoricalForms", "Kerning", "CapitalSpacing", "CaseSensitiveForms",
        "StylisticSet1", "StylisticSet2", "StylisticSet3", "StylisticSet4", "StylisticSet5",
        "StylisticSet6", "StylisticSet7", "StylisticSet8", "StylisticSet9", "StylisticSet10",
        "StylisticSet11", "StylisticSet12", "StylisticSet13", "StylisticSet14", "StylisticSet15",
        "StylisticSet16", "StylisticSet17", "StylisticSet18", "StylisticSet19", "StylisticSet20",
        "SlashedZero", "MathematicalGreek", "EastAsianExpertForms",
    ];

    /// <summary>The independently pinned names and types of the remaining typography properties.</summary>
    private static readonly (string Name, Type Type)[] _otherProperties =
    [
        ("Variants", typeof(FontVariants)), ("Capitals", typeof(FontCapitals)),
        ("Fraction", typeof(FontFraction)), ("NumeralStyle", typeof(FontNumeralStyle)),
        ("NumeralAlignment", typeof(FontNumeralAlignment)), ("EastAsianWidths", typeof(FontEastAsianWidths)),
        ("EastAsianLanguage", typeof(FontEastAsianLanguage)), ("StandardSwashes", typeof(int)),
        ("ContextualSwashes", typeof(int)), ("StylisticAlternates", typeof(int)), ("AnnotationAlternates", typeof(int)),
    ];

    /// <summary>The independent tag table transcribed from the pinned canonical header.</summary>
    private static readonly (string Name, int Value)[] _expectedTags =
    [
        ("AlternativeFractions", 0x6372_6661), ("PetiteCapitalsFromCapitals", 0x6370_3263),
        ("SmallCapitalsFromCapitals", 0x6373_3263), ("ContextualAlternates", 0x746c_6163),
        ("CaseSensitiveForms", 0x6573_6163), ("GlyphCompositionDecomposition", 0x706d_6363),
        ("ContextualLigatures", 0x6769_6c63), ("CapitalSpacing", 0x7073_7063),
        ("ContextualSwash", 0x6877_7363), ("CursivePositioning", 0x7372_7563),
        ("Default", 0x746c_6664), ("DiscretionaryLigatures", 0x6769_6c64),
        ("ExpertForms", 0x7470_7865), ("Fractions", 0x6361_7266),
        ("FullWidth", 0x6469_7766), ("HalfForms", 0x666c_6168),
        ("HalantForms", 0x6e6c_6168), ("AlternateHalfWidth", 0x746c_6168),
        ("HistoricalForms", 0x7473_6968), ("HorizontalKanaAlternates", 0x616e_6b68),
        ("HistoricalLigatures", 0x6769_6c68), ("HalfWidth", 0x6469_7768),
        ("HojoKanjiForms", 0x6f6a_6f68), ("JIS04Forms", 0x3430_706a),
        ("JIS78Forms", 0x3837_706a), ("JIS83Forms", 0x3338_706a),
        ("JIS90Forms", 0x3039_706a), ("Kerning", 0x6e72_656b),
        ("StandardLigatures", 0x6167_696c), ("LiningFigures", 0x6d75_6e6c),
        ("LocalizedForms", 0x6c63_6f6c), ("MarkPositioning", 0x6b72_616d),
        ("MathematicalGreek", 0x6b72_676d), ("MarkToMarkPositioning", 0x6b6d_6b6d),
        ("AlternateAnnotationForms", 0x746c_616e), ("NLCKanjiForms", 0x6b63_6c6e),
        ("OldStyleFigures", 0x6d75_6e6f), ("Ordinals", 0x6e64_726f),
        ("ProportionalAlternateWidth", 0x746c_6170), ("PetiteCapitals", 0x7061_6370),
        ("ProportionalFigures", 0x6d75_6e70), ("ProportionalWidths", 0x6469_7770),
        ("QuarterWidths", 0x6469_7771), ("RequiredLigatures", 0x6769_6c72),
        ("RubyNotationForms", 0x7962_7572), ("StylisticAlternates", 0x746c_6173),
        ("ScientificInferiors", 0x666e_6973), ("SmallCapitals", 0x7063_6d73),
        ("SimplifiedForms", 0x6c70_6d73), ("StylisticSet1", 0x3130_7373),
        ("StylisticSet2", 0x3230_7373), ("StylisticSet3", 0x3330_7373),
        ("StylisticSet4", 0x3430_7373), ("StylisticSet5", 0x3530_7373),
        ("StylisticSet6", 0x3630_7373), ("StylisticSet7", 0x3730_7373),
        ("StylisticSet8", 0x3830_7373), ("StylisticSet9", 0x3930_7373),
        ("StylisticSet10", 0x3031_7373), ("StylisticSet11", 0x3131_7373),
        ("StylisticSet12", 0x3231_7373), ("StylisticSet13", 0x3331_7373),
        ("StylisticSet14", 0x3431_7373), ("StylisticSet15", 0x3531_7373),
        ("StylisticSet16", 0x3631_7373), ("StylisticSet17", 0x3731_7373),
        ("StylisticSet18", 0x3831_7373), ("StylisticSet19", 0x3931_7373),
        ("StylisticSet20", 0x3032_7373), ("Subscript", 0x7362_7573),
        ("Superscript", 0x7370_7573), ("Swash", 0x6873_7773),
        ("Titling", 0x6c74_6974), ("TraditionalNameForms", 0x6d61_6e74),
        ("TabularFigures", 0x6d75_6e74), ("TraditionalForms", 0x6461_7274),
        ("ThirdWidths", 0x6469_7774), ("Unicase", 0x6369_6e75), ("SlashedZero", 0x6f72_657a),
    ];

    /// <summary>Checks the full public and protected declaration surface, including attribute-free accessors.</summary>
    [Test]
    public void PublicContractHasExactlyFortyThreeAbstractGetters()
    {
        CheckTypeAndConstructor();
        var properties = _contract.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        Require(properties.Length == PublicPropertyCount, "Public property count");
        foreach (var name in _booleanNames)
        {
            CheckProperty(name, typeof(bool));
        }

        foreach (var item in _otherProperties)
        {
            CheckProperty(item.Name, item.Type);
        }

        CheckInvalidationHook();
        CheckCacheDeclaration();
    }

    /// <summary>Calls every override through the base type and preserves arbitrary derived return values.</summary>
    [Test]
    public void AllGettersDispatchWithoutValidation()
    {
        var derived = new TypographyFixture();
        TextRunTypographyProperties value = derived;
        var booleans = new[] { false, true };
        var integers = new[] { int.MinValue, -1, 0, 1, int.MaxValue };
        CheckBooleanDispatch(derived, value, booleans);
        CheckOtherDispatch(derived, value, integers);
        var expectedReads = (_booleanNames.Length * booleans.Length) + (_otherProperties.Length * integers.Length);
        Require(derived.ReadCount == expectedReads, "Every requested getter called once");
    }

    /// <summary>Checks that exceptions from all abstract properties remain the derived exceptions.</summary>
    [Test]
    public void EveryGetterPreservesTheDerivedException()
    {
        var derived = new TypographyFixture { ThrowOnRead = true };
        foreach (var property in _contract.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            Exception? observed = null;
            try
            {
                _ = property.GetValue(derived);
            }
            catch (TargetInvocationException exception)
            {
                observed = exception.InnerException;
            }

            Require(ReferenceEquals(observed, derived.Failure), $"{property.Name} exception identity");
            Require(derived.LastRead == property.Name, $"{property.Name} dispatch before exception");
        }

        Require(derived.ReadCount == PublicPropertyCount, "All throwing dispatches");
    }

    /// <summary>Uses the real typed array to check cache identity, mutable aliasing, replacement and invalidation.</summary>
    [Test]
    public void TypedCachePreservesArrayIdentityAndClearsWithoutReadingProperties()
    {
        var derived = new TypographyFixture { ThrowOnRead = true };
        Require(derived.ReadCount == 0 && _cache.GetValue(derived) is null, "Construction avoids getters and starts with a null cache");
        derived.Invalidate();
        derived.Invalidate();
        Require(_cache.GetValue(derived) is null, "Repeated empty invalidation");
        var empty = Array.CreateInstance(_feature, 0);
        _cache.SetValue(derived, empty);
        Require(ReferenceEquals(_cache.GetValue(derived), empty), "Empty array identity");
        var populated = Array.CreateInstance(_feature, FeatureFieldCount);
        populated.SetValue(NewFeature(KerningTag, uint.MaxValue), 0);
        populated.SetValue(NewFeature(int.MinValue, 0), 1);
        _cache.SetValue(derived, populated);
        var read = (Array)_cache.GetValue(derived)!;
        Require(ReferenceEquals(read, populated), "Populated array identity");
        read.SetValue(NewFeature(StandardLigaturesTag, AliasParameter), 0);
        Require((uint)_parameter.GetValue(populated.GetValue(0))! == AliasParameter, "Returned array aliases caller array");
        populated.SetValue(NewFeature(-1, CallerParameter), 1);
        var cachedArray = (Array)_cache.GetValue(derived)!;
        Require((uint)_parameter.GetValue(cachedArray.GetValue(1))! == CallerParameter, "Caller array mutations visible through cache");
        CheckCacheInvalidation(derived, empty, populated);
    }

    /// <summary>Ensures the base class retains Object equality and hashing without evaluating typography getters.</summary>
    [Test]
    public void ObjectIdentityAndHashingDoNotReadProperties()
    {
        TextRunTypographyProperties first = new TypographyFixture { ThrowOnRead = true };
        TextRunTypographyProperties second = new TypographyFixture { ThrowOnRead = true };
        Require(first.Equals(first) && !first.Equals(second), "Object identity equality");
        Require(!EqualsWithNullableArgument(first, null), "Object equality accepts a null argument");
        var equalsMethod = _contract.GetMethod(nameof(object.Equals), [typeof(object)])!;
        Require(first.GetHashCode() == RuntimeHelpers.GetHashCode(first), "Object identity hash");
        Require(((TypographyFixture)first).ReadCount == 0 && ((TypographyFixture)second).ReadCount == 0, "Identity operations avoid getters");
        Require(equalsMethod.DeclaringType == typeof(object), "Inherited Equals");
        Require(_contract.GetMethod(nameof(object.GetHashCode))!.DeclaringType == typeof(object), "Inherited GetHashCode");
    }

    /// <summary>Verifies every canonical tag name and value, with no additions or omissions.</summary>
    [Test]
    public void InternalEnumContainsExactlyTheSeventyNineCanonicalConstants()
    {
        Require(_tag.IsNotPublic && _tag.IsEnum && _tag.GetEnumUnderlyingType() == typeof(int), "Internal Int32 enum");
        using var assemblyStream = File.OpenRead(_tag.Assembly.Location);
        using var executableReader = new PEReader(assemblyStream);
        var reader = executableReader.GetMetadataReader();
        var definition = reader.GetTypeDefinition((TypeDefinitionHandle)MetadataTokens.Handle(_tag.MetadataToken));
        Require(definition.GetMethods().Count == 0 && definition.GetFields().Count == EnumFieldCount, "Literal fields and zero executable enum methods");
        var fields = _tag.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        Require(fields.Length == CanonicalTagCount && _expectedTags.Length == CanonicalTagCount, "Canonical enum constant count");
        Require(_tag.GetFields(DeclaredInstance).Length == 1, "Only the enum value field");
        CheckTagConstants();
    }

    /// <summary>Checks the entire struct representation and invokes its actual two-argument constructor.</summary>
    [Test]
    public void InternalFeatureHasTheCanonicalLayoutAndValueSemantics()
    {
        CheckFeatureLayout();
        CheckFeatureMembers();
        CheckFeatureConstructor();
        foreach (var rawTag in new[] { 0, -1, int.MinValue, int.MaxValue, KerningTag })
        {
            foreach (var rawParameter in new[] { 0U, 1U, uint.MaxValue })
            {
                var feature = NewFeature(rawTag, rawParameter);
                Require(Equals(_nameTag.GetValue(feature), Enum.ToObject(_tag, rawTag)), "Constructor preserves raw tag");
                Require(Equals(_parameter.GetValue(feature), rawParameter), "Constructor preserves raw unsigned parameter");
            }
        }

        CheckFeatureCopies();
    }

    /// <summary>Checks the exact type flags, ancestry and implicit protected constructor.</summary>
    private static void CheckTypeAndConstructor()
    {
        Require(_contract.Attributes == (TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "Type flags");
        Require(_contract.BaseType == typeof(object) && _contract.GetInterfaces().Length == 0 && !_contract.IsGenericType, "Type ancestry");
        Require(_contract.GetCustomAttributesData().Count == 0, "Type custom attributes");
        var constructors = _contract.GetConstructors(DeclaredInstance);
        Require(constructors.Length == 1, "Constructor count");
        var constructor = constructors[0];
        const MethodAttributes Flags = MethodAttributes.Family | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName;
        Require(constructor.Attributes == Flags, "Constructor flags");
        Require(constructor.GetParameters().Length == 0 && constructor.GetCustomAttributesData().Count == 0, "Constructor signature");
    }

    /// <summary>Checks the visible method count and the protected invalidation method signature.</summary>
    private static void CheckInvalidationHook()
    {
        var visibleMethodCount = 0;
        foreach (var method in _contract.GetMethods(DeclaredInstance))
        {
            if (method.IsPublic || method.IsFamily)
            {
                visibleMethodCount++;
            }
        }

        Require(visibleMethodCount == VisibleMethodCount, "Public/protected method count");
        var changed = _contract.GetMethod("OnPropertiesChanged", DeclaredInstance)!;
        Require(changed.Attributes == (MethodAttributes.Family | MethodAttributes.HideBySig), "Invalidation hook flags");
        Require(changed.ReturnType == typeof(void) && changed.GetParameters().Length == 0, "Invalidation hook signature");
        Require(changed.GetCustomAttributesData().Count == 0 && changed.ReturnParameter.GetCustomAttributesData().Count == 0, "Invalidation hook attributes");
        Require(_contract.GetEvents(DeclaredInstance).Length == 0, "No additional events");
    }

    /// <summary>Checks the shared typed cache field and canonical internal cache accessors.</summary>
    private static void CheckCacheDeclaration()
    {
        Require(_contract.GetFields(DeclaredInstance).Length == 1, "One private cache field");
        var cacheField = _contract.GetField("_features", DeclaredInstance)!;
        Require(cacheField.IsPrivate && cacheField.FieldType == _feature.MakeArrayType(), "Typed private cache field");
        Require(_cache.PropertyType == _feature.MakeArrayType(), "Typed cache property");
        Require(_cache.GetMethod!.IsAssembly && _cache.SetMethod!.IsAssembly, "Internal cache accessors");
        Require(_cache.SetMethod!.GetParameters()[0].Name == "value", "Canonical cache setter parameter");
        Require(new NullabilityInfoContext().Create(_cache).ReadState == NullabilityState.Unknown, "Oblivious cache nullability");
    }

    /// <summary>Checks the signature and metadata of one canonical abstract property.</summary>
    /// <param name="name">The canonical property name.</param>
    /// <param name="expectedType">The independently expected property type.</param>
    private static void CheckProperty(string name, Type expectedType)
    {
        var property = _contract.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        Require(property.PropertyType == expectedType && property.SetMethod is null && property.GetIndexParameters().Length == 0, $"{name} property signature");
        Require(property.GetCustomAttributesData().Count == 0, $"{name} property attributes");
        var getter = property.GetMethod!;
        const MethodAttributes Flags = MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig |
            MethodAttributes.NewSlot | MethodAttributes.Abstract | MethodAttributes.SpecialName;
        Require(getter.Attributes == Flags, $"{name} getter flags");
        Require(getter.ReturnType == expectedType && getter.GetParameters().Length == 0 && !getter.IsGenericMethod, $"{name} getter signature");
        Require(getter.GetCustomAttributesData().Count == 0 && getter.ReturnParameter.GetCustomAttributesData().Count == 0, $"{name} accessor attributes");
        Require(getter.ReturnParameter.GetRequiredCustomModifiers().Length == 0 && getter.ReturnParameter.GetOptionalCustomModifiers().Length == 0, $"{name} return modifiers");
    }

    /// <summary>Checks Boolean getter dispatch for each requested Boolean input.</summary>
    /// <param name="derived">The instrumented derived object.</param>
    /// <param name="value">The same object through its base contract.</param>
    /// <param name="booleans">The Boolean inputs to exercise.</param>
    private static void CheckBooleanDispatch(TypographyFixture derived, TextRunTypographyProperties value, bool[] booleans)
    {
        foreach (var boolean in booleans)
        {
            derived.Boolean = boolean;
            foreach (var name in _booleanNames)
            {
                Require(Equals(_contract.GetProperty(name)!.GetValue(value), boolean), name);
                Require(derived.LastRead == name, $"Dispatched {name}");
            }
        }
    }

    /// <summary>Checks the remaining getter dispatch for each requested raw integer input.</summary>
    /// <param name="derived">The instrumented derived object.</param>
    /// <param name="value">The same object through its base contract.</param>
    /// <param name="integers">The raw integer inputs to exercise.</param>
    private static void CheckOtherDispatch(TypographyFixture derived, TextRunTypographyProperties value, int[] integers)
    {
        foreach (var raw in integers)
        {
            derived.Integer = raw;
            foreach (var item in _otherProperties)
            {
                object expected = item.Type.IsEnum ? Enum.ToObject(item.Type, raw) : raw;
                Require(Equals(_contract.GetProperty(item.Name)!.GetValue(value), expected), item.Name);
                Require(derived.LastRead == item.Name, $"Dispatched {item.Name}");
            }
        }
    }

    /// <summary>Checks instance isolation, invalidation, replacement and explicit null assignment.</summary>
    /// <param name="derived">The first instance with the populated cache.</param>
    /// <param name="empty">The empty replacement array.</param>
    /// <param name="populated">The populated array retained by both instances.</param>
    private static void CheckCacheInvalidation(TypographyFixture derived, Array empty, Array populated)
    {
        var second = new TypographyFixture { ThrowOnRead = true };
        Require(_cache.GetValue(second) is null, "The cache belongs to its instance");
        _cache.SetValue(second, populated);
        derived.Invalidate();
        Require(_cache.GetValue(derived) is null && ReferenceEquals(_cache.GetValue(second), populated), "Invalidation only clears the receiving instance");
        Require((uint)_parameter.GetValue(populated.GetValue(0))! == AliasParameter, "Invalidation preserves the former array");
        derived.Invalidate();
        _cache.SetValue(derived, empty);
        Require(ReferenceEquals(_cache.GetValue(derived), empty), "Replacement after invalidation");
        _cache.SetValue(derived, null);
        Require(_cache.GetValue(derived) is null, "Explicit null setter");
        Require(derived.ReadCount == 0 && second.ReadCount == 0, "Cache operations never evaluate abstract properties");
    }

    /// <summary>Checks every independently specified canonical enum name and raw value.</summary>
    private static void CheckTagConstants()
    {
        foreach (var expected in _expectedTags)
        {
            var field = _tag.GetField(expected.Name, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
            Require(field?.IsLiteral == true && field.FieldType == _tag, $"{expected.Name} literal");
            Require(Equals(field!.GetRawConstantValue(), expected.Value), $"{expected.Name} value");
        }
    }

    /// <summary>Checks the native struct layout using runtime reflection and actual PE metadata.</summary>
    private static void CheckFeatureLayout()
    {
        Require(_feature.IsNotPublic && _feature.IsValueType && !_feature.IsEnum, "Internal value type");
        Require(_feature.IsLayoutSequential && Marshal.SizeOf(_feature) == FeatureByteSize, "Sequential eight-byte feature");
        using var assemblyStream = File.OpenRead(_feature.Assembly.Location);
        using var executableReader = new PEReader(assemblyStream);
        var reader = executableReader.GetMetadataReader();
        var definition = reader.GetTypeDefinition((TypeDefinitionHandle)MetadataTokens.Handle(_feature.MetadataToken));
        var layout = definition.GetLayout();
        Require(layout.IsDefault && layout.Size == 0 && layout.PackingSize == 0, "Default PE metadata size and packing");
        Require(Marshal.OffsetOf(_feature, "nameTag").ToInt32() == 0, "Canonical identifier field offset");
        Require(Marshal.OffsetOf(_feature, "parameter").ToInt32() == ParameterByteOffset, "Canonical parameter field offset");
    }

    /// <summary>Checks the exact field declarations and absence of substitute representation members.</summary>
    private static void CheckFeatureMembers()
    {
        var fields = _feature.GetFields(DeclaredInstance);
        Array.Sort(fields, static (left, right) => left.MetadataToken.CompareTo(right.MetadataToken));
        Require(fields.Length == FeatureFieldCount && fields[0].Name == "nameTag" && fields[1].Name == "parameter", "Exact ordered fields");
        Require(_nameTag.FieldType == _tag && _parameter.FieldType == typeof(uint), "Exact field types");
        Require(_nameTag.IsPublic && _parameter.IsPublic && !_nameTag.IsInitOnly && !_parameter.IsInitOnly, "Mutable public fields on the internal type");
        Require(_feature.GetMethods(DeclaredInstance).Length == 0 && _feature.GetProperties(DeclaredInstance).Length == 0, "No substitute representation members");
    }

    /// <summary>Checks the canonical native feature constructor and unadorned parameter metadata.</summary>
    private static void CheckFeatureConstructor()
    {
        Require(_feature.GetConstructors(DeclaredInstance).Length == 1 && _featureConstructor.IsPublic, "One public instance constructor");
        var parameters = _featureConstructor.GetParameters();
        Require(parameters.Length == FeatureFieldCount, "Constructor parameter count");
        Require(parameters[0].Name == "dwriteNameTag" && parameters[1].Name == "dwriteParameter", "Constructor parameter names");
        Require(parameters[0].ParameterType == _tag && parameters[1].ParameterType == typeof(uint), "Constructor parameter types");
        foreach (var parameter in parameters)
        {
            Require(parameter.Attributes == ParameterAttributes.None && parameter.GetCustomAttributesData().Count == 0, "Unadorned constructor parameters");
        }
    }

    /// <summary>Checks default initialization and independent struct copies across boxing and array assignment.</summary>
    private static void CheckFeatureCopies()
    {
        var defaultValue = Activator.CreateInstance(_feature)!;
        Require(Equals(_nameTag.GetValue(defaultValue), Enum.ToObject(_tag, 0)) && Equals(_parameter.GetValue(defaultValue), 0U), "Zero-initialized value type");
        var original = NewFeature(KerningTag, OriginalParameter);
        var array = Array.CreateInstance(_feature, 1);
        array.SetValue(original, 0);
        _parameter.SetValue(original, MutatedOriginalParameter);
        Require(Equals(_parameter.GetValue(array.GetValue(0)), OriginalParameter), "Array assignment copies the struct");
        var copy = array.GetValue(0)!;
        _parameter.SetValue(copy, MutatedCopyParameter);
        Require(Equals(_parameter.GetValue(array.GetValue(0)), OriginalParameter), "Boxed retrieval copies the struct");
        array.SetValue(copy, 0);
        Require(Equals(_parameter.GetValue(array.GetValue(0)), MutatedCopyParameter), "Explicit value replacement updates the array");
    }

    /// <summary>Calls inherited equality with a nullable argument without folding a known null at the call site.</summary>
    /// <param name="instance">The typography instance whose inherited equality is exercised.</param>
    /// <param name="value">The nullable equality argument supplied by the test vector.</param>
    /// <returns>Whether the typography instance considers the supplied argument equal.</returns>
    private static bool EqualsWithNullableArgument(TextRunTypographyProperties instance, object? value) => instance.Equals(value);

    /// <summary>Constructs an actual boxed native feature with arbitrary raw values.</summary>
    /// <param name="tag">The raw signed tag bits.</param>
    /// <param name="parameter">The raw unsigned feature parameter.</param>
    /// <returns>The boxed instance returned by the actual feature constructor.</returns>
    private static object NewFeature(int tag, uint parameter) => _featureConstructor.Invoke([Enum.ToObject(_tag, tag), parameter]);

    /// <summary>Fails a test with the specific contract condition that was not satisfied.</summary>
    /// <param name="condition">Whether the contract condition holds.</param>
    /// <param name="message">The failure condition description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Supplies arbitrary typography values and records each dispatched getter.</summary>
    private sealed class TypographyFixture : TextRunTypographyProperties
    {
        /// <summary>Gets or sets the value returned by all Boolean typography getters.</summary>
        public bool Boolean { get; set; }

        /// <summary>Gets or sets the raw value returned by integer and enum typography getters.</summary>
        public int Integer { get; set; }

        /// <summary>Gets or sets whether each typography getter throws the retained exception.</summary>
        public bool ThrowOnRead { get; set; }

        /// <summary>Gets the number of typography getter invocations.</summary>
        public int ReadCount { get; private set; }

        /// <summary>Gets the name of the most recently dispatched typography getter.</summary>
        public string? LastRead { get; private set; }

        /// <summary>Gets the exception used to verify derived getter exception identity.</summary>
        public InvalidOperationException Failure { get; } = new("Derived typography getter failure.");

        /// <inheritdoc/>
        public override bool StandardLigatures => Read(Boolean);

        /// <inheritdoc/>
        public override bool ContextualLigatures => Read(Boolean);

        /// <inheritdoc/>
        public override bool DiscretionaryLigatures => Read(Boolean);

        /// <inheritdoc/>
        public override bool HistoricalLigatures => Read(Boolean);

        /// <inheritdoc/>
        public override bool ContextualAlternates => Read(Boolean);

        /// <inheritdoc/>
        public override bool HistoricalForms => Read(Boolean);

        /// <inheritdoc/>
        public override bool Kerning => Read(Boolean);

        /// <inheritdoc/>
        public override bool CapitalSpacing => Read(Boolean);

        /// <inheritdoc/>
        public override bool CaseSensitiveForms => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet1 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet2 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet3 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet4 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet5 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet6 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet7 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet8 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet9 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet10 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet11 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet12 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet13 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet14 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet15 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet16 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet17 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet18 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet19 => Read(Boolean);

        /// <inheritdoc/>
        public override bool StylisticSet20 => Read(Boolean);

        /// <inheritdoc/>
        public override bool SlashedZero => Read(Boolean);

        /// <inheritdoc/>
        public override bool MathematicalGreek => Read(Boolean);

        /// <inheritdoc/>
        public override bool EastAsianExpertForms => Read(Boolean);

        /// <inheritdoc/>
        public override FontVariants Variants => Read((FontVariants)Integer);

        /// <inheritdoc/>
        public override FontCapitals Capitals => Read((FontCapitals)Integer);

        /// <inheritdoc/>
        public override FontFraction Fraction => Read((FontFraction)Integer);

        /// <inheritdoc/>
        public override FontNumeralStyle NumeralStyle => Read((FontNumeralStyle)Integer);

        /// <inheritdoc/>
        public override FontNumeralAlignment NumeralAlignment => Read((FontNumeralAlignment)Integer);

        /// <inheritdoc/>
        public override FontEastAsianWidths EastAsianWidths => Read((FontEastAsianWidths)Integer);

        /// <inheritdoc/>
        public override FontEastAsianLanguage EastAsianLanguage => Read((FontEastAsianLanguage)Integer);

        /// <inheritdoc/>
        public override int StandardSwashes => Read(Integer);

        /// <inheritdoc/>
        public override int ContextualSwashes => Read(Integer);

        /// <inheritdoc/>
        public override int StylisticAlternates => Read(Integer);

        /// <inheritdoc/>
        public override int AnnotationAlternates => Read(Integer);

        /// <summary>Invokes the actual protected typography cache invalidation hook.</summary>
        public void Invalidate() => OnPropertiesChanged();

        /// <summary>Records a getter invocation and returns its value or throws the retained exception.</summary>
        /// <typeparam name="T">The exact return type of the dispatched getter.</typeparam>
        /// <param name="value">The configured derived value.</param>
        /// <param name="name">The compiler-supplied name of the dispatched getter.</param>
        /// <returns>The configured derived value when throwing is disabled.</returns>
        private T Read<T>(T value, [CallerMemberName] string? name = null)
        {
            ReadCount++;
            LastRead = name;
            if (ThrowOnRead)
            {
                throw Failure;
            }

            return value;
        }
    }
}

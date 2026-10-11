// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical value-source contract independently of property-store integration.</summary>
public sealed class ValueSourceTests
{
    /// <summary>The number of independent flag combinations.</summary>
    private const int FlagCombinations = 16;

    /// <summary>The number of defined base source values.</summary>
    private const int DefinedSources = 12;

    /// <summary>The expression flag in fixture input.</summary>
    private const int ExpressionFlag = 1;

    /// <summary>The animation flag in fixture input.</summary>
    private const int AnimatedFlag = 2;

    /// <summary>The coercion flag in fixture input.</summary>
    private const int CoercedFlag = 4;

    /// <summary>The current-value flag in fixture input.</summary>
    private const int CurrentFlag = 8;

    /// <summary>The equality-participating flag mask.</summary>
    private const int EqualityFlags = ExpressionFlag | AnimatedFlag | CoercedFlag;

    /// <summary>The actual WindowsBase implementation enum, used only by this fixture.</summary>
    private static readonly Type _internalSource = typeof(DependencyObject).Assembly.GetType("System.Windows.BaseValueSourceInternal", true)!;

    /// <summary>The genuine internal constructor, used without adding any product construction API.</summary>
    private static readonly ConstructorInfo _constructor = typeof(ValueSource).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic,
        null,
        [_internalSource, typeof(bool), typeof(bool), typeof(bool), typeof(bool)],
        null)!;

    /// <summary>Default construction produces an unknown source with no modifiers.</summary>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1129", Justification = "This probe compares parameterless construction with default initialization.")]
    public void DefaultConstructionHasUnknownSourceAndNoModifiers()
    {
        var value = default(ValueSource);
        var constructed = new ValueSource();
        Require(value.BaseValueSource == BaseValueSource.Unknown, "Default base source must be unknown.");
        Require(!value.IsExpression && !value.IsAnimated && !value.IsCoerced && !value.IsCurrent, "Default modifiers must be false.");
        CheckPair(value, constructed, true);
        Require(value.GetHashCode() == 0, "Default hash must be zero.");
    }

    /// <summary>Every defined source retains every combination of expression, animation, coercion, and current state.</summary>
    [Test]
    public void InternalConstructorRetainsAllSourceAndFlagCombinations()
    {
        for (short source = 0; source < DefinedSources; source++)
        {
            for (var flags = 0; flags < FlagCombinations; flags++)
            {
                var value = Create(source, flags);
                Require((int)value.BaseValueSource == source, "Constructor must retain source.");
                Require(value.IsExpression == ((flags & ExpressionFlag) != 0), "Constructor must retain expression state.");
                Require(value.IsAnimated == ((flags & AnimatedFlag) != 0), "Constructor must retain animation state.");
                Require(value.IsCoerced == ((flags & CoercedFlag) != 0), "Constructor must retain coercion state.");
                Require(value.IsCurrent == ((flags & CurrentFlag) != 0), "Constructor must retain current-value state.");
            }
        }
    }

    /// <summary>The canonical internal enum cast preserves undefined signed values without validation.</summary>
    [Test]
    public void UndefinedInternalSourcesPreserveSignedEnumCast()
    {
        foreach (var source in (short[])[short.MinValue, -1, DefinedSources, short.MaxValue])
        {
            var value = Create(source, FlagCombinations - 1);
            Require((int)value.BaseValueSource == source, "Internal enum conversion must sign-extend short values.");
            Require(value.GetHashCode() == source, "Hash must preserve the public enum representation.");
            Require(value.IsExpression && value.IsAnimated && value.IsCoerced && value.IsCurrent, "Undefined sources must not change modifiers.");
        }
    }

    /// <summary>Equality compares each base-source and modifier component while excluding current-value state.</summary>
    [Test]
    public void EqualityMatrixExcludesCurrentAndIncludesAllOtherComponents()
    {
        for (short source = 0; source < DefinedSources; source++)
        {
            var differentSource = (short)((source + 1) % DefinedSources);
            for (var leftFlags = 0; leftFlags < FlagCombinations; leftFlags++)
            {
                var left = Create(source, leftFlags);
                for (var rightFlags = 0; rightFlags < FlagCombinations; rightFlags++)
                {
                    var right = Create(source, rightFlags);
                    var expected = (leftFlags & EqualityFlags) == (rightFlags & EqualityFlags);
                    CheckPair(left, right, expected);
                    CheckPair(right, left, expected);
                    CheckPair(left, Create(differentSource, rightFlags), false);
                }
            }
        }
    }

    /// <summary>Null and unrelated boxed objects compare unequal without throwing.</summary>
    [Test]
    public void ObjectEqualityRejectsNullAndUnrelatedTypes()
    {
        var value = Create((short)BaseValueSource.Local, FlagCombinations - 1);
        Require(!value.Equals(null), "Null must compare unequal.");
        Require(!value.Equals(new()), "An unrelated reference must compare unequal.");
        Require(!value.Equals(BaseValueSource.Local), "The base enum alone must compare unequal.");
        Require(!value.Equals(0), "An unrelated boxed value must compare unequal.");
        Require(value.Equals((object)value), "Boxed copies must compare equal.");
    }

    /// <summary>Hashing depends exclusively on the base source for every modifier combination.</summary>
    [Test]
    public void HashUsesOnlyTheBaseSource()
    {
        for (short source = 0; source < DefinedSources; source++)
        {
            for (var flags = 0; flags < FlagCombinations; flags++)
            {
                Require(Create(source, flags).GetHashCode() == source, "Modifiers must not participate in hashing.");
            }
        }
    }

    /// <summary>Copied values retain flags and hash collections treat current-state differences as one key.</summary>
    [Test]
    public void CopiesAndHashCollectionsUseCanonicalValueSemantics()
    {
        var original = Create((short)BaseValueSource.Style, EqualityFlags);
        var copy = original;
        var current = Create((short)BaseValueSource.Style, FlagCombinations - 1);
        original = default;
        Require(copy.BaseValueSource == BaseValueSource.Style && copy.IsExpression && copy.IsAnimated && copy.IsCoerced, "Copy must retain its independent state.");
        Require(!copy.IsCurrent && current.IsCurrent, "Current states must remain independently observable.");
        Require(original.BaseValueSource == BaseValueSource.Unknown, "Reassignment must change only the reassigned value.");
        var keys = new HashSet<ValueSource> { copy, current };
        Require(keys.Count == 1, "Current-value state must not distinguish hash keys.");
        Require(keys.Add(Create((short)BaseValueSource.Style, ExpressionFlag)), "A different compared modifier must create a key.");
    }

    /// <summary>The public and internal shapes preserve canonical construction, names, nullability, and readonly metadata.</summary>
    [Test]
    public void ReflectionShapePreservesTheCanonicalContract()
    {
        var type = typeof(ValueSource);
        const BindingFlags DeclaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Require(type.IsValueType && type.IsPublic && type.GetInterfaces().Length == 0, "ValueSource must be a public struct without interfaces.");
        Require(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length == 0, "ValueSource must not gain public constructors.");
        Require(type.GetProperties(DeclaredPublic).Length == 5 && type.GetMethods(DeclaredPublic).Length == 9, "ValueSource must retain its fourteen public property and method rows.");
        Require(!HasReadonlyAttribute(type.GetCustomAttributesData()), "ValueSource must not be readonly.");
        CheckProperties(type);

        var equals = type.GetMethod(nameof(ValueSource.Equals), [typeof(object)])!;
        var parameter = equals.GetParameters()[0];
        Require(parameter.Name == "o", "Canonical Equals parameter name changed.");
        Require(new NullabilityInfoContext().Create(parameter).ReadState == NullabilityState.Unknown, "Equals parameter must remain nullable-oblivious.");
        Require(_constructor.IsAssembly, "Construction must remain internal.");
        string[] constructorNames = ["source", "isExpression", "isAnimated", "isCoerced", "isCurrent"];
        var parameters = _constructor.GetParameters();
        for (var index = 0; index < constructorNames.Length; index++)
        {
            Require(parameters[index].Name == constructorNames[index], "Internal constructor parameter name changed.");
        }

        Require(
            _internalSource.IsNotPublic && _internalSource.IsEnum && Enum.GetUnderlyingType(_internalSource) == typeof(short),
            "Internal source must remain an internal Int16 enum in WindowsBase.");
        string[] internalNames =
        [
            "Unknown", "Default", "Inherited", "ThemeStyle", "ThemeStyleTrigger", "Style", "TemplateTrigger", "StyleTrigger",
            "ImplicitReference", "ParentTemplate", "ParentTemplateTrigger", "Local",
        ];
        Require(Enum.GetNames(_internalSource).SequenceEqual(internalNames), "Canonical internal enum members changed.");
        for (short source = 0; source < DefinedSources; source++)
        {
            Require(Convert.ToInt16(Enum.Parse(_internalSource, internalNames[source]), System.Globalization.CultureInfo.InvariantCulture) == source, "Internal enum constant changed.");
        }

        CheckOperatorParameters(type.GetMethod("op_Equality", DeclaredPublic)!);
        CheckOperatorParameters(type.GetMethod("op_Inequality", DeclaredPublic)!);
    }

    /// <summary>Creates fixture state through the real internal constructor without a product factory.</summary>
    /// <param name="source">The internal source representation.</param>
    /// <param name="flags">The independently specified fixture flags.</param>
    /// <returns>The constructed value source.</returns>
    private static ValueSource Create(short source, int flags) => (ValueSource)_constructor.Invoke(
        [Enum.ToObject(_internalSource, source), (flags & ExpressionFlag) != 0, (flags & AnimatedFlag) != 0, (flags & CoercedFlag) != 0, (flags & CurrentFlag) != 0]);

    /// <summary>Checks the three public equality surfaces for an ordered pair.</summary>
    /// <param name="first">The first operand.</param>
    /// <param name="second">The second operand.</param>
    /// <param name="expected">The independently expected equality.</param>
    private static void CheckPair(ValueSource first, ValueSource second, bool expected)
    {
        Require(first.Equals((object)second) == expected, "Object equality differs.");
        Require((first == second) == expected, "Equality operator differs.");
        Require((first != second) != expected, "Inequality operator differs.");
    }

    /// <summary>Checks the canonical property types, accessors, and readonly metadata.</summary>
    /// <param name="type">The value-source type.</param>
    private static void CheckProperties(Type type)
    {
        foreach (var name in (string[])["BaseValueSource", "IsExpression", "IsAnimated", "IsCoerced", "IsCurrent"])
        {
            var property = type.GetProperty(name)!;
            Require(property.PropertyType == (name == "BaseValueSource" ? typeof(BaseValueSource) : typeof(bool)), "Property type changed.");
            Require(property.SetMethod is null && property.GetMethod!.IsPublic, "Properties must remain public get-only members.");
            Require(!HasReadonlyAttribute(property.GetMethod!.GetCustomAttributesData()), "Getter must not gain readonly metadata.");
        }
    }

    /// <summary>Checks canonical operand parameter names.</summary>
    /// <param name="method">The operator method.</param>
    private static void CheckOperatorParameters(MethodInfo method)
    {
        var parameters = method.GetParameters();
        Require(parameters.Length == 2 && parameters[0].Name == "vs1" && parameters[1].Name == "vs2", "Canonical operator parameter names changed.");
    }

    /// <summary>Detects readonly metadata without requiring a particular framework attribute instance.</summary>
    /// <param name="attributes">The metadata attributes.</param>
    /// <returns>Whether a readonly attribute is present.</returns>
    private static bool HasReadonlyAttribute(IList<CustomAttributeData> attributes)
    {
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Requires an independently specified observable result.</summary>
    /// <param name="condition">The condition to require.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}

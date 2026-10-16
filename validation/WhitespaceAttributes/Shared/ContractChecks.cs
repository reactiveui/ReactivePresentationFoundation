// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;

namespace WhitespaceAttributesValidation;

/// <summary>Exercises language and whitespace metadata through public APIs.</summary>
internal static class ContractChecks
{
    /// <summary>Checks preservation without interpreting language property names.</summary>
    public static void Names()
    {
        const int LongNameLength = 4096;
        foreach (var value in new string?[] { null, string.Empty, " ", "\t\r\n", "Language", "a.b", "\0", "😀", new string('x', LongNameLength) })
        {
            var attribute = new XmlLangPropertyAttribute(value);
            Require(ReferenceEquals(attribute.Name, value), "Name must preserve the exact constructor input.");
            Require(ReferenceEquals(attribute.Name, attribute.Name), "Repeated Name reads must be stable.");
            Require(attribute.Equals(new XmlLangPropertyAttribute(value)), "Equal language property names must compare equal.");
            Require(attribute.Match(new XmlLangPropertyAttribute(value)), "Matching attributes must compare equal.");
            Require(attribute.TypeId.Equals(typeof(XmlLangPropertyAttribute)), "Language metadata must use the inherited TypeId.");
            Require(!attribute.IsDefaultAttribute(), "Language metadata is not a default attribute.");
        }

        Require(!new XmlLangPropertyAttribute("A").Equals(new XmlLangPropertyAttribute("B")), "Different language names must differ.");
        Require(!new XmlLangPropertyAttribute(null).Equals(new XmlLangPropertyAttribute(string.Empty)), "Null and empty language names must differ.");
    }

    /// <summary>Checks the ordinary CLR behavior of the two marker attributes.</summary>
    public static void Markers()
    {
        Attribute[] markers = [new TrimSurroundingWhitespaceAttribute(), new WhitespaceSignificantCollectionAttribute()];
        foreach (var marker in markers)
        {
            var second = (Attribute)Activator.CreateInstance(marker.GetType())!;
            Require(marker.Equals(second) && marker.Match(second), "Separate instances of a marker must compare equal.");
            Require(marker.GetHashCode() == second.GetHashCode(), "Equal markers must have equal hash codes.");
            Require(!marker.Equals(null) && !marker.Equals(new object()), "Markers must differ from null and unrelated objects.");
            Require(marker!.TypeId.Equals(marker.GetType()), "Markers must use the inherited TypeId.");
            Require(!marker.IsDefaultAttribute(), "Markers are not default attributes.");
        }

        Require(!markers[0].Equals(markers[1]), "The two marker types must remain distinct.");
    }

    /// <summary>Checks inheritance, direct lookup, and replacement on real declarations.</summary>
    public static void Inheritance()
    {
        Require(typeof(Child).GetCustomAttribute<XmlLangPropertyAttribute>(true)!.Name == "Language", "Language metadata must inherit.");
        Require(typeof(Replacement).GetCustomAttribute<XmlLangPropertyAttribute>(true)!.Name == "OtherLanguage", "Derived language metadata must replace the base declaration.");
        Require(typeof(Child).GetCustomAttribute<TrimSurroundingWhitespaceAttribute>(true) is not null, "Trimming metadata must inherit.");
        Require(typeof(Child).GetCustomAttribute<WhitespaceSignificantCollectionAttribute>(true) is not null, "Collection whitespace metadata must inherit.");
        Require(typeof(Child).GetCustomAttribute<XmlLangPropertyAttribute>(false) is null, "Direct lookup must not include inherited language metadata.");
        Require(typeof(Child).GetCustomAttribute<TrimSurroundingWhitespaceAttribute>(false) is null, "Direct lookup must not include inherited trimming metadata.");
        Require(typeof(Child).GetCustomAttribute<WhitespaceSignificantCollectionAttribute>(false) is null, "Direct lookup must not include inherited collection metadata.");
        foreach (var type in new[] { typeof(XmlLangPropertyAttribute), typeof(TrimSurroundingWhitespaceAttribute), typeof(WhitespaceSignificantCollectionAttribute) })
        {
            var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
            Require(type.IsSealed && type.BaseType == typeof(Attribute), "Each metadata attribute must be sealed and derive from Attribute.");
            Require(usage.ValidOn == AttributeTargets.Class && !usage.AllowMultiple && usage.Inherited, "Each attribute must apply once to classes and inherit.");
        }
    }

    private static void Require(bool value, string message)
    {
        if (!value)
        {
            throw new InvalidOperationException(message);
        }
    }

    [XmlLangProperty("Language")]
    [TrimSurroundingWhitespace]
    [WhitespaceSignificantCollection]
    private class Parent;

    private sealed class Child : Parent;

    [XmlLangProperty("OtherLanguage")]
    private sealed class Replacement : Parent;
}

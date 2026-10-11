// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using MS.Internal;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the type and subtype comparison, and the strong and weak comparers, of the internal content type.</summary>
public sealed class ContentTypeInternalParityComparisonTests
{
    /// <summary>A plain type and subtype.</summary>
    private const string XmlType = "text/xml";

    /// <summary>The same type and subtype in upper case.</summary>
    private const string UpperXmlType = "TEXT/XML";

    /// <summary>A different subtype of the same type.</summary>
    private const string HtmlType = "text/html";

    /// <summary>A type and subtype with a charset parameter.</summary>
    private const string XmlWithCharset = "text/xml; charset=utf-8";

    /// <summary>A type and subtype with a parameter named a.</summary>
    private const string XmlWithParameter = "text/xml; a=b";

    /// <summary>The type and subtype compare equal ignoring ASCII case.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeAndSubTypeComparisonIgnoresAsciiCase()
    {
        var lower = new ContentType(XmlType);
        var upper = new ContentType(UpperXmlType);

        await Assert.That(lower.AreTypeAndSubTypeEqual(upper)).IsTrue();
        await Assert.That(upper.AreTypeAndSubTypeEqual(lower)).IsTrue();
        await Assert.That(lower.AreTypeAndSubTypeEqual(upper, true)).IsTrue();
    }

    /// <summary>Different types or subtypes are never equal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DifferentTypeOrSubTypeIsNotEqual()
    {
        var xml = new ContentType(XmlType);

        await Assert.That(xml.AreTypeAndSubTypeEqual(new(HtmlType))).IsFalse();
        await Assert.That(xml.AreTypeAndSubTypeEqual(new("image/xml"))).IsFalse();
        await Assert.That(xml.AreTypeAndSubTypeEqual(new(HtmlType), true)).IsFalse();
    }

    /// <summary>The strict comparison rejects a content type that has parameters on either side.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrictComparisonRejectsParametersOnEitherSide()
    {
        var plain = new ContentType(XmlType);
        var withParameter = new ContentType(XmlWithCharset);

        await Assert.That(withParameter.AreTypeAndSubTypeEqual(plain)).IsFalse();
        await Assert.That(plain.AreTypeAndSubTypeEqual(withParameter)).IsFalse();
        await Assert.That(withParameter.AreTypeAndSubTypeEqual(new(XmlWithCharset))).IsFalse();
    }

    /// <summary>The weak comparison ignores parameters on either side.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WeakComparisonIgnoresParametersOnEitherSide()
    {
        var plain = new ContentType(XmlType);
        var withParameter = new ContentType(XmlWithCharset);

        await Assert.That(withParameter.AreTypeAndSubTypeEqual(plain, true)).IsTrue();
        await Assert.That(plain.AreTypeAndSubTypeEqual(withParameter, true)).IsTrue();
    }

    /// <summary>A null content type is never equal, with either overload.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullContentTypeIsNeverEqual()
    {
        var xml = new ContentType(XmlType);

        await Assert.That(xml.AreTypeAndSubTypeEqual(null)).IsFalse();
        await Assert.That(xml.AreTypeAndSubTypeEqual(null, true)).IsFalse();
    }

    /// <summary>Two empty content types are equal, and an empty one is not equal to a non-empty one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyContentTypesCompareByTypeAndSubType()
    {
        var empty = new ContentType(string.Empty);

        await Assert.That(empty.AreTypeAndSubTypeEqual(ContentType.Empty)).IsTrue();
        await Assert.That(empty.AreTypeAndSubTypeEqual(new(XmlType))).IsFalse();
    }

    /// <summary>The strong comparer compares type and subtype ignoring case, and rejects content types with parameters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrongComparerComparesTypeAndSubTypeWithoutParameters()
    {
        var comparer = new ContentType.StrongComparer();

        await Assert.That(comparer.Equals(new(XmlType), new("Text/Xml"))).IsTrue();
        await Assert.That(comparer.Equals(new(XmlType), new(HtmlType))).IsFalse();
        await Assert.That(comparer.Equals(new(XmlWithParameter), new(XmlWithParameter))).IsFalse();
        await Assert.That(comparer.Equals(new(XmlWithParameter), new(XmlType))).IsFalse();
    }

    /// <summary>The strong comparer treats two null content types as equal, and a null and a non-null one as different.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrongComparerHandlesNullContentTypes()
    {
        var comparer = new ContentType.StrongComparer();
        var xml = new ContentType(XmlType);

        await Assert.That(comparer.Equals(null, null)).IsTrue();
        await Assert.That(comparer.Equals(xml, null)).IsFalse();
        await Assert.That(comparer.Equals(null, xml)).IsFalse();
    }

    /// <summary>The strong comparer hash code is the same for content types that compare equal ignoring case.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrongComparerHashCodeIgnoresAsciiCase()
    {
        var comparer = new ContentType.StrongComparer();

        await Assert.That(comparer.GetHashCode(new(XmlType))).IsEqualTo(comparer.GetHashCode(new(UpperXmlType)));
    }

    /// <summary>The weak comparer ignores parameters, and its equality matches the weak type and subtype comparison.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WeakComparerIgnoresParameters()
    {
        var comparer = new ContentType.WeakComparer();

        await Assert.That(comparer.Equals(new(XmlWithParameter), new(XmlType))).IsTrue();
        await Assert.That(comparer.Equals(new("Text/XML"), new(XmlWithParameter))).IsTrue();
        await Assert.That(comparer.Equals(new(XmlType), new(HtmlType))).IsFalse();
        await Assert.That(comparer.Equals(null, null)).IsTrue();
        await Assert.That(comparer.Equals(new(XmlType), null)).IsFalse();
    }

    /// <summary>The weak comparer hash code ignores parameters and case.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WeakComparerHashCodeIgnoresParametersAndCase()
    {
        var comparer = new ContentType.WeakComparer();

        await Assert.That(comparer.GetHashCode(new(XmlWithParameter)))
            .IsEqualTo(comparer.GetHashCode(new(UpperXmlType)));
    }
}

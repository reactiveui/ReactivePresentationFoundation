// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks XPS part metadata and attribute URI extraction against WPF.</summary>
public sealed class XpsPartPolicyTests
{
    /// <summary>Fixed payload namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>Document structure namespace.</summary>
    private const string StructureNamespace = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    /// <summary>Fixed page media type.</summary>
    private const string Page = "application/vnd.ms-package.xps-fixedpage+xml";

    /// <summary>Fixed document media type.</summary>
    private const string Document = "application/vnd.ms-package.xps-fixeddocument+xml";

    /// <summary>Fixed document sequence media type.</summary>
    private const string Sequence = "application/vnd.ms-package.xps-fixeddocumentsequence+xml";

    /// <summary>Resource dictionary media type.</summary>
    private const string Dictionary = "application/vnd.ms-package.xps-resourcedictionary+xml";

    /// <summary>Document structure media type.</summary>
    private const string Structure = "application/vnd.ms-package.xps-documentstructure+xml";

    /// <summary>Story fragments media type.</summary>
    private const string Story = "application/vnd.ms-package.xps-storyfragments+xml";

    /// <summary>Reflection flags for instance members.</summary>
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Reflection flags for static members.</summary>
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

    /// <summary>Each part selects the expected namespace and resource policies.</summary>
    /// <param name="contentType">Part media type.</param>
    /// <param name="rootNamespace">Expected root namespace.</param>
    /// <param name="uris">Whether URI attributes are present.</param>
    /// <param name="resources">Whether required resources are present.</param>
    /// <param name="multiple">Whether duplicate references are allowed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Page, FixedNamespace, true, true, true)]
    [Arguments(Document, FixedNamespace, true, false, false)]
    [Arguments(Sequence, FixedNamespace, true, false, false)]
    [Arguments(Dictionary, FixedNamespace, true, false, true)]
    [Arguments(Structure, StructureNamespace, false, false, true)]
    [Arguments(Story, StructureNamespace, false, false, true)]
    [Arguments("APPLICATION/VND.MS-PACKAGE.XPS-FIXEDPAGE+XML", FixedNamespace, true, true, true)]
    public async Task PartMetadataMatchesWpf(string contentType, string rootNamespace, bool uris, bool resources, bool multiple)
    {
        object policy = Create(contentType);
        await Assert.That(GetRootNamespace(policy)).IsEqualTo(rootNamespace);
        await Assert.That(GetFlag(policy, contentType, "HasUriAttributes")).IsEqualTo(uris);
        await Assert.That(GetFlag(policy, contentType, "HasRequiredResources")).IsEqualTo(resources);
        await Assert.That(GetFlag(policy, contentType, "AllowsMultipleReferences")).IsEqualTo(multiple);
        await Assert.That(IsValidNamespace(policy, rootNamespace)).IsTrue();
        await Assert.That(IsValidNamespace(policy, $"{rootNamespace}/")).IsFalse();
        await Assert.That(IsValidNamespace(policy, rootNamespace.ToUpperInvariant())).IsFalse();
        await Assert.That(IsValidNamespace(policy, string.Empty)).IsFalse();
    }

    /// <summary>URI-bearing attributes and XPS color expressions preserve WPF's extracted values.</summary>
    /// <param name="contentType">Part media type.</param>
    /// <param name="name">Attribute name.</param>
    /// <param name="value">Attribute value.</param>
    /// <param name="expected">Expected URI sequence, or null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Page, "Source", "page.fpage", new[] { "page.fpage" })]
    [Arguments(Page, "FontUri", "font.odttf", new[] { "font.odttf" })]
    [Arguments(Page, "ImageSource", "image.png", new[] { "image.png" })]
    [Arguments(Page, "ImageSource", "{ColorConvertedBitmap image.png profile.icc}", new[] { "image.png", "profile.icc", "" })]
    [Arguments(Dictionary, "ImageSource", "{ColorConvertedBitmap image.png profile.icc}", new[] { "image.png", "profile.icc", "" })]
    [Arguments(Page, "Color", "ContextColor profile.icc 1,2,3", new[] { "profile.icc" })]
    [Arguments(Page, "Fill", "ContextColor profile.icc 1,2,3", new[] { "profile.icc" })]
    [Arguments(Page, "Stroke", "ContextColor profile.icc 1,2,3", new[] { "profile.icc" })]
    [Arguments(Page, "Color", "#123456", null)]
    [Arguments(Page, "source", "page.fpage", null)]
    [Arguments(Page, "Other", "ContextColor profile.icc 1,2,3", null)]
    [Arguments(Structure, "Source", "page.fpage", null)]
    public async Task ExtractUriFromAttributeMatchesWpf(string contentType, string name, string value, string[]? expected)
    {
        string[]? actual = Extract(Create(contentType), name, value);
        if (expected is null)
        {
            await Assert.That(actual).IsNull();
        }
        else
        {
            await Assert.That(actual).IsNotNull();
            await Assert.That(actual!.SequenceEqual(expected)).IsTrue();
        }
    }

    /// <summary>A dictionary cannot reference another dictionary using Source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionarySourceThrowsFileFormatException()
    {
        Exception? failure = null;
        try
        {
            _ = Extract(Create(Dictionary), "Source", "other.xaml");
        }
        catch (TargetInvocationException exception)
        {
            failure = exception.InnerException;
        }

        await Assert.That(failure).IsTypeOf<FileFormatException>();
        await Assert.That(failure?.Message).IsEqualTo("Stream content type is not a supported XPS content type.");
    }

    /// <summary>Creates the relevant policy.</summary>
    /// <param name="contentType">Part media type.</param>
    /// <returns>The policy object.</returns>
    private static object Create(string contentType)
    {
#if WPF_REFERENCE
        Type loader = typeof(XamlReader).Assembly.GetType("System.Windows.Documents.XpsValidatingLoader", true)!;
        string field = "xpsS0FixedPageSchema";
        if (contentType.Equals(Dictionary, StringComparison.OrdinalIgnoreCase))
        {
            field = "xpsS0ResourceDictionarySchema";
        }
        else if (contentType.Equals(Structure, StringComparison.OrdinalIgnoreCase) || contentType.Equals(Story, StringComparison.OrdinalIgnoreCase))
        {
            field = "xpsDocStructSchema";
        }

        return loader.GetField(field, Static)!.GetValue(null)!;
#else
        Type policy = typeof(XamlReader).Assembly.GetType("System.Windows.Documents.XpsPartPolicy", true)!;
        return policy.GetMethod(nameof(Create), Static)!.Invoke(null, [contentType])!;
#endif
    }

    /// <summary>Gets the policy namespace.</summary>
    /// <param name="policy">Policy object.</param>
    /// <returns>Root namespace.</returns>
    private static string GetRootNamespace(object policy) =>
#if WPF_REFERENCE
        (string)policy.GetType().GetProperty("RootNamespaceUri", Instance)!.GetValue(policy)!;
#else
        (string)policy.GetType().GetProperty("RootNamespace", Instance)!.GetValue(policy)!;
#endif

    /// <summary>Gets a policy flag for the selected part.</summary>
    /// <param name="policy">Policy object.</param>
    /// <param name="contentType">Part media type.</param>
    /// <param name="name">Flag name.</param>
    /// <returns>The flag value.</returns>
    private static bool GetFlag(object policy, string contentType, string name)
    {
#if WPF_REFERENCE
        string methodName = name == "AllowsMultipleReferences" ? "AllowsMultipleReferencesToSameUri" : name;
        MethodInfo method = policy.GetType().GetMethod(methodName, Instance)!;
        Type contentTypeClass = method.GetParameters()[0].ParameterType;
        object parsed = contentTypeClass.GetConstructor(Instance, null, [typeof(string)], null)!.Invoke([contentType]);
        return (bool)method.Invoke(policy, [parsed])!;
#else
        _ = contentType;
        return (bool)policy.GetType().GetProperty(name, Instance)!.GetValue(policy)!;
#endif
    }

    /// <summary>Checks a candidate namespace.</summary>
    /// <param name="policy">Policy object.</param>
    /// <param name="value">Candidate namespace.</param>
    /// <returns>Whether it is accepted.</returns>
    private static bool IsValidNamespace(object policy, string value) =>
#if WPF_REFERENCE
        (bool)policy.GetType().GetMethod("IsValidRootNamespaceUri", Instance)!.Invoke(policy, [value])!;
#else
        (bool)policy.GetType().GetMethod("IsValidRootNamespace", Instance)!.Invoke(policy, [value])!;
#endif

    /// <summary>Extracts the URI values from an attribute.</summary>
    /// <param name="policy">Policy object.</param>
    /// <param name="name">Attribute name.</param>
    /// <param name="value">Attribute value.</param>
    /// <returns>The extracted values, if any.</returns>
    private static string[]? Extract(object policy, string name, string value) =>
#if WPF_REFERENCE
        (string[]?)policy.GetType().GetMethod("ExtractUriFromAttr", Instance)!.Invoke(policy, [name, value]);
#else
        (string[]?)policy.GetType().GetMethod("ExtractUriFromAttribute", Instance)!.Invoke(policy, [name, value]);
#endif
}

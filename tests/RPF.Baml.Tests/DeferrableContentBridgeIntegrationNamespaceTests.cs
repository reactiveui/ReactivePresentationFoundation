// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks source-derived BAML namespace qualification for compiled keys.</summary>
/// <remarks>The SDK-backed key tests cover the reader path; these controls isolate namespace clauses.</remarks>
public sealed class DeferrableContentBridgeIntegrationNamespaceTests
{
    /// <summary>Preserves explicit and non-CLR namespaces while qualifying local CLR namespaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalAndExplicitNamespacesRetainNativeQualificationAsync()
    {
        await using var stream = new MemoryStream();
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = CreateDocument(binary);
        var normalize = GetNormalizer(document);
        var identity = typeof(DictionaryRoot).Assembly.FullName;
        const string local = "clr-namespace:KeyA";
        const string empty = "clr-namespace:KeyA;assembly=";
        const string whitespace = "clr-namespace:KeyA;assembly=   ";
        const string explicitAssembly = "clr-namespace:KeyA;assembly=Another.Assembly";
        const string nonClr = "urn:unsupportedKey";
        await Assert.That(normalize.Invoke(document, [local])).IsEqualTo($"{local};assembly={identity}");
        await Assert.That(normalize.Invoke(document, [empty])).IsEqualTo(empty + identity);
        await Assert.That(normalize.Invoke(document, [whitespace])).IsEqualTo($"{whitespace}{identity}");
        await Assert.That(normalize.Invoke(document, [explicitAssembly])).IsEqualTo(explicitAssembly);
        await Assert.That(normalize.Invoke(document, [nonClr])).IsEqualTo(nonClr);
    }

    /// <summary>Rejects malformed CLR assembly clauses with the source-derived diagnostics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedAssemblyClausesAreRejectedAsync()
    {
        await using var stream = new MemoryStream();
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = CreateDocument(binary);
        var normalize = GetNormalizer(document);
        const string missingEquals = "clr-namespace:KeyA;assembly";
        const string wrongKeyword = "clr-namespace:KeyA;module=Example";
        var missing = await Assert.That(() => normalize.Invoke(document, [missingEquals])).Throws<TargetInvocationException>();
        var wrong = await Assert.That(() => normalize.Invoke(document, [wrongKeyword])).Throws<TargetInvocationException>();
        await Assert.That(missing!.InnerException).IsTypeOf<ArgumentException>();
        await Assert.That(missing.InnerException!.Message).IsEqualTo($"Missing '=' in URI {missingEquals}.");
        await Assert.That(wrong!.InnerException).IsTypeOf<ArgumentException>();
        await Assert.That(wrong.InnerException!.Message).IsEqualTo($"Part between ';' and '=' is not 'assembly' URI {wrongKeyword}.");
    }

    /// <summary>Creates the compiled reader around a local component root.</summary>
    /// <param name="binary">The unused reader retained by the compiled document.</param>
    /// <returns>The compiled document instance.</returns>
    private static object CreateDocument(BinaryReader binary)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        return Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DictionaryRoot(), binary], null)!;
    }

    /// <summary>Finds the CLR namespace normalization method.</summary>
    /// <param name="document">The compiled document instance.</param>
    /// <returns>The normalization method.</returns>
    private static MethodInfo GetNormalizer(object document) =>
        document.GetType().GetMethod("NormalizeClrNamespace", BindingFlags.NonPublic | BindingFlags.Instance)!;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-derived fixup token validation against pinned WPF behavior.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Direct assignment requires exactly one entry, including when entries are duplicated.</summary>
    /// <param name="caseNumber">The invalid name sequence to request.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task DirectFixupRequiresExactlyOneName(int caseNumber)
    {
        using var writer = new XamlObjectWriter(new());
        var resolver = CaptureTokenResolver(writer);
        string[] names = caseNumber switch
        {
            0 => [],
            1 => [RequestedName, "other"],
            _ => [RequestedName, RequestedName],
        };

        var error = await Assert.That(() => resolver.GetFixupToken(names, true)).Throws<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("names");
        await Assert.That(resolver.GetFixupToken([RequestedName], true)).IsNotNull();
        writer.WriteEndObject();
    }

    /// <summary>Indirect requests accept zero and multiple names through both overloads.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndirectFixupAcceptsEmptyAndMultipleNames()
    {
        using var writer = new XamlObjectWriter(new());
        var resolver = CaptureTokenResolver(writer);
        await Assert.That(resolver.GetFixupToken([], false)).IsNotNull();
        await Assert.That(resolver.GetFixupToken([RequestedName, "other"], false)).IsNotNull();
        await Assert.That(resolver.GetFixupToken([])).IsNotNull();
        await Assert.That(resolver.GetFixupToken([RequestedName, RequestedName])).IsNotNull();
        writer.WriteEndObject();
    }

    /// <summary>Each request consumes its enumerable once before applying direct assignment validation.</summary>
    /// <param name="direct">Whether direct assignment is requested.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FixupEnumeratesNamesOnce(bool direct)
    {
        using var writer = new XamlObjectWriter(new());
        var resolver = CaptureTokenResolver(writer);
        var enumerations = 0;
        var names = CountTokenNames(() => enumerations++, RequestedName);
        await Assert.That(resolver.GetFixupToken(names, direct)).IsNotNull();
        await Assert.That(enumerations).IsEqualTo(1);
        writer.WriteEndObject();
    }

    /// <summary>Null input reaches List.AddRange while resolution is active.</summary>
    /// <param name="direct">Whether direct assignment is requested.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ActiveFixupRejectsNullNames(bool direct)
    {
        using var writer = new XamlObjectWriter(new());
        var resolver = CaptureTokenResolver(writer);
        var error = await Assert.That(() => resolver.GetFixupToken(null!, direct)).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("collection");
        var defaultError = await Assert.That(() => resolver.GetFixupToken(null!)).Throws<ArgumentNullException>();
        await Assert.That(defaultError!.ParamName).IsEqualTo("collection");
        writer.WriteEndObject();
    }

    /// <summary>A completed resolver returns null before checking even invalid direct or null requests.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletedFixupSkipsNameValidation()
    {
        using var writer = new XamlObjectWriter(new());
        var resolver = CaptureTokenResolver(writer);
        IXamlNameResolver? completed = null;
        resolver.OnNameScopeInitializationComplete += (sender, _) => completed = (IXamlNameResolver)sender!;
        writer.WriteEndObject();

        await Assert.That(completed!.GetFixupToken([], true)).IsNull();
        await Assert.That(completed.GetFixupToken([RequestedName, RequestedName], true)).IsNull();
        await Assert.That(completed.GetFixupToken(null!, true)).IsNull();
        await Assert.That(completed.GetFixupToken(null!)).IsNull();
    }

    /// <summary>Captures the live name service using the shared completion fixture.</summary>
    /// <param name="writer">The active writer.</param>
    /// <returns>The service captured while the root remains open.</returns>
    private static IXamlNameResolver CaptureTokenResolver(XamlObjectWriter writer)
    {
        var rootType = writer.SchemaContext.GetXamlType(typeof(XamlNameScopeCompletionParityTests.ProbeRoot));
        var extensionType = writer.SchemaContext.GetXamlType(typeof(XamlNameScopeCompletionParityTests.CaptureExtension));
        var capture = new XamlNameScopeCompletionParityTests.RootCapture();
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(XamlNameScopeCompletionParityTests.ProbeRoot.First)));
        writer.WriteStartObject(extensionType);
        writer.WriteStartMember(extensionType.GetMember(nameof(XamlNameScopeCompletionParityTests.CaptureExtension.Capture)));
        writer.WriteValue(capture);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        return capture.Root!.First!;
    }

    /// <summary>Records when a single-name sequence is enumerated.</summary>
    /// <param name="onEnumeration">The enumeration observer.</param>
    /// <param name="name">The name to return.</param>
    /// <returns>The lazily enumerated name.</returns>
    private static IEnumerable<string> CountTokenNames(Action onEnumeration, string name)
    {
        onEnumeration();
        yield return name;
    }
}

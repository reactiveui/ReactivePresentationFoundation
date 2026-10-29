// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-derived null and empty-name behavior of completed resolver scopes.</summary>
public sealed partial class XamlNameScopeCompletionParityTests
{
    /// <summary>A name accepted by the canonical identifier validator.</summary>
    private const string ValidRegistrationName = "valid";

    /// <summary>A name rejected by the identifier validator but accepted by the permissive scope.</summary>
    private const string InvalidRegistrationName = "not valid";

    /// <summary>Stock local and external dictionaries treat null and empty lookup names as absent.</summary>
    /// <param name="externalDictionary">Whether an external dictionary is also in the captured scope stack.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletedResolverStockDictionaryTreatsNullAndEmptyNamesAsAbsent(bool externalDictionary)
    {
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            ExternalNameScope = externalDictionary ? new NameScope() : null,
        });
        var root = StartRoot(writer, FirstRootName);
        IXamlNameResolver? completed = null;
        root.First!.OnNameScopeInitializationComplete += (sender, _) => completed = (IXamlNameResolver)sender!;
        writer.WriteEndObject();

        await Assert.That(completed!.Resolve(null!)).IsNull();
        await Assert.That(completed.Resolve(null!, out var initialized)).IsNull();
        await Assert.That(initialized).IsFalse();
        await Assert.That(completed.Resolve(string.Empty)).IsNull();
        await Assert.That(completed.Resolve(string.Empty, out initialized)).IsNull();
        await Assert.That(initialized).IsFalse();
    }

    /// <summary>A plain external scope adapter validates null and empty names even when its underlying scope accepts them.</summary>
    /// <param name="registerExternal">Whether the adapter is the root dictionary or follows a local root dictionary.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletedResolverPlainExternalAdapterValidatesNullAndEmptyNames(bool registerExternal)
    {
        var external = new PermissiveScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            ExternalNameScope = external,
            RegisterNamesOnExternalNamescope = registerExternal,
        });
        var root = StartRoot(writer, FirstRootName);
        IXamlNameResolver? completed = null;
        root.First!.OnNameScopeInitializationComplete += (sender, _) => completed = (IXamlNameResolver)sender!;
        writer.WriteEndObject();
        var findCount = external.FindCount;

        await Assert.That(() => completed!.Resolve(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => completed!.Resolve(null!, out _)).Throws<ArgumentNullException>();
        await Assert.That(() => completed!.Resolve(string.Empty)).Throws<ArgumentException>();
        await Assert.That(() => completed!.Resolve(string.Empty, out _)).Throws<ArgumentException>();
        await Assert.That(external.FindCount).IsEqualTo(findCount);
    }

    /// <summary>The plain external adapter validates registration, lookup and removal before delegating to a permissive scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlainExternalRootAdapterValidatesBeforeDelegation()
    {
        var external = new PermissiveScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            ExternalNameScope = external,
            RegisterNamesOnExternalNamescope = true,
        });
        _ = StartRoot(writer, FirstRootName);
        var scope = writer.RootNameScope;
        var findCount = external.FindCount;
        var registerCount = external.RegisterCount;
        var unregisterCount = external.UnregisterCount;
        var value = new object();
        var nullName = await Assert.That(() => scope.RegisterName(null!, value)).Throws<ArgumentNullException>();
        await Assert.That(nullName!.ParamName).IsEqualTo("name");
        var nullValue = await Assert.That(() => scope.RegisterName(ValidRegistrationName, null!)).Throws<ArgumentNullException>();
        await Assert.That(nullValue!.ParamName).IsEqualTo("scopedElement");
        await Assert.That(() => scope.RegisterName(string.Empty, value)).Throws<ArgumentException>();
        await Assert.That(() => scope.RegisterName(InvalidRegistrationName, value)).Throws<ArgumentException>();
        await Assert.That(() => scope.RegisterName("1invalid", value)).Throws<ArgumentException>();
        await Assert.That(() => scope.FindName(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => scope.FindName(string.Empty)).Throws<ArgumentException>();
        await Assert.That(() => scope.UnregisterName(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => scope.UnregisterName(string.Empty)).Throws<ArgumentException>();
        await Assert.That(external.FindCount).IsEqualTo(findCount);
        await Assert.That(external.RegisterCount).IsEqualTo(registerCount);
        await Assert.That(external.UnregisterCount).IsEqualTo(unregisterCount);

        scope.RegisterName(ValidRegistrationName, value);
        await Assert.That(external.RegisterCount).IsEqualTo(registerCount + 1);
        await Assert.That(scope.FindName(InvalidRegistrationName)).IsSameReferenceAs(external.Value);
        await Assert.That(external.FindCount).IsEqualTo(findCount + 1);
        scope.UnregisterName(InvalidRegistrationName);
        await Assert.That(external.UnregisterCount).IsEqualTo(unregisterCount + 1);
        writer.WriteEndObject();
    }
}

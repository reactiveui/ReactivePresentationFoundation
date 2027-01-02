// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.XamlPrivateAccessAot.Tests;

/// <summary>Checks exact private-access type resolution in a trimmed executable.</summary>
public sealed class PrivateAccessTypeTests
{
    /// <summary>Registered nested types resolve only through their own assembly and exact name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredNestedTypeUsesExactIdentity()
    {
        var type = typeof(PrivateHost);
        XamlPrivateAccessTypeRegistry.Register(type);
        await Assert.That(XamlPrivateAccessTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(XamlPrivateAccessTypeRegistry.Resolve(type.Assembly, type.FullName!)).IsSameReferenceAs(type);
        await Assert.That(() => XamlPrivateAccessTypeRegistry.Resolve(typeof(string).Assembly, type.FullName!)).Throws<InvalidOperationException>();
        await Assert.That(() => XamlPrivateAccessTypeRegistry.Resolve(type.Assembly, type.FullName!.ToUpperInvariant())).Throws<InvalidOperationException>();
    }

    /// <summary>Unregistered types do not silently grant private access.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredTypeFails()
    {
        var type = typeof(UnregisteredHost);
        await Assert.That(() => XamlPrivateAccessTypeRegistry.Resolve(type.Assembly, type.FullName!)).Throws<InvalidOperationException>();
    }

    /// <summary>A registered nested host.</summary>
    private static class PrivateHost
    {
        /// <summary>Gets the test marker.</summary>
        internal static string Marker => "registered";
    }

    /// <summary>An unregistered nested host.</summary>
    private static class UnregisteredHost
    {
        /// <summary>Gets the test marker.</summary>
        internal static string Marker => "unregistered";
    }
}

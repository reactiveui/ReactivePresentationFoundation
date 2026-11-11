// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using RPF;

namespace RPF.XamlPrivateAccessManaged.Tests;

/// <summary>Checks writer access decisions using registered-only private type resolution.</summary>
public sealed class PrivateAccessWriterTests
{
    /// <summary>The unspecified switch retains the normal reflection default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnspecifiedSwitchUsesReflection()
    {
        if (AppContext.TryGetSwitch("RPF.XamlPrivateAccessReflectionFallbackEnabled", out _))
        {
            return;
        }

        await Assert.That(XamlPrivateAccessTypeRegistry.ReflectionFallbackEnabled).IsTrue();
    }

    /// <summary>An exact registered grant permits a private factory; a different grant does not.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExactGrantDoesNotAuthorizeOtherType()
    {
        XamlPrivateAccessTypeRegistry.Register(typeof(FactoryRoot));
        XamlPrivateAccessTypeRegistry.Register(typeof(OtherHost));
        using var allowed = CreateWriter(typeof(FactoryRoot));
        Start(allowed);
        allowed.WriteEndObject();
        await Assert.That(allowed.Result).IsTypeOf<FactoryRoot>();

        using var denied = CreateWriter(typeof(OtherHost));
        Start(denied);
        await Assert.That(() => denied.WriteEndObject()).Throws<XamlObjectWriterException>();
        denied.Clear();
    }

    /// <summary>An unregistered exact private type fails when elevated access is needed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredGrantDoesNotAuthorizeFactory()
    {
        using var writer = CreateWriter(typeof(UnregisteredHost));
        Start(writer);
        if (XamlPrivateAccessTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        }
        else
        {
            await Assert.That(() => writer.WriteEndObject()).Throws<InvalidOperationException>();
        }

        writer.Clear();
    }

    /// <summary>Creates a writer with a private access grant.</summary>
    /// <param name="host">The exact authorized type.</param>
    /// <returns>The writer.</returns>
    private static XamlObjectWriter CreateWriter(Type host)
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel")!;
        var method = property.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)])!;
        property.SetValue(settings, method.Invoke(null, [host]));
        return new(new(), settings);
    }

    /// <summary>Writes a private factory request that requires the access fallback.</summary>
    /// <param name="writer">The writer.</param>
    private static void Start(XamlObjectWriter writer)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(FactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(nameof(FactoryRoot.Create));
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteEndMember();
    }

    /// <summary>The factory owner under test.</summary>
    public sealed class FactoryRoot
    {
        /// <summary>Gets the created root marker.</summary>
        public string Marker => "root";

        /// <summary>Supplies a public overload that cannot bind zero arguments.</summary>
        /// <param name="value">The unused argument.</param>
        /// <returns>A new root.</returns>
        public static FactoryRoot Create(string value)
        {
            _ = value;
            _ = (Func<FactoryRoot>)Create;
            return new();
        }

        /// <summary>Creates the root with exact private access.</summary>
        /// <returns>A new root.</returns>
        private static FactoryRoot Create() => new();
    }

    /// <summary>An unrelated registered private grant.</summary>
    public sealed class OtherHost
    {
        /// <summary>Gets a marker for the host.</summary>
        public string Marker => "other";
    }

    /// <summary>An unrelated unregistered private grant.</summary>
    public sealed class UnregisteredHost
    {
        /// <summary>Gets a marker for the host.</summary>
        public string Marker => "unregistered";
    }
}

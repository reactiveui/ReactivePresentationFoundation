// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks factory fallback authorization against pinned WPF source.</summary>
/// <remarks>
/// Expectations derive from PartialTrustTolerantRuntime.CreateWithFactoryMethod and
/// DynamicMethodRuntime.InvokeFactoryMethod at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d, rather than native runtime receipts.
/// Inapplicable public overloads ensure the transparent binder throws MissingMethodException,
/// which triggers fallback; an empty candidate array instead throws ArgumentException.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Specifies that no factory access is granted.</summary>
    private const int NoFactoryAccess = 0;

    /// <summary>Specifies access to factories in the assembly.</summary>
    private const int AssemblyFactoryAccess = 1;

    /// <summary>Specifies access to private factories on the exact type.</summary>
    private const int PrivateFactoryAccess = 2;

    /// <summary>Specifies access to factories in an unrelated assembly.</summary>
    private const int UnrelatedAssemblyFactoryAccess = 3;

    /// <summary>Assembly and exact-type grants admit their respective nonpublic factories.</summary>
    /// <param name="privateFactory">Whether the factory requires an exact private-type grant.</param>
    /// <param name="grant">The kind of access granted to the factory.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, NoFactoryAccess)]
    [Arguments(false, AssemblyFactoryAccess)]
    [Arguments(false, UnrelatedAssemblyFactoryAccess)]
    [Arguments(true, NoFactoryAccess)]
    [Arguments(true, AssemblyFactoryAccess)]
    [Arguments(true, PrivateFactoryAccess)]
    [Arguments(true, UnrelatedAssemblyFactoryAccess)]
    public async Task FactoryFallbackHonorsAssemblyAndExactPrivateAccess(bool privateFactory, int grant)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, grant);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            StartAccessFactory(writer, privateFactory ? "CreatePrivate" : "CreateInternal", emptyArguments: true);
            if ((grant == AssemblyFactoryAccess && !privateFactory) || grant == PrivateFactoryAccess)
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<AccessFactoryRoot>();
                await Assert.That(((AccessFactoryRoot)writer.Result!).Selected).IsEqualTo(privateFactory ? "private" : "internal");
                return;
            }

            await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A matching public method completes before the more specific private overload is considered.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FactoryPublicOverloadWinsBeforePrivateFallback()
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, PrivateFactoryAccess);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            StartAccessFactory(writer, nameof(AccessFactoryRoot.CreatePreferred));
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue("argument");
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<AccessFactoryRoot>();
            await Assert.That(((AccessFactoryRoot)writer.Result!).Selected).IsEqualTo("public");
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Configures the official permission asset through the settings property's runtime type.</summary>
    /// <param name="settings">The settings receiving the grant.</param>
    /// <param name="grant">The grant kind used by the test.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ConfigureFactoryAccess(XamlObjectWriterSettings settings, int grant)
    {
        if (grant == NoFactoryAccess)
        {
            return;
        }

        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var privateAccess = grant == PrivateFactoryAccess;
        var method = property!.PropertyType.GetMethod(privateAccess ? "PrivateAccessTo" : "AssemblyAccessTo", [privateAccess ? typeof(Type) : typeof(Assembly)]);
        await Assert.That(method).IsNotNull();
        object target = grant switch
        {
            PrivateFactoryAccess => typeof(AccessFactoryRoot),
            UnrelatedAssemblyFactoryAccess => typeof(string).Assembly,
            _ => typeof(AccessFactoryRoot).Assembly,
        };
        var permission = method!.Invoke(null, [target]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
    }

    /// <summary>Writes a factory directive without completing construction.</summary>
    /// <param name="writer">The configured writer.</param>
    /// <param name="method">The factory name.</param>
    /// <param name="emptyArguments">Whether to write an explicit empty argument list.</param>
    private static void StartAccessFactory(XamlObjectWriter writer, string method, bool emptyArguments = false)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(AccessFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
        if (!emptyArguments)
        {
            return;
        }

        // WPF requires an empty argument list to reach MissingMethodException and factory fallback.
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteEndMember();
    }

    /// <summary>A public owner exposing distinct markers for transparent and elevated invocation.</summary>
    public sealed class AccessFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="AccessFactoryRoot"/> class.</summary>
        /// <param name="selected">The selected factory marker.</param>
        private AccessFactoryRoot(string selected) => Selected = selected;

        /// <summary>Gets the factory selected by the writer.</summary>
        public string Selected { get; }

        /// <summary>Provides a public candidate that cannot bind the zero-argument call.</summary>
        /// <param name="value">The argument used as the marker if this overload is called.</param>
        /// <returns>The public marker.</returns>
        public static AccessFactoryRoot CreateInternal(string value) => new(value);

        /// <summary>Provides a public candidate that cannot bind the zero-argument call.</summary>
        /// <param name="value">The argument used as the marker if this overload is called.</param>
        /// <returns>The public marker.</returns>
        public static AccessFactoryRoot CreatePrivate(string value) => CreateInternal(value);

        /// <summary>Provides the public overload that binds before fallback.</summary>
        /// <param name="value">The argument accepted as an object.</param>
        /// <returns>The public marker.</returns>
        public static AccessFactoryRoot CreatePreferred(object value)
        {
            _ = value;
            _ = (Func<AccessFactoryRoot>)CreatePrivate;
            _ = (Func<string, AccessFactoryRoot>)CreatePreferred;
            return new("public");
        }

        /// <summary>Creates the instance requiring assembly access.</summary>
        /// <returns>The internal marker.</returns>
        internal static AccessFactoryRoot CreateInternal() => new("internal");

        /// <summary>Creates the instance requiring exact private access.</summary>
        /// <returns>The private marker.</returns>
        private static AccessFactoryRoot CreatePrivate() => new("private");

        /// <summary>Provides a more specific private overload that fallback must not select.</summary>
        /// <param name="value">The more specific argument.</param>
        /// <returns>The private marker.</returns>
        private static AccessFactoryRoot CreatePreferred(string value) => CreatePrivate(value);
    }
}

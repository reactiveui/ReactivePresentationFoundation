// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks ordinary reference arguments on elevated factory invocation.</summary>
/// <remarks>
/// Source-derived from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d:
/// ClrObjectRuntime.GetFactoryMethod and BindToMethod first consider public candidates;
/// PartialTrustTolerantRuntime.CreateWithFactoryMethod retries MissingMethodException;
/// DynamicMethodRuntime.InvokeFactoryMethod and its generated delegate bind nonpublic
/// candidates and cast the original arguments. These checks are not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Fixed-arity string arguments reach only factories authorized by the exact grant.</summary>
    /// <param name="privateFactory">Whether the selected factory is private.</param>
    /// <param name="grant">The access grant.</param>
    /// <param name="nullArgument">Whether the reference argument is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, NoFactoryAccess, false)]
    [Arguments(false, AssemblyFactoryAccess, false)]
    [Arguments(false, AssemblyFactoryAccess, true)]
    [Arguments(false, UnrelatedAssemblyFactoryAccess, false)]
    [Arguments(true, NoFactoryAccess, false)]
    [Arguments(true, AssemblyFactoryAccess, false)]
    [Arguments(true, PrivateFactoryAccess, false)]
    [Arguments(true, PrivateFactoryAccess, true)]
    [Arguments(true, UnrelatedAssemblyFactoryAccess, false)]
    public async Task ElevatedFactoryPreservesFixedStringArgument(bool privateFactory, int grant, bool nullArgument)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureArgumentFactoryAccess(settings, grant);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            string? argument = nullArgument ? null : new string(['f', 'a', 'c', 't', 'o', 'r', 'y']);
            StartArgumentFactory(writer, privateFactory ? "CreatePrivate" : "CreateInternal", argument);
            var authorized = grant == PrivateFactoryAccess || (!privateFactory && grant == AssemblyFactoryAccess);
            if (!authorized)
            {
                await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                return;
            }

            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<ArgumentFactoryRoot>();
            var result = (ArgumentFactoryRoot)writer.Result!;
            await Assert.That(result.Argument).IsSameReferenceAs(argument);
            await Assert.That(result.Selected).IsEqualTo(privateFactory ? "private" : "internal");
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>The elevated delegate passes an ordinary object reference without replacing its identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedFactoryPreservesFixedObjectIdentity()
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureArgumentFactoryAccess(settings, AssemblyFactoryAccess);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var argument = new object();
            StartArgumentFactory(writer, nameof(ArgumentFactoryRoot.CreateReference), argument);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<ArgumentFactoryRoot>();
            await Assert.That(((ArgumentFactoryRoot)writer.Result!).Argument).IsSameReferenceAs(argument);
            await Assert.That(((ArgumentFactoryRoot)writer.Result!).Selected).IsEqualTo("reference");
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Grants access to this fixture rather than the separate zero-argument fixture.</summary>
    /// <param name="settings">The settings receiving the grant.</param>
    /// <param name="grant">The grant kind.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ConfigureArgumentFactoryAccess(XamlObjectWriterSettings settings, int grant)
    {
        if (grant != PrivateFactoryAccess)
        {
            await ConfigureFactoryAccess(settings, grant);
            return;
        }

        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var method = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(method).IsNotNull();
        var permission = method!.Invoke(null, [typeof(ArgumentFactoryRoot)]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
    }

    /// <summary>Writes a single original reference argument for the selected factory.</summary>
    /// <param name="writer">The configured writer.</param>
    /// <param name="method">The factory name.</param>
    /// <param name="argument">The original argument.</param>
    private static void StartArgumentFactory(XamlObjectWriter writer, string method, object? argument)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ArgumentFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(argument);
        writer.WriteEndMember();
    }

    /// <summary>A factory owner with inapplicable public candidates and fixed-arity reference overloads.</summary>
    public sealed class ArgumentFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ArgumentFactoryRoot"/> class.</summary>
        /// <param name="selected">The selected overload.</param>
        /// <param name="argument">The original argument.</param>
        private ArgumentFactoryRoot(string selected, object? argument)
        {
            Selected = selected;
            Argument = argument;
        }

        /// <summary>Gets the selected overload.</summary>
        public string Selected { get; }

        /// <summary>Gets the argument supplied to the selected overload.</summary>
        public object? Argument { get; }

        /// <summary>Provides a public candidate that cannot bind one argument.</summary>
        /// <returns>The zero-argument marker.</returns>
        public static ArgumentFactoryRoot CreateInternal() => new("public", null);

        /// <summary>Provides a public candidate and preserves the reflected private overload.</summary>
        /// <returns>The zero-argument marker.</returns>
        public static ArgumentFactoryRoot CreatePrivate()
        {
            _ = (Func<string?, ArgumentFactoryRoot>)CreatePrivate;
            return CreateInternal();
        }

        /// <summary>Provides a public candidate that cannot bind one argument.</summary>
        /// <returns>The zero-argument marker.</returns>
        public static ArgumentFactoryRoot CreateReference() => CreateInternal();

        /// <summary>Accepts a nullable string under an assembly grant.</summary>
        /// <param name="value">The original string.</param>
        /// <returns>The internal marker and argument.</returns>
        internal static ArgumentFactoryRoot CreateInternal(string? value) => new("internal", value);

        /// <summary>Accepts an object under an assembly grant.</summary>
        /// <param name="value">The original reference.</param>
        /// <returns>The reference marker and argument.</returns>
        internal static ArgumentFactoryRoot CreateReference(object value) => new("reference", value);

        /// <summary>Accepts a nullable string under an exact private-type grant.</summary>
        /// <param name="value">The original string.</param>
        /// <returns>The private marker and argument.</returns>
        private static ArgumentFactoryRoot CreatePrivate(string? value) => new("private", value);
    }
}

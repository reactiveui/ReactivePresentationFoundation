// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks exact-arity optional and params factory fallback against pinned WPF source.</summary>
/// <remarks>
/// Expectations derive from PartialTrustTolerantRuntime.CreateWithFactoryMethod and
/// DynamicMethodRuntime.InvokeFactoryMethod at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d; these are source-derived checks,
/// not native runtime receipts. The inapplicable public overload triggers fallback.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Identifies the public overload selected before fallback.</summary>
    private const string OptionalPublicMarker = "public";

    /// <summary>An explicitly supplied optional value or params array reaches only an authorized private factory.</summary>
    /// <param name="useParams">Whether the supplied argument is a params array.</param>
    /// <param name="grant">The kind of factory access granted.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, NoFactoryAccess)]
    [Arguments(false, AssemblyFactoryAccess)]
    [Arguments(false, PrivateFactoryAccess)]
    [Arguments(false, UnrelatedAssemblyFactoryAccess)]
    [Arguments(true, NoFactoryAccess)]
    [Arguments(true, AssemblyFactoryAccess)]
    [Arguments(true, PrivateFactoryAccess)]
    [Arguments(true, UnrelatedAssemblyFactoryAccess)]
    public async Task ExplicitOptionalAndParamsFactoryArgumentsHonorPrivateAccess(bool useParams, int grant)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureOptionalFactoryAccess(settings, grant);
        var tracker = new OptionalFactoryTracker();
        object argument = useParams ? new[] { tracker } : tracker;
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(OptionalParamsFactoryRoot)));
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(useParams ? nameof(OptionalParamsFactoryRoot.CreateParams) : nameof(OptionalParamsFactoryRoot.CreateOptional));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue(argument);
            writer.WriteEndMember();
            if (grant == PrivateFactoryAccess)
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<OptionalParamsFactoryRoot>();
                await Assert.That(((OptionalParamsFactoryRoot)writer.Result!).Argument).IsSameReferenceAs(argument);
                await Assert.That(tracker.Calls).IsEqualTo(1);
                return;
            }

            await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(writer.Result).IsNull();
            await Assert.That(tracker.Calls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>The expanded params selection still invokes with the original scalar argument.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PrivateParamsFactoryRejectsOriginalScalarBeforeBodyEntry()
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureOptionalFactoryAccess(settings, PrivateFactoryAccess);
        var tracker = new OptionalFactoryTracker();
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(OptionalParamsFactoryRoot)));
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(nameof(OptionalParamsFactoryRoot.CreateParams));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue(tracker);
            writer.WriteEndMember();
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
            await Assert.That(writer.Result).IsNull();
            await Assert.That(tracker.Calls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A matching public overload wins before a private params overload is considered.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicFactoryWinsBeforePrivateParamsFallback()
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureOptionalFactoryAccess(settings, PrivateFactoryAccess);
        var tracker = new OptionalFactoryTracker();
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(OptionalParamsFactoryRoot)));
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(nameof(OptionalParamsFactoryRoot.CreatePreferred));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue(tracker);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<OptionalParamsFactoryRoot>();
            var result = (OptionalParamsFactoryRoot)writer.Result!;
            await Assert.That(result.Argument).IsSameReferenceAs(tracker);
            await Assert.That(result.Selected).IsEqualTo(OptionalPublicMarker);
            await Assert.That(tracker.Calls).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>An explicit null reaches the private params factory as the original null array.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PrivateParamsFactoryReceivesOriginalNullArray()
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureOptionalFactoryAccess(settings, PrivateFactoryAccess);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(OptionalParamsFactoryRoot)));
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(nameof(OptionalParamsFactoryRoot.CreateNullParams));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue(null);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<OptionalParamsFactoryRoot>();
            var result = (OptionalParamsFactoryRoot)writer.Result!;
            await Assert.That(result.Argument).IsNull();
            await Assert.That(result.Selected).IsEqualTo("private-null");
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Configures access to the test factory's declaring type or assembly.</summary>
    /// <param name="settings">The writer settings receiving the grant.</param>
    /// <param name="grant">The kind of factory access granted.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ConfigureOptionalFactoryAccess(XamlObjectWriterSettings settings, int grant)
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
            PrivateFactoryAccess => typeof(OptionalParamsFactoryRoot),
            UnrelatedAssemblyFactoryAccess => typeof(string).Assembly,
            _ => typeof(OptionalParamsFactoryRoot).Assembly,
        };
        var permission = method!.Invoke(null, [target]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
    }

    /// <summary>Tracks factory-body entry separately for each test case.</summary>
    public sealed class OptionalFactoryTracker
    {
        /// <summary>Gets or sets the count of factory-body entries.</summary>
        public int Calls { get; set; }
    }

    /// <summary>Factory owner with inapplicable public and exact-arity private overloads.</summary>
    public sealed class OptionalParamsFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="OptionalParamsFactoryRoot"/> class.</summary>
        /// <param name="argument">The reference received by the factory.</param>
        /// <param name="selected">The selected overload marker.</param>
        private OptionalParamsFactoryRoot(object? argument, string? selected = null)
        {
            Argument = argument;
            Selected = selected;
        }

        /// <summary>Gets the reference received by the selected factory.</summary>
        public object? Argument { get; }

        /// <summary>Gets the selected overload marker.</summary>
        public string? Selected { get; }

        /// <summary>Provides an inapplicable public candidate for the optional factory.</summary>
        /// <param name="value">A value incompatible with the test argument.</param>
        /// <returns>A root containing the value.</returns>
        public static OptionalParamsFactoryRoot CreateOptional(int value)
        {
            _ = (Func<OptionalFactoryTracker?, OptionalParamsFactoryRoot>)CreateOptional;
            return new(value);
        }

        /// <summary>Provides an inapplicable public candidate for the params factory.</summary>
        /// <param name="value">A value incompatible with the test argument.</param>
        /// <returns>A root containing the value.</returns>
        public static OptionalParamsFactoryRoot CreateParams(int value)
        {
            _ = (Func<OptionalFactoryTracker[], OptionalParamsFactoryRoot>)CreateParams;
            return new(value);
        }

        /// <summary>Provides a matching public overload that is selected before fallback.</summary>
        /// <param name="value">The original scalar argument.</param>
        /// <returns>A root containing the scalar reference.</returns>
        public static OptionalParamsFactoryRoot CreatePreferred(object value)
        {
            _ = (Func<OptionalFactoryTracker[], OptionalParamsFactoryRoot>)CreatePreferred;
            ((OptionalFactoryTracker)value).Calls++;
            return new(value, OptionalPublicMarker);
        }

        /// <summary>Provides an inapplicable public overload for a null params argument.</summary>
        /// <returns>A root containing a public marker.</returns>
        public static OptionalParamsFactoryRoot CreateNullParams()
        {
            _ = (Func<OptionalFactoryTracker[]?, OptionalParamsFactoryRoot>)CreateNullParams;
            return new(null, OptionalPublicMarker);
        }

        /// <summary>Provides a private expanded-params candidate.</summary>
        /// <param name="values">The expanded arguments.</param>
        /// <returns>A root containing the argument array.</returns>
        private static OptionalParamsFactoryRoot CreatePreferred(params OptionalFactoryTracker[] values)
        {
            values[0].Calls++;
            return new(values, "private");
        }

        /// <summary>Observes a null original params argument in the factory body.</summary>
        /// <param name="values">The original array argument.</param>
        /// <returns>A root containing the original argument.</returns>
        private static OptionalParamsFactoryRoot CreateNullParams(params OptionalFactoryTracker[]? values) => new(values, "private-null");

        /// <summary>Creates a root with an explicitly supplied optional argument.</summary>
        /// <param name="value">The optional reference argument.</param>
        /// <returns>A root containing the reference.</returns>
        private static OptionalParamsFactoryRoot CreateOptional(OptionalFactoryTracker? value = null)
        {
            if (value is not null)
            {
                value.Calls++;
            }

            return new(value);
        }

        /// <summary>Creates a root with an explicitly supplied params array.</summary>
        /// <param name="values">The original argument array.</param>
        /// <returns>A root containing the array.</returns>
        private static OptionalParamsFactoryRoot CreateParams(params OptionalFactoryTracker[] values)
        {
            values[0].Calls++;
            return new(values);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks public factory binding against the pinned native writer source.</summary>
/// <remarks>
/// ClrObjectRuntime.GetFactoryMethod and BindToMethod select params methods using a
/// local argument reference; InvokeFactoryMethod invokes the original argument array.
/// Expectations derive from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d;
/// these are source-derived checks rather than native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Params selection does not pass the binder's expanded array to invocation.</summary>
    /// <param name="argumentCount">The number of scalar arguments in the explicit directive.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(2)]
    public async Task ParamsFactoryInvokesOriginalArgumentArray(int argumentCount)
    {
        using var writer = new XamlObjectWriter(new());
        StartParamsFactory(writer);
        writer.WriteStartMember(XamlLanguage.Arguments);
        for (var index = 0; index < argumentCount; index++)
        {
            writer.WriteValue("factory-argument");
        }

        writer.WriteEndMember();
        var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        await Assert.That(exception!.InnerException).IsTypeOf<TargetParameterCountException>();
        await Assert.That(exception.Message).Contains($"The invocation of a method '{typeof(ParamsFactoryRoot)}.{nameof(ParamsFactoryRoot.Create)}'");
        await Assert.That(writer.Result).IsNull();
        writer.Clear();
    }

    /// <summary>An explicitly supplied array already matches the selected method's parameter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParamsFactoryAcceptsExplicitArrayArgument()
    {
        using var writer = new XamlObjectWriter(new());
        StartParamsFactory(writer);
        string[] arguments = ["first", "second"];
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(arguments);
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsTypeOf<ParamsFactoryRoot>();
        await Assert.That(((ParamsFactoryRoot)writer.Result!).Values).IsSameReferenceAs(arguments);
    }

    /// <summary>Starts a native public static factory construction.</summary>
    /// <param name="writer">The writer to configure.</param>
    private static void StartParamsFactory(XamlObjectWriter writer)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ParamsFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(nameof(ParamsFactoryRoot.Create));
        writer.WriteEndMember();
    }

    /// <summary>A public owner whose only factory accepts a params array.</summary>
    public sealed class ParamsFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ParamsFactoryRoot"/> class. The array is passed to the factory.</summary>
        /// <param name="values">The factory argument array.</param>
        private ParamsFactoryRoot(string[] values) => Values = values;

        /// <summary>Gets the actual array passed to the factory.</summary>
        public string[] Values { get; }

        /// <summary>Creates an instance using the supplied array.</summary>
        /// <param name="values">The factory's array parameter.</param>
        /// <returns>The constructed instance.</returns>
        public static ParamsFactoryRoot Create(params string[] values) => new(values);
    }
}

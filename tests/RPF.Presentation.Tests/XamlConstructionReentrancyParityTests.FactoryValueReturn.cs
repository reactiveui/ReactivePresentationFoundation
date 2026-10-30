// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks boxing of values returned by elevated factory methods.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.CreateFactoryDelegate and Emit_BoxIfValueType
/// at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d. These are not
/// native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The integer returned by the zero-argument factory.</summary>
    private const int ValueReturnInteger = 37;

    /// <summary>The value carried by the returned custom struct.</summary>
    private const int ValueReturnStructValue = 41;

    /// <summary>The value carried by the populated nullable result.</summary>
    private const int ValueReturnNullableValue = 43;

    /// <summary>The integer supplied to the one-argument factory.</summary>
    private const int ValueReturnArgument = 19;

    /// <summary>The doubled result from the one-argument factory.</summary>
    private const int ValueReturnArgumentResult = 38;

    /// <summary>The original integer supplied by reference.</summary>
    private const int ValueReturnOriginalReference = 7;

    /// <summary>The integer assigned to the reference by the factory.</summary>
    private const int ValueReturnUpdatedReference = 29;

    /// <summary>The factory-null error text shared by nullable-result cases.</summary>
    private const string NullableFactoryNullText = "returned null";

    /// <summary>Checks a zero-argument private factory returning a boxed integer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedFactoryBoxesIntegerResult()
    {
        using var writer = await CreateValueReturnWriter(true);
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.Number), []);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<int>();
            await Assert.That((int)writer.Result!).IsEqualTo(ValueReturnInteger);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Checks a zero-argument private factory returning a custom value type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedFactoryBoxesCustomStructResult()
    {
        using var writer = await CreateValueReturnWriter(true);
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.Struct), []);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<XamlConstructionReentrancyParityTestsFactoryValueReturnStruct>();
            await Assert.That(((XamlConstructionReentrancyParityTestsFactoryValueReturnStruct)writer.Result!).Value).IsEqualTo(ValueReturnStructValue);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A populated nullable value boxes as its underlying type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedFactoryBoxesPopulatedNullableResult()
    {
        using var writer = await CreateValueReturnWriter(true);
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.NullablePresent), []);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<int>();
            await Assert.That((int)writer.Result!).IsEqualTo(ValueReturnNullableValue);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>An empty nullable boxes to null and produces the factory-null writer error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedFactoryRejectsEmptyNullableResult()
    {
        using var writer = await CreateValueReturnWriter(true);
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.NullableEmpty), []);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsNull();
            await Assert.That(exception.Message).Contains(NullableFactoryNullText);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A value-returning private factory receives a nonzero argument list.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedFactoryBoxesResultWithArgument()
    {
        using var writer = await CreateValueReturnWriter(true);
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.WithArgument), [ValueReturnArgument]);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<int>();
            await Assert.That((int)writer.Result!).IsEqualTo(ValueReturnArgumentResult);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Reference argument copyback occurs after a successful value-returning factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedValueFactoryCopiesBackByRefArgument()
    {
        using var writer = await CreateValueReturnWriter(true);
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.WithReference), [ValueReturnOriginalReference]);
            var arguments = await CaptureByRefFactoryArguments(writer);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<int>();
            await Assert.That((int)writer.Result!).IsEqualTo(ValueReturnOriginalReference);
            await Assert.That(arguments[0]).IsEqualTo(ValueReturnUpdatedReference);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A visible enum is returned in a box of the enum type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedFactoryBoxesEnumResult()
    {
        using var writer = await CreateValueReturnWriter(true);
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.EnumValue), []);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.Marker>();
            await Assert.That((XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.Marker)writer.Result!)
                .IsEqualTo(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.Marker.Selected);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A null result is detected only after reference argument copyback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedNullValueFactoryCopiesBackBeforeNullError()
    {
        using var writer = await CreateValueReturnWriter(true);
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.WithNull), [ValueReturnOriginalReference]);
            var arguments = await CaptureByRefFactoryArguments(writer);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsNull();
            await Assert.That(exception.Message).Contains(NullableFactoryNullText);
            await Assert.That(arguments[0]).IsEqualTo(ValueReturnUpdatedReference);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A throwing value-returning factory does not copy modified reference locals back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedThrowingValueFactoryDoesNotCopyBackReference()
    {
        using var writer = await CreateValueReturnWriter(true);
        var failure = new InvalidOperationException("value-return factory body");
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.WithThrow), [ValueReturnOriginalReference, failure]);
            var arguments = await CaptureByRefFactoryArguments(writer);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsSameReferenceAs(failure);
            await Assert.That(arguments[0]).IsEqualTo(ValueReturnOriginalReference);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Value returns do not bypass the access grant.</summary>
    /// <param name="unrelatedGrant">Whether to configure an unrelated assembly instead of no grant.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElevatedValueFactoryRequiresExactPrivateGrant(bool unrelatedGrant)
    {
        using var writer = await CreateValueReturnWriter(false, unrelatedGrant);
        try
        {
            StartValueReturnFactory(writer, nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner.Number), []);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            if (unrelatedGrant)
            {
                await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            }
            else
            {
                await Assert.That(exception!.InnerException).IsTypeOf<MissingMethodException>();
            }

            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a writer with either exact, unrelated, or absent access.</summary>
    /// <param name="privateGrant">Whether to grant exact private access.</param>
    /// <param name="unrelatedGrant">Whether to grant a different assembly.</param>
    /// <returns>The configured writer.</returns>
    private static async Task<XamlObjectWriter> CreateValueReturnWriter(bool privateGrant, bool unrelatedGrant = false)
    {
        var settings = new XamlObjectWriterSettings();
        if (privateGrant || unrelatedGrant)
        {
            var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
            await Assert.That(property).IsNotNull();
            var method = property!.PropertyType.GetMethod(privateGrant ? "PrivateAccessTo" : "AssemblyAccessTo", [privateGrant ? typeof(Type) : typeof(Assembly)]);
            await Assert.That(method).IsNotNull();
            object target = privateGrant ? typeof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner) : typeof(string).Assembly;
            var permission = method!.Invoke(null, [target]);
            await Assert.That(permission).IsNotNull();
            property.SetValue(settings, permission);
        }

        return new(new(), settings);
    }

    /// <summary>Writes a qualified factory on an object root with explicit arguments.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="method">The factory method suffix.</param>
    /// <param name="arguments">The explicit original argument slots.</param>
    private static void StartValueReturnFactory(XamlObjectWriter writer, string method, object?[] arguments)
    {
        var assemblyName = typeof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner).Assembly.GetName().Name;
        writer.WriteNamespace(new($"clr-namespace:RPF.Presentation.Tests;assembly={assemblyName}", "p"));
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(object)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue($"p:{nameof(XamlConstructionReentrancyParityTestsFactoryValueReturnOwner)}.{method}");
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        foreach (var argument in arguments)
        {
            writer.WriteValue(argument);
        }

        writer.WriteEndMember();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation;

/// <summary>Checks automatic registrations for source value serializer attributes.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The registry call prefix used in generated code.</summary>
    private const string SerializerRegistryCall = "XamlValueSerializerRegistry.Register";

    /// <summary>Provides standalone serializer contracts without WindowsBase.</summary>
    private const string SerializerContracts = """
        namespace System.Windows.Markup { public abstract class ValueSerializer { } }
        namespace RPF
        {
            public static class XamlValueSerializerRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void RegisterValueType(System.Type type) { }
                public static void RegisterSerializerType(System.Type type) { }
            }
        }
        """;

    /// <summary>Type, property and method attributes register only their relevant exact types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerAttributesGenerateRegistrations()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System.Windows.Markup;
            public sealed class Serializer : ValueSerializer { }
            [ValueSerializer(typeof(Serializer))]
            public partial class Value { }
            [ValueSerializer("Unknown, Assembly")]
            public class StringValue { }
            [ValueSerializer((System.Type)null!)]
            public class NullValue { }
            public partial class Value { }
            public class Owner
            {
                [ValueSerializer(typeof(Serializer))]
                public object Property { get; set; } = null!;
                [ValueSerializer(typeof(Serializer))]
                public object GetValue() => null!;
            }
            public class RpfGeneratedValueSerializerRegistrations { }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("RegisterValueType(typeof(global::Value))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::StringValue))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::NullValue))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Split("RegisterSerializerType(typeof(global::Serializer))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Owner))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("!global::RPF.XamlValueSerializerRegistry.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("internal static class RpfGeneratedValueSerializerRegistrations_", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Private and open attributed types are diagnosed instead of breaking generated compilation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnnameableSerializerTypesAreDiagnosed()
    {
        var result = Generate(
            """
            using System.Windows.Markup;
            public sealed class Serializer : ValueSerializer { }
            public class Outer
            {
                [ValueSerializer(typeof(HiddenSerializer))]
                private sealed class Hidden { }
                private sealed class HiddenSerializer : ValueSerializer { }
            }
            [ValueSerializer(typeof(Serializer))] public class Generic<T> { }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic && diagnostic.Location.IsInSource)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Outer.Hidden))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(global::Outer.HiddenSerializer))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Generic", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Unrelated attributes and absent registry contracts do not generate registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerGenerationRequiresMatchingContracts()
    {
        var result = Generate(
            """
            using System;
            namespace Other { public sealed class ValueSerializerAttribute(Type type) : Attribute { } }
            [Other.ValueSerializer(typeof(string))] public class Value { }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
        var absent = Generate("public class Value { }", contractSource: "namespace Empty { public class Contract { } }");
        await Assert.That(absent.Errors).IsEqualTo(string.Empty);
        await Assert.That(absent.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
        var incompatible = Generate(
            "[System.Windows.Markup.ValueSerializer(typeof(string))] public class Value { }",
            contractSource: SerializerContracts.Replace("RegisterSerializerType(System.Type type)", "RegisterSerializerType<T>(System.Type type)", StringComparison.Ordinal));
        await Assert.That(incompatible.Errors).IsEqualTo(string.Empty);
        await Assert.That(incompatible.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
        var missingSwitch = Generate(
            "[System.Windows.Markup.ValueSerializer(typeof(string))] public class Value { }",
            contractSource: SerializerContracts.Replace("public static bool ReflectionFallbackEnabled => false;", string.Empty, StringComparison.Ordinal));
        await Assert.That(missingSwitch.Errors).IsEqualTo(string.Empty);
        await Assert.That(missingSwitch.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A source-defined attribute impersonating the framework name is not treated as the framework attribute.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShadowedSerializerAttributeIsIgnored()
    {
        var result = Generate(
            """
            namespace System.Windows.Markup
            {
                public sealed class ValueSerializerAttribute(System.Type type) : System.Attribute { }
            }
            [System.Windows.Markup.ValueSerializer(typeof(string))] public class Value { }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
    }
}

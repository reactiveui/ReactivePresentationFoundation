// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks discovery of directly named XAML converter constructors.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Minimal descriptor and constructor registry contracts.</summary>
    private const string ConverterContracts = """
        namespace System.Xaml
        {
            public class XamlType { }
        }
        namespace System.Xaml.Schema
        {
            public class XamlValueConverter<T> where T : class
            {
                public XamlValueConverter(System.Type converterType, System.Xaml.XamlType targetType) { }
                public XamlValueConverter(System.Type converterType, System.Xaml.XamlType targetType, string name) { }
                public int Tag { get; set; }
            }
        }
        namespace RPF
        {
            public static class XamlValueConverterRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
            }
        }
        """;

    /// <summary>Direct constructor arguments register their exact types once under the independent switch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectXamlConverterConstructorsRegisterExactTypes()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System;
            using System.Xaml.Schema;
            using Descriptor = System.Xaml.Schema.XamlValueConverter<object>;
            public class ExplicitConverter { }
            public class TargetTypedConverter { }
            public class NamedConverter { }
            public class InitializerConverter { }
            public class ObjectInitializerConverter { }
            public class Consumer
            {
                public void Build()
                {
                    _ = new Descriptor(typeof(ExplicitConverter), null);
                    _ = new Descriptor((typeof(ExplicitConverter)), null);
                    Descriptor targetTyped = new(typeof(TargetTypedConverter), null);
                    _ = new XamlValueConverter<object>(name: "name", targetType: null, converterType: (typeof(NamedConverter)));
                    _ = new Descriptor(typeof(ObjectInitializerConverter), null) { Tag = 1 };
                }
            }
            public class Derived : Descriptor
            {
                public Derived() : base(targetType: null, converterType: typeof(InitializerConverter)) { }
            }
            """,
            contractSource: ConverterContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("!global::RPF.XamlValueConverterRegistry.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Split("XamlValueConverterRegistry.Register(typeof(global::ExplicitConverter))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlValueConverterRegistry.Register(typeof(global::TargetTypedConverter))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlValueConverterRegistry.Register(typeof(global::NamedConverter))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlValueConverterRegistry.Register(typeof(global::InitializerConverter))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlValueConverterRegistry.Register(typeof(global::ObjectInitializerConverter))").Length).IsEqualTo(expectedSplitCount);
    }

    /// <summary>Indirect values and unrelated descriptor names do not imply a converter type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XamlConverterDiscoveryIgnoresIndirectAndUnrelatedCalls()
    {
        var result = Generate(
            """
            using System;
            using System.Xaml.Schema;
            public class IndirectConverter { }
            public class LookalikeConverter { }
            public class OtherArgument { }
            namespace Other
            {
                public class XamlValueConverter<T>
                {
                    public XamlValueConverter(Type converterType, object targetType) { }
                }
            }
            public class Consumer
            {
                public void Build(Type converterType)
                {
                    _ = new XamlValueConverter<object>(converterType, null);
                    _ = new XamlValueConverter<object>(null, null, typeof(OtherArgument).Name);
                    _ = new Other.XamlValueConverter<object>(typeof(LookalikeConverter), null);
                    Type indirect = typeof(IndirectConverter);
                    _ = new XamlValueConverter<object>(indirect, null);
                }
            }
            """,
            contractSource: ConverterContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlValueConverterRegistry.Register", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Types that cannot be named from the generated initializer are diagnosed without breaking compilation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnnameableXamlConverterTypesAreDiagnosed()
    {
        const int expectedDiagnostics = 3;
        var result = Generate(
            """
            using System.Xaml.Schema;
            public class Generic<T>
            {
                private class Hidden { }
                public void Build()
                {
                    _ = new XamlValueConverter<object>(typeof(Hidden), null);
                    _ = new XamlValueConverter<object>(typeof(T), null);
                    _ = new XamlValueConverter<object>(typeof(Generic<>), null);
                }
            }
            """,
            contractSource: ConverterContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        var count = 0;
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Id == ExplicitRegistrationDiagnostic)
            {
                count++;
                var text = await diagnostic.Location.SourceTree!.GetTextAsync();
                await Assert.That(text.ToString(diagnostic.Location.SourceSpan).StartsWith("typeof(", StringComparison.Ordinal)).IsTrue();
            }
        }

        await Assert.That(count).IsEqualTo(expectedDiagnostics);
        await Assert.That(result.Source.Contains("XamlValueConverterRegistry.Register", StringComparison.Ordinal)).IsFalse();
    }
}

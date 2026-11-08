// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation;

/// <summary>Checks explicit dependency-property reflection inputs.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Gets the registrations used for explicit owners.</summary>
    private static string[] OwnerRegistrationMethods => ["RegisterReflectionTypeInput", "RegisterPublicMethodLookup", "RegisterSpecialMethodInput", "RegisterSpecialMethodLookup"];

    /// <summary>Gets minimal direct registration methods and the optional runtime API.</summary>
    private static string ReflectionInputContracts => Contracts.Replace(
        "public static void RegisterPublicMethodLookup(System.Type type) { }",
        "public static void RegisterPublicMethodLookup(System.Type type) { } " +
        "public static void RegisterReflectionTypeInput(System.Type type) { } public static void RegisterSpecialMethodInput(System.Type type) { } " +
        "public static void RegisterSpecialMethodLookup(System.Type type) { }",
        StringComparison.Ordinal).Replace(
        "public class DependencyProperty {",
        """
        public class PropertyMetadata { }
        public delegate bool ValidateValueCallback(object value);
        public class DependencyProperty {
            public static DependencyProperty Register(string name, System.Type propertyType, System.Type ownerType) => new();
            public static DependencyProperty RegisterAttached(string name, System.Type propertyType, System.Type ownerType) => new();
            public static DependencyPropertyKey RegisterReadOnly(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata typeMetadata) => new();
            public static DependencyPropertyKey RegisterReadOnly(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata typeMetadata,
                ValidateValueCallback validateValueCallback) => new();
            public static DependencyPropertyKey RegisterAttachedReadOnly(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata defaultMetadata) => new();
            public static DependencyPropertyKey RegisterAttachedReadOnly(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata defaultMetadata,
                ValidateValueCallback validateValueCallback) => new();
        """,
        StringComparison.Ordinal);

    /// <summary>Generated reflection calls cannot bind to a shadow or an alias-only registry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionInputsRejectShadowedAndAliasOnlyRegistries()
    {
        const string source = """
            public class RPF
            {
                public static class RuntimeTypeRegistration<T> { public static void RegisterConverter() { } }
                public static class RuntimeTypeRegistry
                {
                    public static bool ReflectionFallbackEnabled => false;
                    public static void RegisterInitializer(System.Type type) { }
                    public static void RegisterPublicMethodLookup(System.Type type) { }
                    public static void RegisterSpecialMethodInput(System.Type type) { }
                    public static void RegisterSpecialMethodLookup(System.Type type) { }
                    public static void RegisterReflectionTypeInput(System.Type type) { }
                }
            }
            public class Value { }
            public class Owner : System.Windows.DependencyObject
            {
                public static readonly object Property = System.Windows.DependencyProperty.Register("A", typeof(Value), typeof(Owner));
            }
            """;
        var shadow = Generate(source, contractSource: ReflectionInputContracts);
        await VerifyUnsafeReflectionRegistry(shadow);

        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<Microsoft.CodeAnalysis.MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(path));
        }

        var alias = CreateContractsReference(ReflectionInputContracts, references).WithAliases(["only"]);
        var renamed = ReflectionInputContracts.Replace("public static class RuntimeTypeRegistry", "public static class OtherRuntimeTypeRegistry", StringComparison.Ordinal);
        var aliasOnly = Generate(source, alias, contractSource: renamed);
        await VerifyUnsafeReflectionRegistry(aliasOnly);
    }

    /// <summary>A registry in a referenced assembly must be accessible to generated code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionInputsRejectInaccessibleReferencedRegistry()
    {
        var contracts = ReflectionInputContracts.Replace("public static class RuntimeTypeRegistry", "internal static class RuntimeTypeRegistry", StringComparison.Ordinal);
        var result = Generate(
            """
            public class Value { }
            public class Owner { }
            public static class Registrar
            {
                public static readonly object Property = System.Windows.DependencyProperty.Register("A", typeof(Value), typeof(Owner));
            }
            """,
            contractSource: contracts);
        await VerifyUnsafeReflectionRegistry(result);
        await Assert.That(result.Source.Contains("global::RPF.RuntimeTypeRegistry.", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Older registries do not receive new registrations for externally declared owners.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExternalOwnersDoNotEmitNewRegistrationsForOlderRuntime()
    {
        var contracts = ReflectionInputContracts.Replace("public static void RegisterReflectionTypeInput(System.Type type) { } ", string.Empty, StringComparison.Ordinal);
        var result = Generate(
            """
            public class ExternalOwner { public bool ShouldSerializeValue() => true; }
            public static class Registrar
            {
                public static readonly object Property = System.Windows.DependencyProperty.Register("A", typeof(int), typeof(ExternalOwner));
            }
            """,
            contractSource: contracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var method in OwnerRegistrationMethods)
        {
            await Assert.That(result.Source.Contains($"{method}(typeof(global::ExternalOwner))", StringComparison.Ordinal)).IsFalse();
        }

        await Assert.That(result.Source.Contains("RegisterNoSpecialMethods(typeof(global::ExternalOwner))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Only real overload shapes establish property and owner reflection inputs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionInputsRequireCompleteRegistrationSignatures()
    {
        var contracts = ReflectionInputContracts.Replace(
            "public class DependencyProperty {",
            """
            public class DependencyProperty {
                public static DependencyProperty Register(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata metadata) => new();
                public static DependencyProperty Register(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata metadata, ValidateValueCallback callback) => new();
                public static DependencyProperty RegisterAttached(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata metadata) => new();
                public static DependencyProperty RegisterAttached(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata metadata, ValidateValueCallback callback) => new();
                public static DependencyProperty Register(string name, System.Type propertyType, System.Type ownerType, int unrelated) => new();
                public static DependencyProperty Register(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata metadata, int unrelated) => new();
                public static DependencyProperty Register(string name, System.Type propertyType, System.Type ownerType, PropertyMetadata metadata, ValidateValueCallback callback, int extra) => new();
                public static DependencyProperty Register(ref string name, System.Type propertyType, System.Type ownerType) => new();
                public static DependencyPropertyKey RegisterReadOnly(string name, System.Type propertyType, System.Type ownerType) => new();
            """, StringComparison.Ordinal);
        var result = Generate(
            """
            public class Good3 { } public class Good4 { } public class Good5 { }
            public class Attached3 { } public class Attached4 { } public class Attached5 { }
            public class ReadOnly4 { } public class ReadOnly5 { } public class AttachedReadOnly4 { } public class AttachedReadOnly5 { }
            public class Bad4 { } public class Bad5 { } public class Bad6 { } public class BadRef { } public class BadReadOnly { }
            public class BadOwner4 { } public class BadOwner5 { } public class BadOwner6 { } public class BadOwnerRef { } public class BadOwnerReadOnly { }
            public static class Owner { }
            public class Consumer
            {
                public void Run()
                {
                    _ = System.Windows.DependencyProperty.Register("a", typeof(Good3), typeof(Owner));
                    _ = System.Windows.DependencyProperty.Register("a", typeof(Good4), typeof(Owner), null!);
                    _ = System.Windows.DependencyProperty.Register("a", typeof(Good5), typeof(Owner), null!, _ => true);
                    _ = System.Windows.DependencyProperty.RegisterAttached("a", typeof(Attached3), typeof(Owner));
                    _ = System.Windows.DependencyProperty.RegisterAttached("a", typeof(Attached4), typeof(Owner), null!);
                    _ = System.Windows.DependencyProperty.RegisterAttached("a", typeof(Attached5), typeof(Owner), null!, _ => true);
                    _ = System.Windows.DependencyProperty.RegisterReadOnly("a", typeof(ReadOnly4), typeof(Owner), null!);
                    _ = System.Windows.DependencyProperty.RegisterReadOnly("a", typeof(ReadOnly5), typeof(Owner), null!, _ => true);
                    _ = System.Windows.DependencyProperty.RegisterAttachedReadOnly("a", typeof(AttachedReadOnly4), typeof(Owner), null!);
                    _ = System.Windows.DependencyProperty.RegisterAttachedReadOnly("a", typeof(AttachedReadOnly5), typeof(Owner), null!, _ => true);
                    _ = System.Windows.DependencyProperty.Register("a", typeof(Bad4), typeof(BadOwner4), 1);
                    _ = System.Windows.DependencyProperty.Register("a", typeof(Bad5), typeof(BadOwner5), null!, 1);
                    _ = System.Windows.DependencyProperty.Register("a", typeof(Bad6), typeof(BadOwner6), null!, _ => true, 1);
                    string name = "a";
                    _ = System.Windows.DependencyProperty.Register(ref name, typeof(BadRef), typeof(BadOwnerRef));
                    _ = System.Windows.DependencyProperty.RegisterReadOnly("a", typeof(BadReadOnly), typeof(BadOwnerReadOnly));
                }
            }
            """,
            contractSource: contracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var name in new[] { "Good3", "Good4", "Good5", "Attached3", "Attached4", "Attached5", "ReadOnly4", "ReadOnly5", "AttachedReadOnly4", "AttachedReadOnly5" })
        {
            await Assert.That(result.Source.Contains($"RegisterReflectionTypeInput(typeof(global::{name}))", StringComparison.Ordinal)).IsTrue();
        }

        foreach (var name in new[] { "Bad4", "Bad5", "Bad6", "BadRef", "BadReadOnly", "BadOwner4", "BadOwner5", "BadOwner6", "BadOwnerRef", "BadOwnerReadOnly" })
        {
            await Assert.That(result.Source.Contains($"RegisterReflectionTypeInput(typeof(global::{name}))", StringComparison.Ordinal)).IsFalse();
        }
    }

    /// <summary>Direct calls, aliases, named arguments and closed generics preserve exact value types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionInputsFollowDirectDependencyPropertyRegistration()
    {
        var result = Generate(
            """
            using DP = System.Windows.DependencyProperty;
            using Value = System.Collections.Generic.List<int>;
            public class Owner : System.Windows.DependencyObject
            {
                public static readonly DP A = DP.Register("A", typeof(Value), typeof(Owner));
                public static readonly DP B = DP.RegisterAttached(ownerType: typeof(Owner), name: "B", propertyType: (System.Type)typeof(string[]));
                public static readonly System.Windows.DependencyPropertyKey C = DP.RegisterReadOnly("C", typeof(decimal), typeof(Owner), null!);
                public static readonly System.Windows.DependencyPropertyKey D = DP.RegisterAttachedReadOnly(
                    defaultMetadata: null!, ownerType: typeof(Owner), propertyType: typeof(System.Guid), name: "D", validateValueCallback: _ => true);
            }
            """,
            contractSource: ReflectionInputContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var name in new[] { "global::System.Collections.Generic.List<int>", "string[]", "decimal", "global::System.Guid", "global::Owner" })
        {
            await Assert.That(result.Source.Contains($"RegisterReflectionTypeInput(typeof({name}))", StringComparison.Ordinal)).IsTrue();
        }
    }

    /// <summary>External registrars preserve exact static and fieldless owners and their convention methods.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionInputsPreserveExplicitOwnersOutsideRegistrar()
    {
        var result = Generate(
            """
            using DP = System.Windows.DependencyProperty;
            using Alias = FieldlessOwner<int>;
            public class FieldlessOwner<T>
            {
                public bool ShouldSerializeValue() => true;
                public void ResetValue() { }
            }
            public static class StaticOwner
            {
                public static bool ShouldSerializeValue(System.Windows.DependencyObject target) => true;
            }
            public static class Registrar
            {
                public static readonly DP A = DP.Register("A", typeof(int), typeof(Alias));
                public static readonly DP B = DP.RegisterAttached(ownerType: (System.Type)typeof(StaticOwner), name: "B", propertyType: typeof(string));
                public static readonly System.Windows.DependencyPropertyKey C = DP.RegisterReadOnly(
                    ownerType: typeof(StaticOwner), propertyType: typeof(decimal), name: "C", typeMetadata: null!, validateValueCallback: _ => true);
                public static readonly System.Windows.DependencyPropertyKey D = DP.RegisterAttachedReadOnly("D", typeof(int), typeof(Alias), null!);
            }
            """,
            contractSource: ReflectionInputContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var owner in new[] { "global::FieldlessOwner<int>", "global::StaticOwner" })
        {
            foreach (var method in OwnerRegistrationMethods)
            {
                await Assert.That(result.Source.Contains($"{method}(typeof({owner}))", StringComparison.Ordinal)).IsTrue();
            }
        }
    }

    /// <summary>Fieldless owners with no convention methods preserve known-empty lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionInputsKeepKnownEmptyOwnerLookup()
    {
        var result = Generate(
            """
            public static class EmptyOwner { public static void Unrelated() { } }
            public static class Registrar
            {
                public static readonly object Property = System.Windows.DependencyProperty.Register("A", typeof(int), typeof(EmptyOwner));
            }
            """,
            contractSource: ReflectionInputContracts.Replace(
                "public static void RegisterSpecialMethodLookup(System.Type type) { }",
                "public static void RegisterSpecialMethodLookup(System.Type type) { } public static void RegisterNoSpecialMethods(System.Type type) { }",
                StringComparison.Ordinal));
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterNoSpecialMethods(typeof(global::EmptyOwner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterSpecialMethodLookup(typeof(global::EmptyOwner))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Unknown runtime inputs and unrelated lookalike methods are not inferred.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionInputsRejectUnprovenTypesAndMissingApi()
    {
        const string source = """
            public class Plain { public int Value { get; set; } }
            public static class FakeOwner { }
            public static class Fake { public static object Register(string name, System.Type propertyType, System.Type ownerType) => new(); }
            public class Consumer
            {
                public object Build(System.Type type) => System.Windows.DependencyProperty.Register("A", type, typeof(Consumer));
                public object Other() => Fake.Register("B", typeof(Plain), typeof(FakeOwner));
            }
            """;
        var result = Generate(source, contractSource: ReflectionInputContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterReflectionTypeInput(typeof(global::Plain))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPublicMethodLookup(typeof(global::FakeOwner))", StringComparison.Ordinal)).IsFalse();
        var older = Generate("public class Owner : System.Windows.DependencyObject { } ");
        await Assert.That(older.Errors).IsEqualTo(string.Empty);
        await Assert.That(older.Source.Contains("RegisterReflectionTypeInput(", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Unnameable value types produce the shared explicit registration diagnostic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionInputsDiagnoseInaccessibleAndOpenTypes()
    {
        var result = Generate(
            """
            public class Owner<T>
            {
                private class Hidden { }
                public object A() => System.Windows.DependencyProperty.Register("A", typeof(Hidden), typeof(Owner<T>));
                public object B() => System.Windows.DependencyProperty.Register("B", typeof(T), typeof(Owner<T>));
                public object C() => System.Windows.DependencyProperty.Register("C", typeof(int), typeof(Hidden));
            }
            """,
            contractSource: ReflectionInputContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(
            result.Diagnostics,
            static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic &&
                diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("RegisterReflectionTypeInput", StringComparison.Ordinal))).IsTrue();
        await Assert.That(Array.Exists(
            result.Diagnostics,
            static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic &&
                diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("RegisterPublicMethodLookup", StringComparison.Ordinal))).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPublicMethodLookup(typeof(global::Owner<T>))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Checks that no reflection input call is redirected to an unrelated registry.</summary>
    /// <param name="result">The generated compilation.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyUnsafeReflectionRegistry((string Source, Microsoft.CodeAnalysis.Diagnostic[] Diagnostics, string Errors) result)
    {
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterReflectionTypeInput(typeof(", StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic &&
            diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("RegisterReflectionTypeInput(typeof(T))", StringComparison.Ordinal))).IsTrue();
    }
}

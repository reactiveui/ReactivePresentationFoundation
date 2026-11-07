// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RPF.Aot.Generators;

namespace RPF.Validation;

/// <summary>Verifies generated registrations compile for generic owners and preserve plain parsing types.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The generated registration for the external enum.</summary>
    private const string ChoiceRegistration = "RuntimeTypeRegistration<global::External.Choice>";

    /// <summary>The trusted platform assemblies data key.</summary>
    private const string TrustedAssemblies = "TRUSTED_PLATFORM_ASSEMBLIES";

    /// <summary>The implicit global reference alias.</summary>
    private const string GlobalAlias = "global";

    /// <summary>The diagnostic for an inaccessible generated registration.</summary>
    private const string ExplicitRegistrationDiagnostic = "RPFAOT001";

    /// <summary>The global spelling for the aliased test collection registration.</summary>
    private const string AliasedRegistration = "RegisterPropertyLookup(typeof(global::AliasedCollection))";

    /// <summary>The registration for a string list source.</summary>
    private const string StringListRegistration = "RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<string>))";

    /// <summary>The source using an extern-aliased binding collection.</summary>
    private const string AliasedConsumerSource = """
        extern alias only;
        public class Consumer
        {
            public object Build() => new System.Windows.Data.Binding { Source = new only::AliasedCollection() };
        }
        """;

    /// <summary>The minimal runtime contract understood by the generator.</summary>
    private const string Contracts = """
        namespace System.Windows
        {
            public class DependencyObject { }
            public class FrameworkElement : DependencyObject
            {
                public object DataContext { get; set; } = null!;
                public void SetBinding(string name, System.Windows.Data.Binding binding) { }
                public void SetBinding(DependencyProperty property, System.Windows.Data.Binding binding) { }
                public void SetTemplateBinding(string name, System.Windows.Data.Binding binding) { }
            }
            public class FrameworkContentElement : DependencyObject { public object DataContext { get; set; } = null!; }
            public class DependencyProperty { public static DependencyProperty Parse(string text) => new(); }
            public class DependencyPropertyKey { public static DependencyPropertyKey Parse(string text) => new(); }
            public class RoutedEvent { public static RoutedEvent Parse(string text) => new(); }
        }
        namespace External
        {
            public class FieldValue { public static FieldValue Parse(string text) => new(); }
            public class StaticFieldValue { public static StaticFieldValue Parse(string text) => new(); }
            public class PropertyValue { public static PropertyValue Parse(string text) => new(); }
            public enum Choice { First }
            [System.ComponentModel.TypeConverter(typeof(System.ComponentModel.TypeConverter))]
            public struct ConvertedValue { }
            public struct ParsedValue { public static ParsedValue Parse(string text) => default; }
            public struct GenericValue<T> { public static GenericValue<T> Parse(string text) => default; }
            public struct OrdinaryValue { }
        }
        namespace System.Windows.Data
        {
            public class Binding { public object Source { get; set; } = null!; }
        }
        namespace System.Windows.Markup
        {
            public class StaticExtension
            {
                public System.Type MemberType { get; set; } = null!;
            }
            [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = true)]
            public sealed class XmlnsDefinitionAttribute : System.Attribute
            {
                public XmlnsDefinitionAttribute(string xmlNamespace, string clrNamespace) { }
                public string AssemblyName { get; set; } = null!;
            }
        }
        namespace RPF
        {
            public static class XamlStaticMemberRegistry
            {
                public static void Register(System.Type type) { }
            }
            public static class RuntimeTypeRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void RegisterInitializer(System.Type type) { }
                public static void RegisterPropertyLookup(System.Type type) { }
                public static void RegisterPublicMethodLookup(System.Type type) { }
                public static void RegisterTypeName(System.Type type) { }
            }
            public static class RuntimeTypeRegistration<T>
            {
                public static void RegisterConverter() { }
            }
        }
        """;

    /// <summary>Dynamic collection arguments use their object runtime identity without changing named identifiers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicCollectionSourcesUseRuntimeTypes()
    {
        const int ExpectedSplitCount = 2;
        const int ExpectedRegistrationSplitCount = 10;
        var result = Generate("""
            using System.Collections.Generic;
            namespace @dynamic { public sealed class Item { } }
            public class Outer<T> { public class Inner : List<int> { } }
            public class Consumer
            {
                public void Build()
                {
                    _ = new System.Windows.Data.Binding { Source = new List<dynamic>() };
                    _ = new System.Windows.Data.Binding { Source = new List<object>() };
                    _ = new System.Windows.FrameworkElement { DataContext = new dynamic[1, 2] };
                    _ = new System.Windows.FrameworkContentElement { DataContext = new List<List<dynamic>>() };
                    _ = new System.Windows.Data.Binding { Source = new List<(dynamic Value, int Count)>() };
                    _ = new System.Windows.Data.Binding { Source = new Outer<dynamic>.Inner() };
                    _ = new System.Windows.Data.Binding { Source = new List<@dynamic.Item>() };
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsFalse();
        await Assert.That(result.Source.Split("RegisterPropertyLookup(typeof(").Length).IsEqualTo(ExpectedRegistrationSplitCount);
        await Assert.That(result.Source.Split("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<object>))").Length).IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(object[,]))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Outer<object>.Inner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("global::dynamic.Item", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Direct data-context collection assignments register only framework properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectDataContextCollectionsAreRegistered()
    {
        const int ExpectedSplitCount = 2;
        var result = Generate("""
            using System.Collections.Generic;
            using Element = System.Windows.FrameworkElement;
            public class DerivedElement : Element { }
            public class DerivedContent : System.Windows.FrameworkContentElement { }
            public class HiddenContext : Element { public new object DataContext { get; set; } = null!; }
            public class Other { public object DataContext { get; set; } = null!; }
            public class Consumer
            {
                public void Build(object indirect, dynamic dynamicTarget)
                {
                    var element = new DerivedElement { DataContext = new List<int>() };
                    element.DataContext = (new List<int>());
                    _ = new System.Windows.Data.Binding { Source = new List<int>() };
                    _ = new DerivedContent { DataContext = new List<string>() };
                    _ = new HiddenContext { DataContext = new List<byte>() };
                    _ = new Other { DataContext = new List<short>() };
                    dynamicTarget.DataContext = new List<long>();
                    element.DataContext = indirect;
                    element.DataContext = new object();
                    ((Element)new HiddenContext()).DataContext = new[] { 1, 2 };
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<int>))").Length).IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Contains(StringListRegistration, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(int[]))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<byte>))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<short>))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<long>))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Only exact constructed collection types assigned to Binding.Source are registered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectBindingCollectionSourcesAreRegistered()
    {
        const int ExpectedSplitCount = 2;
        var result = Generate("""
            #nullable enable
            using Alias = System.Windows.Data.Binding;
            public class Container
            {
                public void Build(object dynamicSource)
                {
                    var first = new Alias { Source = new System.Collections.Generic.List<string>() };
                    first.Source = (new System.Collections.Generic.List<string>());
                    first.Source = new System.Collections.Generic.List<string?>();
                    first.Source = new System.Collections.Generic.List<(int Count, string Label)>();
                    first.Source = new int[] { 1 };
                    first.Source = new[] { 1, 2 };
                    first.Source = new[] { new { Name = "anonymous" } };
                    first.Source = dynamicSource;
                    first.Source = new object();
                    first.Source = new string('x', 1);
                    var other = new Other { Source = new System.Collections.Generic.HashSet<int>() };
                }
            }
            public class Other { public object Source { get; set; } = null!; }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(StringListRegistration, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Split(StringListRegistration).Length)
            .IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(int[]))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.HashSet<int>))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(object))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(string))", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Direct sources and declared collection items receive independent, deduplicated CLR metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectSourcesAndDeclaredItemsAreRegistered()
    {
        const int ExpectedSplitCount = 2;
        var result = Generate("""
            using System.Collections.Generic;
            public class Model { public string Name { get; set; } = ""; }
            public class OtherModel { }
            public class ModelCollection : List<Model> { }
            public class Consumer
            {
                public void Build(object indirect)
                {
                    _ = new System.Windows.Data.Binding { Source = new Model() };
                    _ = new System.Windows.Data.Binding { Source = new List<Model>() };
                    _ = new System.Windows.FrameworkElement { DataContext = new ModelCollection() };
                    _ = new System.Windows.FrameworkContentElement { DataContext = new OtherModel[1] };
                    _ = new System.Windows.Data.Binding { Source = new List<dynamic>() };
                    _ = new System.Windows.Data.Binding { Source = new List<object>() };
                    _ = new System.Windows.Data.Binding { Source = indirect };
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsFalse();
        await Assert.That(result.Source.Split("RegisterPropertyLookup(typeof(global::Model))").Length).IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::ModelCollection))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::OtherModel))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(object))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Nullable values box as their underlying value types for source and item lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullableSourcesAndItemsRegisterBoxedTypes()
    {
        const int ExpectedSplitCount = 2;
        var result = Generate("""
            using System.Collections.Generic;
            public struct Value { public int Number { get; set; } }
            public class Consumer
            {
                public void Build()
                {
                    _ = new System.Windows.Data.Binding { Source = new int?(42) };
                    _ = new System.Windows.FrameworkElement { DataContext = new List<int?>() };
                    _ = new System.Windows.Data.Binding { Source = new Value?[] { new Value() } };
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("RegisterPropertyLookup(typeof(int))").Length).IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Split("RegisterPropertyLookup(typeof(global::Value))").Length).IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(int?))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Value?))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Direct initializer items preserve exact derived identities but skip user-defined conversions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectInitializerItemsRegisterExactRuntimeTypes()
    {
        var result = Generate("""
            using System.Collections.Generic;
            public class Base { }
            public class Derived : Base { }
            public class ArrayItem : Base { }
            public class Converted { public static implicit operator Base(Converted value) => new(); }
            public class Indirect : Base { }
            public class Consumer
            {
                public void Build(Indirect item)
                {
                    _ = new System.Windows.Data.Binding { Source = new List<Base> { (new Derived()), new Converted(), item } };
                    _ = new System.Windows.FrameworkElement { DataContext = new Base[] { new ArrayItem() } };
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Base))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Derived))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::ArrayItem))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Converted))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Indirect))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Unnameable direct sources and item declarations retain explicit-registration diagnostics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnnameableDirectSourcesAndItemsAreDiagnosed()
    {
        var result = Generate("""
            using System.Collections.Generic;
            public class Consumer<T>
            {
                private class Hidden { }
                public void Build()
                {
                    _ = new System.Windows.Data.Binding { Source = new Hidden() };
                    _ = new System.Windows.FrameworkElement { DataContext = new List<Hidden>() };
                    _ = new System.Windows.Data.Binding { Source = new List<T>() };
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic =>
            diagnostic.Id == ExplicitRegistrationDiagnostic && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("Hidden", StringComparison.Ordinal))).IsTrue();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic =>
            diagnostic.Id == ExplicitRegistrationDiagnostic && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("T", StringComparison.Ordinal))).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Consumer<", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Inaccessible and open collection sources do not create invalid generated code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InaccessibleAndOpenBindingSourcesDoNotBreakCompilation()
    {
        var result = Generate("""
            public class Outer<T>
            {
                private sealed class Hidden : System.Collections.Generic.List<int> { }
                public void Build()
                {
                    _ = new System.Windows.Data.Binding { Source = new Hidden() };
                    _ = new System.Windows.Data.Binding { Source = new System.Collections.Generic.List<Hidden>() };
                    _ = new System.Windows.Data.Binding { Source = new System.Collections.Generic.List<T>() };
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Outer<", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<global::Outer", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<T>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }

    /// <summary>Inherited binding properties are recognized while hidden and indirect sources are ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingSourceIdentityAndExactRuntimeTypeAreRespected()
    {
        var result = Generate("""
            using System.Collections.Generic;
            using System.Windows.Data;
            public class Derived : Binding { }
            public class Hidden : Binding { public new object Source { get; set; } = null!; }
            public class Constructed<T> : List<T> { }
            public class Container
            {
                public void Build(List<long> existing)
                {
                    Binding target = new() { Source = new Constructed<int>() };
                    _ = new Derived { Source = new List<byte>() };
                    _ = new Hidden { Source = new List<short>() };
                    target.Source = existing;
                    target.Source = new();
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Constructed<int>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<byte>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<short>))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<long>))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Direct named binding targets register their exact runtime type without claiming indirect receivers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectNamedBindingTargetsAreRegistered()
    {
        const int ExpectedSplitCount = 2;
        var result = Generate("""
            using System.Windows;
            using System.Windows.Data;
            public class Target : FrameworkElement { }
            public class Derived : Target { }
            public class DependencyTarget : FrameworkElement { }
            public class HiddenTarget : FrameworkElement { public new void SetBinding(string name, Binding binding) { } }
            public class Consumer
            {
                public void Build(FrameworkElement indirect)
                {
                    (new Target()).SetBinding("Name", new Binding());
                    new Derived().SetTemplateBinding("Name", new Binding());
                    new DependencyTarget().SetBinding(new DependencyProperty(), new Binding());
                    new HiddenTarget().SetBinding("Name", new Binding());
                    indirect.SetBinding("Name", new Binding());
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("RegisterPropertyLookup(typeof(global::Target))").Length).IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Split("RegisterPropertyLookup(typeof(global::Derived))").Length).IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::DependencyTarget))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::HiddenTarget))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A named local initialized by construction registers the constructed type, including when later reassigned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructedLocalNamedBindingTargetsAreRegistered()
    {
        var result = Generate("""
            using System.Windows;
            using System.Windows.Data;
            public class InitialTarget : FrameworkElement { }
            public class ReplacementTarget : FrameworkElement { }
            public class UnusedTarget : FrameworkElement { }
            public class Consumer
            {
                public void Build(FrameworkElement indirect)
                {
                    FrameworkElement target = (new InitialTarget());
                    target.SetBinding("Name", new Binding());
                    target = new ReplacementTarget();
                    target.SetBinding("Name", new Binding());
                    var unused = new UnusedTarget();
                    indirect.SetBinding("Name", new Binding());
                    System.GC.KeepAlive(unused);
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::InitialTarget))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::ReplacementTarget))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::UnusedTarget))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Unnameable direct targets request explicit registration instead of emitting invalid types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnnameableDirectNamedTargetsAreDiagnosed()
    {
        var result = Generate("""
            using System.Windows;
            using System.Windows.Data;
            public class GenericTarget<T> : FrameworkElement { }
            public class Consumer<T>
            {
                private class Hidden : FrameworkElement { }
                public void Build()
                {
                    new Hidden().SetBinding("Name", new Binding());
                    new GenericTarget<T>().SetBinding("Name", new Binding());
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic &&
            diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("Hidden", StringComparison.Ordinal))).IsTrue();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic &&
            diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("GenericTarget", StringComparison.Ordinal))).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::GenericTarget<T>))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>An extern-only assembly cannot be named using the generated global alias.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExternOnlyBindingSourceDoesNotEmitInvalidGlobalReference()
    {
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        var external = CSharpCompilation.Create(
            "AliasedBindingSources",
            [CSharpSyntaxTree.ParseText("public sealed class AliasedCollection : System.Collections.Generic.List<int> { }")],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        await using var stream = new MemoryStream();
        if (!external.Emit(stream).Success)
        {
            throw new InvalidOperationException("The aliased test assembly did not compile.");
        }

        await using var secondStream = new MemoryStream();
        if (!external.WithAssemblyName("AnotherBindingSources").Emit(secondStream).Success)
        {
            throw new InvalidOperationException("The second aliased test assembly did not compile.");
        }

        var reference = MetadataReference.CreateFromImage(stream.ToArray(), new(aliases: ["only"]));
        var result = Generate(AliasedConsumerSource, reference);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(AliasedRegistration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
        var diagnostic = Array.Find(result.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic)!;
        var diagnosticText = await diagnostic.Location.SourceTree!.GetTextAsync();
        await Assert.That(diagnosticText.ToString(diagnostic.Location.SourceSpan)).IsEqualTo("new only::AliasedCollection()");
        await VerifyGlobalAlias(stream.ToArray(), secondStream.ToArray());

        var namespaced = CSharpCompilation.Create(
            "NamespacedBindingSources",
            [CSharpSyntaxTree.ParseText("namespace Collision { public sealed class Items : System.Collections.Generic.List<int> { } }")],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        await using var namespacedStream = new MemoryStream();
        if (!namespaced.Emit(namespacedStream).Success)
        {
            throw new InvalidOperationException("The namespaced test assembly did not compile.");
        }

        await VerifyNamespaceCollision(namespacedStream.ToArray());
    }

    /// <summary>Open generic arguments must produce guidance rather than invalid assembly-level references.</summary>
    /// <param name="argument">The nested open generic argument syntax.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("System.Collections.Generic.List<T>")]
    [Arguments("T[]")]
    [Arguments("System.Collections.Generic.List<T[]>")]
    public async Task OpenOwnerArgumentsRequireExplicitRegistration(string argument)
    {
        var source = $$"""
            public class Owner<T> : System.Windows.DependencyObject { }
            public class Derived<T> : Owner<{{argument}}> { }
            """;
        var result = Generate(source);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
        await Assert.That(result.Source.Contains("typeof(global::Owner<", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("typeof(global::Derived<", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("typeof(global::System.Windows.DependencyObject)", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Closed nested generic arguments remain eligible for automatic registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClosedOwnerArgumentIsRegistered()
    {
        var result = Generate("""
            public class Owner<T> : System.Windows.DependencyObject { }
            public class Derived : Owner<System.Collections.Generic.List<int[]>> { }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("typeof(global::Owner<global::System.Collections.Generic.List<int[]>>)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("typeof(global::Derived)", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Dynamic owner and converter arguments are emitted using their runtime identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicOwnerAndConverterUseRuntimeTypes()
    {
        const int ExpectedSplitCount = 2;
        var result = Generate("""
            public class Owner<T> : System.Windows.DependencyObject { }
            public class Derived : Owner<dynamic> { }
            public class Other : Owner<object> { }
            public class Consumer
            {
                public External.GenericValue<dynamic> First { get; set; }
                public External.GenericValue<object> Second { get; set; }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("RegisterInitializer(typeof(global::Owner<object>))").Length).IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Split("RuntimeTypeRegistration<global::External.GenericValue<object>>.RegisterConverter()").Length).IsEqualTo(ExpectedSplitCount);
    }

    /// <summary>Dynamic is publicly visible as object when inspecting external collection add methods.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicCollectionArgumentsUseRuntimeVisibility()
    {
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        var external = CSharpCompilation.Create(
            "ExternalVisibility",
            [CSharpSyntaxTree.ParseText("""
                [assembly: System.Runtime.CompilerServices.InternalsVisibleTo("GeneratorConsumer")]
                namespace Keys;
                public enum Choice { First }
                public sealed class Dictionary<T> : System.Collections.IEnumerable
                {
                    internal void Add(Choice key, object value) { }
                    public System.Collections.IEnumerator GetEnumerator() => null!;
                }
                """)],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        await using var stream = new MemoryStream();
        if (!external.Emit(stream).Success)
        {
            throw new InvalidOperationException("The external visibility fixture did not compile.");
        }

        var reference = MetadataReference.CreateFromImage(stream.ToArray());
        var dynamicArgument = Generate("public class Consumer { public Keys.Dictionary<dynamic> Value = new(); }", reference);
        var hiddenArgument = Generate("internal class Hidden { } public class Consumer { internal Keys.Dictionary<Hidden> Value = new(); }", reference);
        await Assert.That(dynamicArgument.Errors).IsEqualTo(string.Empty);
        await Assert.That(hiddenArgument.Errors).IsEqualTo(string.Empty);
        await Assert.That(dynamicArgument.Source.Contains("RuntimeTypeRegistration<global::Keys.Choice>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(hiddenArgument.Source.Contains("RuntimeTypeRegistration<global::Keys.Choice>", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Aliased converter targets must not produce invalid or incorrectly bound global names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AliasedConvertersPreserveTypeIdentity()
    {
        const string Registration = "RuntimeTypeRegistration<global::Choice>";
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        var contracts = CSharpCompilation.Create("GeneratorContracts", [CSharpSyntaxTree.ParseText(Contracts)], references, new(OutputKind.DynamicallyLinkedLibrary));
        await using var contractImage = new MemoryStream();
        if (!contracts.Emit(contractImage).Success)
        {
            throw new InvalidOperationException("The test contracts did not compile.");
        }

        references.Add(MetadataReference.CreateFromImage(contractImage.ToArray()));
        var external = CSharpCompilation.Create(
            "AliasedConverters",
            [CSharpSyntaxTree.ParseText("public enum Choice { First } public enum RpfRegistrationIdentityProbe { First } public class AliasedOwner : System.Windows.DependencyObject { }")],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        await using var image = new MemoryStream();
        if (!external.Emit(image).Success)
        {
            throw new InvalidOperationException("The aliased test assembly did not compile.");
        }

        const string Consumer = "extern alias only; public class Consumer { public only::Choice Value; }";
        var aliasOnly = Generate(Consumer, MetadataReference.CreateFromImage(image.ToArray(), new(aliases: ["only"])));
        await Assert.That(aliasOnly.Errors).IsEqualTo(string.Empty);
        await Assert.That(aliasOnly.Source.Contains(Registration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(aliasOnly.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
        var diagnostic = Array.Find(aliasOnly.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic)!;
        await Assert.That(diagnostic.Location.IsInSource).IsTrue();
        await Assert.That((await diagnostic.Location.SourceTree!.GetTextAsync()).ToString(diagnostic.Location.SourceSpan)).IsEqualTo("Consumer");

        var owner = Generate("extern alias only; public class Derived : only::AliasedOwner { }", MetadataReference.CreateFromImage(image.ToArray(), new(aliases: ["only"])));
        await Assert.That(owner.Errors).IsEqualTo(string.Empty);
        await Assert.That(owner.Source.Contains("RegisterInitializer(typeof(global::AliasedOwner))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(owner.Source.Contains("RegisterInitializer(typeof(global::Derived))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(Array.Exists(owner.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic && item.Location.IsInSource)).IsTrue();

        var reference = MetadataReference.CreateFromImage(image.ToArray(), new(aliases: [GlobalAlias, "only"]));
        var unique = Generate(Consumer, reference);
        await Assert.That(unique.Errors).IsEqualTo(string.Empty);
        await Assert.That(unique.Source.Contains(Registration, StringComparison.Ordinal)).IsTrue();
        var probeCollision = Generate("public class Consumer { public RpfRegistrationIdentityProbe Value; }", reference);
        await Assert.That(probeCollision.Errors).IsEqualTo(string.Empty);
        await Assert.That(probeCollision.Source.Contains("RuntimeTypeRegistration<global::RpfRegistrationIdentityProbe>", StringComparison.Ordinal)).IsTrue();
        var fileLocal = Generate("extern alias only; file class Choice { } public class Consumer { public only::Choice Value; }", reference);
        await Assert.That(fileLocal.Errors).IsEqualTo(string.Empty);
        await Assert.That(fileLocal.Source.Contains(Registration, StringComparison.Ordinal)).IsTrue();
        await VerifyProbePathCollision(reference);
        var collision = Generate("extern alias only; public class Choice { } public class Consumer { public only::Choice Value; }", reference);
        await Assert.That(collision.Errors).IsEqualTo(string.Empty);
        await Assert.That(collision.Source.Contains(Registration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(collision.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();

        await VerifyReusedSourceTree(references);
    }

    /// <summary>Dictionary keys nested in declared collection shapes retain their converter registration.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DictionaryKeyTypesAreRegistered()
    {
        var result = Generate("""
            public class Consumer
            {
                public System.Collections.Generic.List<System.Collections.Generic.Dictionary<External.ConvertedValue, string>> Values { get; set; } = new();
                public System.Collections.Generic.IDictionary<External.Choice, int> Choices = null!;
                public System.Collections.Generic.Dictionary<External.GenericValue<int>, int>[] Generic = null!;
                public Outer<System.Collections.Generic.Dictionary<External.StaticFieldValue, int>>.Nested Inner = null!;
            }
            public class Outer<T> { public class Nested { } }
            public class CustomBase : System.Collections.IEnumerable
            {
                public void Add(External.ParsedValue key, object value) { }
                public System.Collections.IEnumerator GetEnumerator() => null!;
            }
            public class Custom : CustomBase { }
            public class Inherited : System.Collections.Generic.Dictionary<External.PropertyValue, int> { }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.ConvertedValue>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(ChoiceRegistration, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.GenericValue<int>>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.ParsedValue>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.PropertyValue>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.StaticFieldValue>", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A single dictionary interface takes precedence over unrelated concrete add overloads.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SingleDictionaryInterfaceDoesNotRegisterOtherAddKeys()
    {
        var result = Generate("""
            public class DictionaryWithOverload : System.Collections.Generic.Dictionary<External.ConvertedValue, int>
            {
                public void Add(External.Choice key, object value) { }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.ConvertedValue>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(ChoiceRegistration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A collection interface takes precedence over a dictionary-shaped add overload.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CollectionInterfaceDoesNotRegisterAddOverloadKey()
    {
        var result = Generate("""
            public class ListWithOverload : System.Collections.Generic.List<string>
            {
                public void Add(External.Choice key, object value) { }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(ChoiceRegistration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A nongeneric dictionary takes precedence over a collection interface.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NongenericDictionaryStillDiscoversConcreteAddKey()
    {
        var result = Generate("""
            public class Mixed : System.Collections.ArrayList, System.Collections.IDictionary
            {
                object System.Collections.IDictionary.this[object key] { get => null!; set { } }
                System.Collections.ICollection System.Collections.IDictionary.Keys => null!;
                System.Collections.ICollection System.Collections.IDictionary.Values => null!;
                bool System.Collections.IDictionary.IsFixedSize => false;
                bool System.Collections.IDictionary.IsReadOnly => false;
                void System.Collections.IDictionary.Add(object key, object value) { }
                bool System.Collections.IDictionary.Contains(object key) => false;
                System.Collections.IDictionaryEnumerator System.Collections.IDictionary.GetEnumerator() => null!;
                void System.Collections.IDictionary.Remove(object key) { }
                public void Add(External.Choice key, object value) { }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(ChoiceRegistration, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Open dictionary keys are not emitted as invalid assembly-level generic registrations.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OpenDictionaryKeyDoesNotEmitInvalidRegistration()
    {
        var result = Generate("""
            public class Consumer<T>
            {
                public System.Collections.Generic.Dictionary<External.GenericValue<T>, int> Values = new();
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.GenericValue<T>>", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Dictionary discovery does not recursively expand generic add signatures.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RecursiveGenericAddSignaturesTerminate()
    {
        var result = Generate("""
            public class Expanding<T> : System.Collections.IEnumerable
            {
                public static Expanding<T> Parse(string text) => new();
                public void Add(Expanding<System.Collections.Generic.List<T>> key, object value) { }
                public System.Collections.IEnumerator GetEnumerator() => null!;
            }
            public class Consumer { public Expanding<int> Value = new(); }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::Expanding<global::System.Collections.Generic.List<int>>>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("global::System.Collections.Generic.List<global::System.Collections.Generic.List<int>>", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Method visibility follows the XAML reflector's public-type rules.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DictionaryAddVisibilityMatchesCollectionType()
    {
        var result = Generate("""
            public class PublicCollection : System.Collections.IEnumerable
            {
                internal void Add(External.FieldValue key, object value) { }
                public System.Collections.IEnumerator GetEnumerator() => null!;
            }
            internal class InternalCollection : System.Collections.IEnumerable
            {
                internal void Add(External.ParsedValue key, object value) { }
                public System.Collections.IEnumerator GetEnumerator() => null!;
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.FieldValue>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.ParsedValue>", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A plain public Parse method must preserve a conversion type without a converter attribute.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlainParseTypeIsRegistered()
    {
        var result = Generate("""
            public readonly struct ParsedValue
            {
                public static ParsedValue Parse(string text) => default;
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("global::RPF.RuntimeTypeRegistration<global::ParsedValue>.RegisterConverter();", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Nullable external member types preserve the underlying conversion target, including closed generic types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullableMembersRegisterExternalUnderlyingConversionTypes()
    {
        var result = Generate("""
            public class Consumer
            {
                public External.Choice? Choice { get; set; }
                public External.ConvertedValue? Converted;
                public External.ParsedValue? Parsed { get; set; }
                public External.GenericValue<int>? Generic { get; set; }
                public External.Choice? Duplicate;
                public External.OrdinaryValue? Ordinary { get; set; }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.Choice>.RegisterConverter();", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.ConvertedValue>.RegisterConverter();", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.ParsedValue>.RegisterConverter();", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.GenericValue<int>>.RegisterConverter();", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.OrdinaryValue>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.IndexOf(ChoiceRegistration, StringComparison.Ordinal))
            .IsEqualTo(result.Source.LastIndexOf(ChoiceRegistration, StringComparison.Ordinal));
    }

    /// <summary>Open generic nullable members do not produce unusable assembly-level registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullableOpenGenericConversionTargetDoesNotEmitInvalidRegistration()
    {
        var result = Generate("""
            public class Consumer<T>
            {
                public External.GenericValue<T>? Value { get; set; }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.GenericValue<T>>", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Framework identity fields retain their owner without adding unrelated conversion registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StaticFrameworkIdentityFieldsAreNotConversionTargets()
    {
        var result = Generate("""
            public class Owner
            {
                public static System.Windows.DependencyProperty Property = new();
                public static System.Windows.DependencyPropertyKey Key = new();
                public static System.Windows.RoutedEvent Event = new();
                public External.FieldValue Field = new();
                public static External.StaticFieldValue StaticField = new();
                public External.PropertyValue Value { get; set; } = new();
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterInitializer(typeof(global::Owner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::System.Windows.DependencyProperty>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::System.Windows.DependencyPropertyKey>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::System.Windows.RoutedEvent>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.FieldValue>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.StaticFieldValue>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::External.PropertyValue>", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Framework identity types used as instance values or properties remain conversion targets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameworkIdentityInstanceMembersRemainConversionTargets()
    {
        var result = Generate("""
            public class Consumer
            {
                public System.Windows.DependencyProperty Field = new();
                public System.Windows.RoutedEvent Value { get; set; } = new();
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::System.Windows.DependencyProperty>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::System.Windows.RoutedEvent>", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Ref-like parsing types cannot be boxed or supplied to converter registration and must not break compilation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RefLikeParseTypeReportsUnsupportedConversionWithoutInvalidCode()
    {
        var result = Generate("""
            public ref struct StackParsed
            {
                public static StackParsed Parse(string text) => default;
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == "RPFAOT002")).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::StackParsed>", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Framework namespace names are registered independently of property or converter metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkTypeNamesAreGeneratedOnlyForSupportedNamespaces()
    {
        var result = Generate(
            """
            [assembly: System.Windows.Markup.XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Controls")]
            namespace System.Windows.Controls
            {
                public class PlainOwner { }
                public delegate void PlainCallback();
                public class OpenOwner<T> { }
                public class Container { private class Hidden { } }
            }
            namespace System.Windows.Other { public class OtherOwner { } }
            """,
            assemblyName: "PresentationFramework");

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::System.Windows.Controls.PlainOwner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::System.Windows.Controls.PlainCallback))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::System.Windows.Controls.OpenOwner", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("Type.GetType(\"System.Windows.Controls.Container+Hidden\", throwOnError: true)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::System.Windows.Other.OtherOwner))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A consumer path matching the probe path must not affect generated scope.</summary>
    /// <param name="reference">The external assembly reference.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyProbePathCollision(MetadataReference reference)
    {
        var probePath = CSharpSyntaxTree.ParseText("file class Choice { }", path: "RpfRuntimeIdentityProbe.g.cs");
        var result = Generate("extern alias only; public class Consumer { public only::Choice Value; }", reference, additionalTree: probePath);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::Choice>", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Distinct assemblies may refer to declarations from the same syntax tree.</summary>
    /// <param name="references">Platform and contract references.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyReusedSourceTree(List<MetadataReference> references)
    {
        var sharedTree = CSharpSyntaxTree.ParseText("public enum SharedChoice { First }");
        var sharedExternal = CSharpCompilation.Create("SharedExternal", [sharedTree], references, new(OutputKind.DynamicallyLinkedLibrary));
        var reusedTree = Generate(
            "extern alias only; public class Consumer { public only::SharedChoice Value; }",
            sharedExternal.ToMetadataReference(aliases: [GlobalAlias, "only"]),
            additionalTree: sharedTree);
        await Assert.That(reusedTree.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(reusedTree.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic && item.Location.IsInSource)).IsTrue();
    }

    /// <summary>Checks both unambiguous and conflicting global names for an aliased assembly.</summary>
    /// <param name="image">The external test assembly.</param>
    /// <param name="secondImage">A second assembly with the same metadata name.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyGlobalAlias(byte[] image, byte[] secondImage)
    {
        var globalReference = MetadataReference.CreateFromImage(image, new(aliases: [GlobalAlias, "only"]));
        var unique = Generate(AliasedConsumerSource, globalReference);
        await Assert.That(unique.Errors).IsEqualTo(string.Empty);
        await Assert.That(unique.Source.Contains(AliasedRegistration, StringComparison.Ordinal)).IsTrue();

        var collision = Generate(
            """
            extern alias only;
            public sealed class AliasedCollection : System.Collections.Generic.List<int> { }
            public class Consumer
            {
                public void Build()
                {
                    _ = new System.Windows.Data.Binding { Source = new only::AliasedCollection() };
                    _ = new System.Windows.Data.Binding { Source = new System.Collections.Generic.List<only::AliasedCollection>() };
                }
            }
            """,
            globalReference);
        await Assert.That(collision.Errors).IsEqualTo(string.Empty);
        await Assert.That(collision.Source.Contains(AliasedRegistration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(collision.Source.Contains("RegisterPropertyLookup(typeof(global::System.Collections.Generic.List<global::AliasedCollection>))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(collision.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic)).IsTrue();

        var ambiguous = Generate(AliasedConsumerSource, globalReference, MetadataReference.CreateFromImage(secondImage));
        await Assert.That(ambiguous.Errors).IsEqualTo(string.Empty);
        await Assert.That(ambiguous.Source.Contains(AliasedRegistration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(ambiguous.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }

    /// <summary>A local type must not shadow an external namespace in generated source.</summary>
    /// <param name="image">The namespaced external assembly.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyNamespaceCollision(byte[] image)
    {
        var reference = MetadataReference.CreateFromImage(image, new(aliases: [GlobalAlias, "only"]));
        var result = Generate(
            """
            extern alias only;
            public class Collision { }
            public class Consumer
            {
                public object Build() => new System.Windows.Data.Binding { Source = new only::Collision.Items() };
            }
            """,
            reference);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterPropertyLookup(typeof(global::Collision.Items))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }

    /// <summary>Runs the production generator and compiles its complete output against minimal contracts.</summary>
    /// <param name="source">The application declarations.</param>
    /// <param name="additionalReference">An optional aliased external assembly.</param>
    /// <param name="secondReference">An optional second external assembly.</param>
    /// <param name="additionalTree">An optional source tree reused by an external compilation.</param>
    /// <param name="assemblyName">An optional assembly identity for framework-specific generation.</param>
    /// <param name="contractSource">Optional standalone framework contracts.</param>
    /// <param name="allowUnsafe">Whether the consumer compilation permits unsafe code.</param>
    /// <returns>The generated source, diagnostics and compilation errors.</returns>
    private static (string Source, Diagnostic[] Diagnostics, string Errors) Generate(
        string source,
        MetadataReference? additionalReference = null,
        MetadataReference? secondReference = null,
        SyntaxTree? additionalTree = null,
        string? assemblyName = null,
        string? contractSource = null,
        bool allowUnsafe = false)
    {
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        references.Add(CreateContractsReference(contractSource ?? Contracts, references));
        AddReference(references, additionalReference);
        AddReference(references, secondReference);

        List<SyntaxTree> treesToCompile = additionalTree is null ? [CSharpSyntaxTree.ParseText(source)] : [CSharpSyntaxTree.ParseText(source), additionalTree];

        var compilation = CSharpCompilation.Create(
            assemblyName ?? "GeneratorConsumer",
            treesToCompile,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithAllowUnsafe(allowUnsafe));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new RuntimeRegistrationGenerator().AsSourceGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        List<string> trees = [];
        foreach (var tree in driver.GetRunResult().GeneratedTrees)
        {
            trees.Add(tree.ToString());
        }

        List<string> errorMessages = [];
        foreach (var diagnostic in output.GetDiagnostics())
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                errorMessages.Add(diagnostic.ToString());
            }
        }

        foreach (var diagnostic in diagnostics)
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                errorMessages.Add(diagnostic.ToString());
            }
        }

        var generated = string.Join(Environment.NewLine, trees);
        var errors = string.Join(Environment.NewLine, errorMessages);
        return (generated, diagnostics.ToArray(), errors);
    }

    /// <summary>Compiles the selected minimal framework contracts for generator tests.</summary>
    /// <param name="source">The contract declarations.</param>
    /// <param name="references">The platform references.</param>
    /// <returns>A metadata reference to the contracts.</returns>
    private static PortableExecutableReference CreateContractsReference(string source, List<MetadataReference> references)
    {
        var contracts = CSharpCompilation.Create(
            "GeneratorContracts",
            [CSharpSyntaxTree.ParseText(source)],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var result = contracts.Emit(stream);
        if (!result.Success)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
        }

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    /// <summary>Adds an optional reference to the consumer compilation.</summary>
    /// <param name="references">The consumer references.</param>
    /// <param name="reference">The optional reference.</param>
    private static void AddReference(List<MetadataReference> references, MetadataReference? reference)
    {
        if (reference is null)
        {
            return;
        }

        references.Add(reference);
    }
}

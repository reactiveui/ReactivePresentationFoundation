// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Markup;
using RPF;
using First = RPF.Presentation.Tests.PropertyPathNamespaceA;
using Second = RPF.Presentation.Tests.PropertyPathNamespaceB;

[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "RPF.Presentation.Tests.PropertyPathNamespaceA")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "RPF.Presentation.Tests.PropertyPathNamespaceB")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "")]

namespace RPF.Presentation.Tests;

/// <summary>Checks context-free property path resolution through presentation namespace mappings.</summary>
[NotInParallel]
public sealed class PropertyPathDefaultNamespaceTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>Searches mapped namespaces in order and prefers an exact name over an extension suffix.</summary>
    /// <param name="reflectionEnabled">Whether to permit reflection discovery.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task MappedTypesResolveInOrder(bool reflectionEnabled)
    {
        RegisterFixtures();
        _ = new First.PathNamespaceInternal();
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, reflectionEnabled);
        try
        {
            await AssertAccessor("(PathNamespaceFirstOnly.Value)", First.PathNamespaceFirstOnly.ValueProperty);
            await AssertAccessor("(PathNamespaceSecondOnly.Value)", Second.PathNamespaceSecondOnly.ValueProperty);
            await AssertAccessor("(PathNamespaceDuplicate.Value)", First.PathNamespaceDuplicate.ValueProperty);
            await AssertAccessor("(PathNamespaceExact.Value)", Second.PathNamespaceExact.ValueProperty);
            await AssertAccessor("(PathNamespaceInternal.Value)", First.PathNamespaceInternal.ValueProperty);
            await AssertAccessor("(PathNamespaceGlobal.Value)", PathNamespaceGlobal.ValueProperty);
            var privateNested = (PropertyPath)new PropertyPathConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "(PathNamespaceNested+Hidden.Value)")!;
            await Assert.That(privateNested.Path).IsEqualTo("(PathNamespaceNested+Hidden.Value)");
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An explicitly supplied type resolver takes precedence over default mappings.</summary>
    /// <param name="reflectionEnabled">Whether to permit reflection discovery.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ContextResolverTakesPrecedence(bool reflectionEnabled)
    {
        RegisterFixtures();
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, reflectionEnabled);
        try
        {
            var path = (PropertyPath)new PropertyPathConverter().ConvertFrom(new ResolverContext(), CultureInfo.InvariantCulture, "(PathNamespaceDuplicate.Value)")!;
            await Assert.That(path.Path).IsEqualTo("(0)");
            await Assert.That(path.PathParameters[0]).IsEqualTo(Second.PathNamespaceDuplicate.ValueProperty);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Registers the fixture types and metadata needed by registered-only lookup.</summary>
    private static void RegisterFixtures()
    {
        Register(typeof(First.PathNamespaceFirstOnly));
        Register(typeof(Second.PathNamespaceSecondOnly));
        Register(typeof(First.PathNamespaceDuplicate));
        Register(typeof(Second.PathNamespaceDuplicate));
        Register(typeof(First.PathNamespaceExactExtension));
        Register(typeof(Second.PathNamespaceExact));
        Register(typeof(First.PathNamespaceInternal));
        Register(typeof(PathNamespaceGlobal));
        RuntimeTypeRegistry.RegisterTypeName(Type.GetType("RPF.Presentation.Tests.PropertyPathNamespaceA.PathNamespaceNested+Hidden", throwOnError: true)!);
        Register(typeof(Second.PathNamespaceNested.Hidden));
    }

    /// <summary>Registers one owner name, initializer and property metadata.</summary>
    /// <param name="owner">The owner type.</param>
    private static void Register(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors |
            DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] Type owner)
    {
        RuntimeTypeRegistry.RegisterTypeName(owner);
        RuntimeTypeRegistry.RegisterInitializer(owner);
        RuntimeTypeRegistry.RegisterPropertyLookup(owner);
    }

    /// <summary>Checks the normalized path and its dependency property identity.</summary>
    /// <param name="text">The source property path.</param>
    /// <param name="expected">The expected dependency property.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertAccessor(string text, DependencyProperty expected)
    {
        var path = (PropertyPath)new PropertyPathConverter().ConvertFrom(null, CultureInfo.InvariantCulture, text)!;
        await Assert.That(path.Path).IsEqualTo("(0)");
        await Assert.That(path.PathParameters[0]).IsEqualTo(expected);
    }

    /// <summary>Resolves the duplicate fixture to the later namespace.</summary>
    private sealed class ResolverContext : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName) => qualifiedTypeName == "PathNamespaceDuplicate" ? typeof(Second.PathNamespaceDuplicate) : null!;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}

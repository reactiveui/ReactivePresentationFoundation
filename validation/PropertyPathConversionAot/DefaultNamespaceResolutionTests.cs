// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup;

[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "RPF.Validation.PathNames.First")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "RPF.Validation.PathNames.Second")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "")]

namespace RPF.Validation;

/// <summary>Checks presentation namespace resolution using registered runtime names.</summary>
[NotInParallel]
public sealed class DefaultNamespaceResolutionTests
{
    /// <summary>The application switch controlling reflection fallback.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>Resolves the global namespace in this isolated process without affecting legacy mapper scans.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GlobalNamespaceUsesRegisteredNames()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            RuntimeTypeRegistry.RegisterTypeName(typeof(PathNamespaceGlobal));
            var assemblies = new[] { typeof(DefaultNamespaceResolutionTests).Assembly };
            await Assert.That(PropertyPathDefaultTypeResolver.Resolve(nameof(PathNamespaceGlobal), assemblies)).IsEqualTo(typeof(PathNamespaceGlobal));
            await Assert.That(new PathNamespaceGlobal().Value).IsEqualTo(nameof(PathNamespaceGlobal));
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Mapped namespaces use declaration order, with exact names before extension names.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredNamesHonorMappingOrderAndExactPrecedence()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            RuntimeTypeRegistry.RegisterTypeName(typeof(PathNames.First.Duplicate));
            RuntimeTypeRegistry.RegisterTypeName(typeof(PathNames.Second.Duplicate));
            RuntimeTypeRegistry.RegisterTypeName(typeof(PathNames.First.SampleExtension));
            RuntimeTypeRegistry.RegisterTypeName(typeof(PathNames.Second.Sample));
            var assemblies = new[] { typeof(DefaultNamespaceResolutionTests).Assembly };

            await Assert.That(PropertyPathDefaultTypeResolver.Resolve("Duplicate", assemblies)).IsEqualTo(typeof(PathNames.First.Duplicate));
            await Assert.That(PropertyPathDefaultTypeResolver.Resolve("Sample", assemblies)).IsEqualTo(typeof(PathNames.Second.Sample));
            await Assert.That(PropertyPathDefaultTypeResolver.Resolve("SampleExtension", assemblies)).IsEqualTo(typeof(PathNames.First.SampleExtension));
            await Assert.That(PropertyPathDefaultTypeResolver.Resolve("prefix:Sample", assemblies)).IsNull();
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A new registration is visible after an earlier miss.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LaterRegistrationIsVisible()
    {
        var previousSwitch = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var assemblies = new[] { typeof(DefaultNamespaceResolutionTests).Assembly };
            var previous = PropertyPathDefaultTypeResolver.Resolve("LateName", assemblies);
            RuntimeTypeRegistry.RegisterTypeName(typeof(PathNames.First.LateName));
            var current = PropertyPathDefaultTypeResolver.Resolve("LateName", assemblies);

            await Assert.That(previous).IsNull();
            await Assert.That(current).IsEqualTo(typeof(PathNames.First.LateName));
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previousSwitch);
        }
    }

    /// <summary>A same-module literal resolves an obsolete type without a source reference.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LiteralLookupRetainsObsoleteType()
    {
        const string name = "RPF.Validation.PathNames.First.ObsoleteNamedFixture";
        var type = Type.GetType(name, throwOnError: true)!;
        await Assert.That(type.FullName).IsEqualTo(name);
        await Assert.That(type.Module).IsEqualTo(typeof(DefaultNamespaceResolutionTests).Module);
    }

    /// <summary>A protected nested type remains available by its CLR metadata name.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ProtectedNestedNameCanBeRegistered()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var type = Type.GetType("RPF.Validation.PathNames.First.NestedContainer+ProtectedName", throwOnError: true)!;
            RuntimeTypeRegistry.RegisterTypeName(type);
            var assemblies = new[] { typeof(DefaultNamespaceResolutionTests).Assembly };
            await Assert.That(PropertyPathDefaultTypeResolver.Resolve("NestedContainer+ProtectedName", assemblies)).IsEqualTo(type);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A private first match prevents a later public exact match from winning.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PrivateFirstMatchBlocksLaterPublicType()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var hidden = Type.GetType("RPF.Validation.PathNames.First.NestedContainer+Hidden", throwOnError: true)!;
            RuntimeTypeRegistry.RegisterTypeName(hidden);
            RuntimeTypeRegistry.RegisterTypeName(typeof(PathNames.Second.NestedContainer.Hidden));
            var assemblies = new[] { typeof(DefaultNamespaceResolutionTests).Assembly };
            await Assert.That(PropertyPathDefaultTypeResolver.Resolve("NestedContainer+Hidden", assemblies)).IsNull();
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }
}

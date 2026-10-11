// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Inspects actual compiled ambient and initialization attribute declarations.</summary>
public sealed class FrameworkAmbientMetadataTests
{
    /// <summary>The single constructor or attribute declaration expected by the reference.</summary>
    private const int SingleDeclaration = 1;

    /// <summary>The actual public reference AttributeTargets mask.</summary>
    private const int AmbientTargets = 196;

    /// <summary>The parameterless public constructor has no arguments.</summary>
    private const int NoParameters = 0;

    /// <summary>The actual AmbientAttribute type exposes its usable constructor and precise usage.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AmbientAttributeHasActualPublicConstructorAndReferenceUsage()
    {
        var type = typeof(AmbientAttribute);
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        var constructor = type.GetConstructor(Type.EmptyTypes) ?? throw new InvalidOperationException("The public parameterless AmbientAttribute constructor is missing.");
        var instance = constructor.Invoke(null);
        var declarations = type.GetCustomAttributes(typeof(AttributeUsageAttribute), inherit: false);
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>(inherit: false) ?? throw new InvalidOperationException("AmbientAttribute has no declared AttributeUsage metadata.");
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(Attribute));
        await Assert.That(constructors.Length).IsEqualTo(SingleDeclaration);
        await Assert.That(constructor.GetParameters().Length).IsEqualTo(NoParameters);
        await Assert.That(instance).IsTypeOf<AmbientAttribute>();
        await Assert.That(declarations.Length).IsEqualTo(SingleDeclaration);
        await Assert.That((int)usage.ValidOn).IsEqualTo(AmbientTargets);
        await Assert.That(usage.Inherited).IsTrue();
        await Assert.That(usage.AllowMultiple).IsFalse();
    }

    /// <summary>Resources and Initialized carry genuine typed attributes with the decoded reference state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameworkResourcesAndInitializedExposeActualReferenceAttributes()
    {
        const BindingFlags DeclaredPublicInstance = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var resources = typeof(FrameworkElement).GetProperty(nameof(FrameworkElement.Resources), DeclaredPublicInstance)
            ?? throw new InvalidOperationException("The declared public Resources property is missing.");
        var initialized = typeof(FrameworkElement).GetEvent(nameof(FrameworkElement.Initialized), DeclaredPublicInstance)
            ?? throw new InvalidOperationException("The declared public Initialized event is missing.");
        var ambient = resources.GetCustomAttribute<AmbientAttribute>(inherit: false);
        var browsing = initialized.GetCustomAttribute<EditorBrowsableAttribute>(inherit: false)
            ?? throw new InvalidOperationException("Initialized has no declared EditorBrowsable attribute.");
        await Assert.That(ambient).IsTypeOf<AmbientAttribute>();
        await Assert.That(resources.GetCustomAttributes(typeof(AmbientAttribute), inherit: false).Length).IsEqualTo(SingleDeclaration);
        await Assert.That(initialized.GetCustomAttributes(typeof(EditorBrowsableAttribute), inherit: false).Length).IsEqualTo(SingleDeclaration);
        await Assert.That(browsing.State).IsEqualTo(EditorBrowsableState.Advanced);
        await Assert.That(initialized.EventHandlerType).IsEqualTo(typeof(EventHandler));
    }
}

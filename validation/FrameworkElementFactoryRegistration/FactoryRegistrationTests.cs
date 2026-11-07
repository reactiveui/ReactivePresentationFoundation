// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using RPF;

namespace RPF.FrameworkElementFactoryRegistration.Tests;

/// <summary>Exercises registered factory constructors through real templates.</summary>
public sealed class FactoryRegistrationTests
{
    /// <summary>Directly named factory types are registered by the generator before template loading.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedRegistrationCreatesTemplate()
    {
        var template = new DataTemplate { VisualTree = new(typeof(GeneratedElement)) };
        template.Seal();
        await Assert.That(template.LoadContent()).IsTypeOf<GeneratedElement>();
    }

    /// <summary>Generated registrations also support Grid definition children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedGridDefinitionsAreAttached()
    {
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(new(typeof(ColumnDefinition)));
        root.AppendChild(new(typeof(RowDefinition)));
        var template = new DataTemplate { VisualTree = root };
        template.Seal();
        var grid = (Grid)template.LoadContent();
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(1);
        await Assert.That(grid.RowDefinitions.Count).IsEqualTo(1);
    }

    /// <summary>Each node uses its own registered constructor and creates a fresh tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredTreeCreatesFreshElements()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(Border));
        FrameworkElementFactoryTypeRegistry.Register(typeof(Element));
        var root = new FrameworkElementFactory(typeof(Border));
        root.AppendChild(new(typeof(Element)));
        var template = new DataTemplate { VisualTree = root };
        template.Seal();
        var first = (Border)template.LoadContent();
        var second = (Border)template.LoadContent();
        await Assert.That(first.Child).IsTypeOf<Element>();
        await Assert.That(second.Child).IsTypeOf<Element>();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first.Child, second.Child)).IsFalse();
    }

    /// <summary>A missing registration can be supplied and the template retried.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingRegistrationCanBeAdded()
    {
        var lateType = typeof(LateElement);
        var template = new DataTemplate { VisualTree = new(lateType) };
        template.Seal();
        await Assert.That(() => template.LoadContent()).ThrowsExactly<InvalidOperationException>();
        FrameworkElementFactoryTypeRegistry.Register(typeof(LateElement));
        await Assert.That(template.LoadContent()).IsTypeOf<LateElement>();
    }

    /// <summary>Activator constructor exceptions retain their standard wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorFailuresRetainActivatorSemantics()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(ThrowingElement));
        FrameworkElementFactoryTypeRegistry.Register(typeof(NoDefaultElement));
        var throwing = new DataTemplate { VisualTree = new(typeof(ThrowingElement)) };
        var missing = new DataTemplate { VisualTree = new(typeof(NoDefaultElement)) };
        throwing.Seal();
        missing.Seal();
        await Assert.That(() => throwing.LoadContent()).ThrowsExactly<TargetInvocationException>();
        await Assert.That(() => missing.LoadContent()).ThrowsExactly<MissingMethodException>();
    }

    /// <summary>A normal registered element.</summary>
    public sealed class Element : FrameworkElement;

    /// <summary>An element whose constructor is discovered by the generator.</summary>
    public sealed class GeneratedElement : FrameworkElement;

    /// <summary>An element registered after the first attempt.</summary>
    public sealed class LateElement : FrameworkElement;

    /// <summary>An element with a failing constructor.</summary>
    public sealed class ThrowingElement : FrameworkElement
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingElement"/> class.</summary>
        public ThrowingElement() => throw new InvalidOperationException("constructor failure");
    }

    /// <summary>An element without a parameterless constructor.</summary>
    /// <param name="value">An unused value.</param>
    public sealed class NoDefaultElement(int value) : FrameworkElement
    {
        /// <summary>Gets the supplied value.</summary>
        public int Value { get; } = value;
    }
}

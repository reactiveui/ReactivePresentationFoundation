// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using RPF;

namespace RPF.XamlValueConverterFactoryAot.Tests;

/// <summary>Tests the production registered activation helper with strict Native AOT.</summary>
public sealed class XamlValueConverterFactoryTests
{
    /// <summary>Registered constructors run while unregistered types are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredTypesConstructAndMissingTypesFail()
    {
        XamlValueConverterRegistry.Register(typeof(Example));
        await Assert.That(XamlValueConverterRegistry.CreateInstance(typeof(Example))).IsTypeOf<Example>();
        await Assert.That(static () => XamlValueConverterRegistry.CreateInstance(typeof(Unregistered))).Throws<InvalidOperationException>();
    }

    /// <summary>Registered construction preserves reflection exception behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorFailuresRemainWrapped()
    {
        XamlValueConverterRegistry.Register(typeof(Throwing));
        XamlValueConverterRegistry.Register(typeof(NeedsArgument));
        await Assert.That(static () => XamlValueConverterRegistry.CreateInstance(typeof(Throwing))).Throws<TargetInvocationException>();
        await Assert.That(static () => XamlValueConverterRegistry.CreateInstance(typeof(NeedsArgument))).Throws<MissingMethodException>();
    }

    /// <summary>A constructible registered type.</summary>
    public sealed class Example : TypeConverter;

    /// <summary>A type deliberately omitted from registration.</summary>
    public sealed class Unregistered : TypeConverter;

    /// <summary>A type whose default constructor throws.</summary>
    public sealed class Throwing
    {
        /// <summary>Initializes a new instance of the <see cref="Throwing"/> class.</summary>
        public Throwing() => throw new InvalidOperationException("factory failure");
    }

    /// <summary>A type without a default constructor.</summary>
    public sealed class NeedsArgument
    {
        /// <summary>Initializes a new instance of the <see cref="NeedsArgument"/> class.</summary>
        /// <param name="value">A required argument.</param>
        public NeedsArgument(int value) => Value = value;

        /// <summary>Gets the constructor argument.</summary>
        public int Value { get; }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks when registration runs a value type's parameterless constructor.</summary>
public sealed partial class DependencyPropertyMetadataTests
{
    /// <summary>An explicit default bypasses the parameterless constructor and preserves the supplied value.</summary>
    /// <param name="attached">Whether to register attached metadata.</param>
    /// <param name="readOnly">Whether to register with a key.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task ExplicitStructDefaultSkipsConstructor(bool attached, bool readOnly)
    {
        object suppliedDefault = default(CountingDefault);
        var beforeRegistration = CountingDefault.ConstructionCount;
        var property = RegisterFamily($"ExplicitStructDefault{Guid.NewGuid():N}", typeof(CountingDefault), attached, readOnly, new(suppliedDefault));
        var constructions = CountingDefault.ConstructionCount - beforeRegistration;

        await Assert.That(constructions).IsEqualTo(0);
        await Assert.That(property.DefaultMetadata.DefaultValue).IsSameReferenceAs(suppliedDefault);
        await Assert.That(property.GetMetadata(typeof(OriginalOwner)).DefaultValue).IsSameReferenceAs(suppliedDefault);
    }

    /// <summary>A value type with a throwing constructor accepts an explicit default.</summary>
    /// <param name="attached">Whether to register attached metadata.</param>
    /// <param name="readOnly">Whether to register with a key.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task ExplicitStructDefaultSkipsThrowingConstructor(bool attached, bool readOnly)
    {
        object suppliedDefault = default(ThrowingDefault);
        var property = RegisterFamily($"ExplicitThrowingStructDefault{Guid.NewGuid():N}", typeof(ThrowingDefault), attached, readOnly, new(suppliedDefault));

        await Assert.That(property.DefaultMetadata.DefaultValue).IsSameReferenceAs(suppliedDefault);
        await Assert.That(property.GetMetadata(typeof(OriginalOwner)).DefaultValue).IsSameReferenceAs(suppliedDefault);
    }

    /// <summary>Metadata with an unspecified default uses the parameterless constructor.</summary>
    /// <param name="attached">Whether to register attached metadata.</param>
    /// <param name="readOnly">Whether to register with a key.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task UnspecifiedStructDefaultUsesConstructor(bool attached, bool readOnly)
    {
        var beforeRegistration = CountingDefault.ConstructionCount;
        var property = RegisterFamily($"UnspecifiedStructDefault{Guid.NewGuid():N}", typeof(CountingDefault), attached, readOnly, new());
        var constructions = CountingDefault.ConstructionCount - beforeRegistration;

        await Assert.That(constructions).IsEqualTo(1);
        await Assert.That(property.DefaultMetadata.DefaultValue).IsTypeOf<CountingDefault>();
        await Assert.That(property.GetMetadata(typeof(OriginalOwner)).DefaultValue).IsTypeOf<CountingDefault>();
    }

    /// <summary>Records calls to its parameterless constructor on the registering thread.</summary>
    private readonly record struct CountingDefault
    {
        /// <summary>The number of constructor calls on the current thread.</summary>
        [ThreadStatic]
        private static int _constructionCount;

        /// <summary>Initializes a new instance of the <see cref="CountingDefault"/> struct.</summary>
        public CountingDefault() => _constructionCount++;

        /// <summary>Gets the number of constructor calls on the current thread.</summary>
        public static int ConstructionCount => _constructionCount;
    }

    /// <summary>Fails registration if it constructs a default eagerly.</summary>
    private readonly record struct ThrowingDefault
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingDefault"/> struct.</summary>
        public ThrowingDefault() => throw new InvalidOperationException("The explicit default must bypass this constructor.");
    }
}

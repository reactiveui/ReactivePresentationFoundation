// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the WPF collection registration event data contract.</summary>
public sealed class CollectionRegisteringEventArgsTests
{
    /// <summary>The expected number of constructor parameters.</summary>
    private const int ExpectedConstructorParameterCount = 2;

    /// <summary>The expected number of declared properties.</summary>
    private const int ExpectedPropertyCount = 2;

    /// <summary>Nulls and arbitrary producer references pass through without enumeration.</summary>
    /// <param name="nullCollection">Whether the collection is null.</param>
    /// <param name="nullParent">Whether the parent is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task PreservesReferencesWithoutEnumeration(bool nullCollection, bool nullParent)
    {
        IEnumerable? collection = nullCollection ? null : new NeverEnumerated();
        object? parent = nullParent ? null : new object();
        var constructor = typeof(CollectionRegisteringEventArgs).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(IEnumerable), typeof(object)],
            null)!;
        var value = (CollectionRegisteringEventArgs)constructor.Invoke([collection, parent]);

        await Assert.That(ReferenceEquals(value.Collection, collection)).IsTrue();
        await Assert.That(value.Parent).IsSameReferenceAs(parent);
    }

    /// <summary>The public and protected shape excludes construction and mutation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesAccessibleShapeAndInternalOptionalConstructor()
    {
        var type = typeof(CollectionRegisteringEventArgs);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(EventArgs));
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);

        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic);
        await Assert.That(constructors.Length).IsEqualTo(1);
        var constructor = constructors[0];
        await Assert.That(constructor.IsAssembly).IsTrue();
        var parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(ExpectedConstructorParameterCount);
        await Assert.That(parameters[0].Name).IsEqualTo("collection");
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(IEnumerable));
        await Assert.That(parameters[0].IsOptional).IsFalse();
        await Assert.That(parameters[1].Name).IsEqualTo("parent");
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(object));
        await Assert.That(parameters[1].IsOptional).IsTrue();
        await Assert.That(parameters[1].DefaultValue).IsNull();

        var properties = type.GetProperties(
            BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        await Assert.That(properties.Length).IsEqualTo(ExpectedPropertyCount);
        foreach (var property in properties)
        {
            await Assert.That(property.GetMethod!.IsPublic).IsTrue();
            await Assert.That(property.SetMethod).IsNull();
        }

        var protectedMemberCount = 0;
        var members = type.GetMembers(
            BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
        foreach (var member in members)
        {
            if (member is MethodBase method
                && (method.IsFamily || method.IsFamilyOrAssembly || method.IsFamilyAndAssembly))
            {
                protectedMemberCount++;
            }
        }

        await Assert.That(protectedMemberCount).IsEqualTo(0);
    }

    /// <summary>Provides a collection producer that fails if the implementation enumerates it.</summary>
    private sealed class NeverEnumerated : IEnumerable
    {
        /// <summary>Throws because registration must preserve a lazy producer without enumeration.</summary>
        /// <returns>An enumerator that is never returned.</returns>
        public IEnumerator GetEnumerator()
        {
            throw new InvalidOperationException("Registration must preserve a lazy producer without enumeration.");
        }
    }
}

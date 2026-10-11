// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks declared transform collection contracts against the WPF reference surface.</summary>
public sealed class TransformCollectionContractTests
{
    /// <summary>Selects public declared instance methods.</summary>
    private const BindingFlags PublicDeclared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>Selects nonpublic declared instance methods.</summary>
    private const BindingFlags PrivateDeclared = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>The canonical single transformation parameter name.</summary>
    private const string ValueParameter = "value";

    /// <summary>WPF's frugal list accepts a negative capacity without allocating entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NegativeCapacityCreatesEmptyCollection()
    {
        TransformCollection collection = new(-1);
        await Assert.That(collection.Count).IsEqualTo(0);
    }

    /// <summary>Public parameter names support the same named arguments as WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParameterNamesMatchReference()
    {
        foreach (var name in new[] { "Add", "Contains", "IndexOf", "Remove" })
        {
            var method = typeof(TransformCollection).GetMethod(name, PublicDeclared)!;
            await Assert.That(method.GetParameters()[0].Name).IsEqualTo(ValueParameter);
        }

        var insert = typeof(TransformCollection).GetMethod("Insert", PublicDeclared)!;
        await Assert.That(insert.GetParameters()[1].Name).IsEqualTo(ValueParameter);
        var copy = typeof(TransformCollection).GetMethod("CopyTo", PublicDeclared)!;
        await Assert.That(copy.GetParameters()[1].Name).IsEqualTo("index");
        foreach (var name in new[] { "CloneCore", "CloneCurrentValueCore", "GetAsFrozenCore", "GetCurrentValueAsFrozenCore" })
        {
            var method = typeof(TransformCollection).GetMethod(name, PrivateDeclared)!;
            await Assert.That(method.GetParameters()[0].Name).IsEqualTo("source");
        }
    }

    /// <summary>The WPF enumerator is mutable and exposes disposal only through its interface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratorMatchesReferenceShape()
    {
        var type = typeof(TransformCollection.Enumerator);
        await Assert.That(type.IsValueType).IsTrue();
        await Assert.That(type.IsDefined(typeof(IsReadOnlyAttribute), false)).IsFalse();
        await Assert.That(type.GetMethod(nameof(IDisposable.Dispose), PublicDeclared)).IsNull();
        var mapping = type.GetInterfaceMap(typeof(IDisposable));
        await Assert.That(mapping.TargetMethods[0].IsPrivate).IsTrue();
        var listMapping = typeof(TransformCollection).GetInterfaceMap(typeof(IList));
        for (var index = 0; index < listMapping.InterfaceMethods.Length; index++)
        {
            if (listMapping.InterfaceMethods[index].Name == nameof(IList.RemoveAt))
            {
                await Assert.That(listMapping.TargetMethods[index].IsPublic).IsTrue();
            }
        }
    }

    /// <summary>Declared collection reference parameters retain WPF's oblivious nullable metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferenceParametersAreOblivious()
    {
        NullabilityInfoContext context = new();
        foreach (var method in typeof(TransformCollection).GetMethods(PublicDeclared))
        {
            foreach (var parameter in method.GetParameters())
            {
                if (!parameter.ParameterType.IsValueType)
                {
                    await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
                }
            }
        }
    }
}

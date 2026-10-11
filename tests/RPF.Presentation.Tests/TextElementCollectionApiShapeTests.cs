// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native core collection surface while allowing RPF convenience members.</summary>
public sealed class TextElementCollectionApiShapeTests
{
    /// <summary>The direct base and supported collection interfaces match native WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseAndCoreInterfacesMatchNative()
    {
        var type = typeof(TextElementCollection<Inline>);
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(typeof(TextElementCollection<>).GetGenericArguments()[0].Name).IsEqualTo("TextElementType");

        Type[] interfaces =
        [
            typeof(IList), typeof(ICollection), typeof(IEnumerable),
            typeof(ICollection<Inline>), typeof(IEnumerable<Inline>),
        ];
        foreach (var contract in interfaces)
        {
            await Assert.That(contract.IsAssignableFrom(type)).IsTrue();
        }
    }

    /// <summary>The native public properties retain their types and getter availability.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CorePropertiesMatchNative()
    {
        var type = typeof(TextElementCollection<Inline>);
        foreach (var (name, propertyType) in new[] { ("Count", typeof(int)), ("IsReadOnly", typeof(bool)) })
        {
            var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            await Assert.That(property is not null && property.PropertyType == propertyType && property.GetMethod is { IsPublic: true }).IsTrue();
        }
    }

    /// <summary>The native public operations retain their parameter and return types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoreMethodsMatchNative()
    {
        var type = typeof(TextElementCollection<Inline>);
        (string Name, Type ReturnType, Type[] Parameters)[] methods =
        [
            ("Add", typeof(void), [typeof(Inline)]),
            ("AddRange", typeof(void), [typeof(IEnumerable)]),
            ("Clear", typeof(void), []),
            ("Contains", typeof(bool), [typeof(Inline)]),
            ("CopyTo", typeof(void), [typeof(Inline[]), typeof(int)]),
            ("GetEnumerator", typeof(IEnumerator<Inline>), []),
            ("InsertAfter", typeof(void), [typeof(Inline), typeof(Inline)]),
            ("InsertBefore", typeof(void), [typeof(Inline), typeof(Inline)]),
            ("Remove", typeof(bool), [typeof(Inline)]),
        ];
        foreach (var (name, returnType, parameters) in methods)
        {
            var method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Instance, parameters);
            await Assert.That(method is not null && method.ReturnType == returnType).IsTrue();
        }
    }
}

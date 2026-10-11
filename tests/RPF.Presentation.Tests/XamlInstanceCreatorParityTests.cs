// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF abstract XAML instance creator contract.</summary>
public sealed class XamlInstanceCreatorParityTests
{
    /// <summary>The type exposes the same protected constructor and abstract method as WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreatorHasWpfApiAndDispatchesToAnImplementation()
    {
        var type = typeof(System.Windows.Markup.XamlInstanceCreator);
        var constructor = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        var result = new object();
        System.Windows.Markup.XamlInstanceCreator creator = new TestCreator(result);

        await Assert.That(type.IsPublic && type.IsAbstract && !type.IsSealed).IsTrue();
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(constructor.Length).IsEqualTo(1);
        await Assert.That(constructor[0].IsFamily && constructor[0].GetParameters().Length == 0).IsTrue();
        await Assert.That(constructor[0].Attributes).IsEqualTo(MethodAttributes.Family | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName);
        await Assert.That(methods.Length).IsEqualTo(1);
        await Assert.That(methods[0].Name).IsEqualTo("CreateObject");
        await Assert.That(methods[0].IsAbstract && methods[0].IsVirtual).IsTrue();
        await Assert.That(methods[0].Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract);
        await Assert.That(methods[0].ReturnType).IsEqualTo(typeof(object));
        await Assert.That(methods[0].GetParameters().Length).IsEqualTo(0);
        await Assert.That(new NullabilityInfoContext().Create(methods[0].ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(creator.CreateObject()).IsSameReferenceAs(result);
    }

    /// <summary>A minimal implementation of the creator contract.</summary>
    /// <param name="result">The object returned by the creator.</param>
    private sealed class TestCreator(object result) : System.Windows.Markup.XamlInstanceCreator
    {
        /// <inheritdoc/>
        public override object CreateObject() => result;
    }
}

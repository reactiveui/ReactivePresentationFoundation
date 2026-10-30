// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the public SplashScreen surface against the WPF WindowsBase reference metadata.</summary>
public sealed class SplashScreenParityApiTests
{
    /// <summary>The reflection flags that enumerate every member declared by SplashScreen.</summary>
    private const BindingFlags AllDeclared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The number of public constructors that WPF declares.</summary>
    private const int ExpectedConstructorCount = 2;

    /// <summary>The number of public instance methods that WPF declares.</summary>
    private const int ExpectedMethodCount = 3;

    /// <summary>The SplashScreen type under test.</summary>
    private static readonly Type SplashType = typeof(SplashScreen);

    /// <summary>The type is a public, unsealed, non-abstract class derived directly from object with no interfaces or attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SplashScreenIsAPublicUnsealedClassDerivedFromObject()
    {
        await Assert.That(SplashType.IsPublic).IsTrue();
        await Assert.That(SplashType.IsAbstract).IsFalse();
        await Assert.That(SplashType.IsSealed).IsFalse();
        await Assert.That(SplashType.IsValueType).IsFalse();
        await Assert.That(SplashType.BaseType).IsEqualTo(typeof(object));
        await Assert.That(SplashType.GetInterfaces()).IsEmpty();
        await Assert.That(SplashType.GetCustomAttributes(inherit: false)).IsEmpty();
    }

    /// <summary>The public constructors are exactly the WPF overloads with the WPF parameter names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicConstructorsMatchTheWpfOverloads()
    {
        var constructors = SplashType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        var descriptions = new List<string>(constructors.Length);
        foreach (var constructor in constructors)
        {
            descriptions.Add(Describe(constructor));
        }

        await Assert.That(constructors.Length).IsEqualTo(ExpectedConstructorCount);
        await Assert.That(descriptions).IsEquivalentTo(
        [
            "System.String resourceName",
            "System.Reflection.Assembly resourceAssembly, System.String resourceName",
        ]);
    }

    /// <summary>The public instance methods are exactly Show(bool), Show(bool, bool) and Close(TimeSpan), each void and non-virtual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicMethodsMatchTheWpfSignatures()
    {
        var methods = SplashType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var signatures = new List<string>(methods.Length);
        foreach (var method in methods)
        {
            signatures.Add($"{method.Name}({Describe(method)})");
        }

        await Assert.That(methods.Length).IsEqualTo(ExpectedMethodCount);
        await Assert.That(signatures).IsEquivalentTo(
        [
            "Show(System.Boolean autoClose)",
            "Show(System.Boolean autoClose, System.Boolean topMost)",
            "Close(System.TimeSpan fadeoutDuration)",
        ]);

        foreach (var method in methods)
        {
            await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
            await Assert.That(method.IsVirtual).IsFalse();
            await Assert.That(method.IsStatic).IsFalse();
        }
    }

    /// <summary>No other public, protected or internal-protected field, property, event or nested type is exposed, and the type declares no finalizer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoOtherPublicOrProtectedMembersAreExposed()
    {
        var exposed = CollectExposedFieldsPropertiesAndEvents();
        exposed.AddRange(CollectExposedNestedTypes());

        await Assert.That(exposed).IsEmpty();
        await Assert.That(CountExposedConstructors()).IsEqualTo(ExpectedConstructorCount);
        await Assert.That(SplashType.GetMethod(nameof(Finalize), AllDeclared)).IsNull();
    }

    /// <summary>The seam types that connect splash screens to the platform stay internal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlatformSeamTypesStayInternal()
    {
        await Assert.That(typeof(SplashScreenPresentation).IsPublic).IsFalse();
        await Assert.That(typeof(SplashScreenResources).IsPublic).IsFalse();
        await Assert.That(typeof(SplashScreenPresentation).IsNestedPublic).IsFalse();
        await Assert.That(typeof(SplashScreenResources.IProvider).IsPublic).IsFalse();
    }

    /// <summary>Collects the names of exposed fields, properties and events.</summary>
    /// <returns>The names of the exposed members.</returns>
    private static List<string> CollectExposedFieldsPropertiesAndEvents()
    {
        var exposed = new List<string>();
        foreach (var field in SplashType.GetFields(AllDeclared))
        {
            if (IsExposed(field))
            {
                exposed.Add(field.Name);
            }
        }

        foreach (var property in SplashType.GetProperties(AllDeclared))
        {
            if (IsExposed(property.GetMethod) || IsExposed(property.SetMethod))
            {
                exposed.Add(property.Name);
            }
        }

        foreach (var eventInfo in SplashType.GetEvents(AllDeclared))
        {
            if (IsExposed(eventInfo.AddMethod) || IsExposed(eventInfo.RemoveMethod))
            {
                exposed.Add(eventInfo.Name);
            }
        }

        return exposed;
    }

    /// <summary>Collects the names of exposed nested types.</summary>
    /// <returns>The names of the exposed nested types.</returns>
    private static List<string> CollectExposedNestedTypes()
    {
        var exposed = new List<string>();
        foreach (var nested in SplashType.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (nested.IsNestedPublic || nested.IsNestedFamily || nested.IsNestedFamORAssem)
            {
                exposed.Add(nested.Name);
            }
        }

        return exposed;
    }

    /// <summary>Counts the constructors that are visible outside the class hierarchy.</summary>
    /// <returns>The number of exposed constructors.</returns>
    private static int CountExposedConstructors()
    {
        var count = 0;
        foreach (var constructor in SplashType.GetConstructors(AllDeclared))
        {
            if (IsExposed(constructor))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Describes a method or constructor by its parameter types and names.</summary>
    /// <param name="member">The method or constructor.</param>
    /// <returns>The comma-separated parameter list.</returns>
    private static string Describe(MethodBase member)
    {
        var parameters = member.GetParameters();
        var builder = new StringBuilder();
        for (var index = 0; index < parameters.Length; index++)
        {
            if (index > 0)
            {
                _ = builder.Append(", ");
            }

            _ = builder.Append(parameters[index].ParameterType.FullName).Append(' ').Append(parameters[index].Name);
        }

        return builder.ToString();
    }

    /// <summary>Reports whether a method or constructor is visible outside its declaring class hierarchy.</summary>
    /// <param name="member">The member to inspect, which may be null.</param>
    /// <returns>True when the member is public, protected or protected internal.</returns>
    private static bool IsExposed(MethodBase? member) => member is not null && (member.IsPublic || member.IsFamily || member.IsFamilyOrAssembly);

    /// <summary>Reports whether a field is visible outside its declaring class hierarchy.</summary>
    /// <param name="field">The field to inspect.</param>
    /// <returns>True when the field is public, protected or protected internal.</returns>
    private static bool IsExposed(FieldInfo field) => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the public SplashScreen surface against the WPF WindowsBase reference metadata.</summary>
public sealed class SplashScreenParityApiTests
{
    /// <summary>The reflection flags that enumerate every member declared by SplashScreen.</summary>
    private const BindingFlags AllDeclared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The prefix of each reference line that describes a constructor.</summary>
    private const string ConstructorPrefix = "CTOR ";

    /// <summary>The prefix of each reference line that describes a method.</summary>
    private const string MethodPrefix = "METHOD ";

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

    /// <summary>The constructors that are visible outside the class hierarchy are exactly the WPF constructors, with the WPF parameter names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicConstructorsMatchTheWpfOverloads()
    {
        var actual = new List<string>();
        foreach (var constructor in SplashType.GetConstructors(AllDeclared))
        {
            if (IsExposed(constructor))
            {
                actual.Add($"CTOR {Visibility(constructor)} ({DescribeParameters(constructor)})");
            }
        }

        await Assert.That(actual).IsEquivalentTo(ReferenceLines(ConstructorPrefix));
    }

    /// <summary>The methods that are visible outside the class hierarchy are exactly the WPF methods, each non-virtual and non-static.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicMethodsMatchTheWpfSignatures()
    {
        var methods = ExposedMethods();
        var actual = new List<string>(methods.Count);
        foreach (var method in methods)
        {
            actual.Add($"METHOD {Visibility(method)} {FormatType(method.ReturnType)} {method.Name}({DescribeParameters(method)})");
        }

        await Assert.That(actual).IsEquivalentTo(ReferenceLines(MethodPrefix));

        // The reference lines do not record virtual or static modifiers, so they are checked here.
        foreach (var method in methods)
        {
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

    /// <summary>Gets the reference lines that begin with a prefix, in the order of the snapshot.</summary>
    /// <param name="prefix">The prefix that selects the lines, such as <c>CTOR </c>.</param>
    /// <returns>The matching reference lines.</returns>
    private static List<string> ReferenceLines(string prefix)
    {
        var lines = new List<string>();
        foreach (var line in SplashScreenParityReferenceSnapshot.Members)
        {
            if (line.StartsWith(prefix, StringComparison.Ordinal))
            {
                lines.Add(line);
            }
        }

        return lines;
    }

    /// <summary>Collects the methods that are visible outside the class hierarchy, excluding property and event accessors.</summary>
    /// <returns>The exposed methods that SplashScreen declares.</returns>
    private static List<MethodInfo> ExposedMethods()
    {
        var methods = new List<MethodInfo>();
        foreach (var method in SplashType.GetMethods(AllDeclared))
        {
            if (!method.IsSpecialName && IsExposed(method))
            {
                methods.Add(method);
            }
        }

        return methods;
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

    /// <summary>Describes the parameters of a method or constructor, with the type and name of each, in the reference wording.</summary>
    /// <param name="member">The method or constructor.</param>
    /// <returns>The comma-separated parameter list.</returns>
    private static string DescribeParameters(MethodBase member)
    {
        var parameters = member.GetParameters();
        var descriptions = new string[parameters.Length];
        for (var index = 0; index < parameters.Length; index++)
        {
            descriptions[index] = $"{FormatType(parameters[index].ParameterType)} {parameters[index].Name}";
        }

        return string.Join(", ", descriptions);
    }

    /// <summary>Formats a type name in the reference wording, which uses the full name.</summary>
    /// <param name="type">The type to format.</param>
    /// <returns>The full type name.</returns>
    private static string FormatType(Type type) => type.FullName ?? type.Name;

    /// <summary>Gets the visibility of a member in the reference wording.</summary>
    /// <param name="member">The member to describe.</param>
    /// <returns>The visibility.</returns>
    private static string Visibility(MethodBase member)
    {
        if (member.IsPublic)
        {
            return "public";
        }

        if (member.IsFamily)
        {
            return "protected";
        }

        return member.IsFamilyOrAssembly ? "protected internal" : "internal";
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

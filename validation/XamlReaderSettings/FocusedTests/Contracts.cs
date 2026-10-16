// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.System.Xaml.FocusedTests;

/// <summary>Checks the observed settings contract in the actual product assembly.</summary>
public sealed class Contracts
{
    /// <summary>Default construction and null copying produce independent default settings.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task DefaultsAndNullCopy()
    {
        var first = new XamlReaderSettings();
        var second = new XamlReaderSettings(null);
        CheckDefaults(first);
        CheckDefaults(second);
        first.ProvideLineInfo = true;
        Require(!second.ProvideLineInfo, "Separate instances retain independent state.");
        return Task.CompletedTask;
    }

    /// <summary>All boolean combinations and supported reference values copy with identity and remain isolated.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task CopyAndMutation()
    {
        foreach (var mask in Enumerable.Range(0, 16))
        foreach (var uri in new Uri?[] { null, new("relative/../path?x=1", UriKind.Relative), new("https://example.test/base?q=1#fragment"), new("", UriKind.Relative) })
        foreach (var assembly in new Assembly?[] { null, typeof(object).Assembly, typeof(XamlReaderSettings).Assembly })
        {
            var source = new XamlReaderSettings
            {
                AllowProtectedMembersOnRoot = (mask & 1) != 0,
                IgnoreUidsOnPropertyElements = (mask & 2) != 0,
                ProvideLineInfo = (mask & 4) != 0,
                ValuesMustBeString = (mask & 8) != 0,
                BaseUri = uri,
                LocalAssembly = assembly,
            };
            var copy = new XamlReaderSettings(source);
            CheckState(copy, mask, uri, assembly);
            SetState(source, mask ^ 15, null, null);
            CheckState(copy, mask, uri, assembly);
            SetState(copy, mask ^ 15, uri, assembly);
            CheckState(source, mask ^ 15, null, null);
            SetState(copy, mask, null, null);
            CheckState(copy, mask, null, null);
        }

        return Task.CompletedTask;
    }

    /// <summary>The public API has exactly the canonical constructors and nonvirtual properties.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task PublicMetadata()
    {
        var type = typeof(XamlReaderSettings);
        Require(type.Assembly.GetName().Name == "System.Xaml" && type.Assembly.GetName().Version == new Version(10, 0, 0, 0), "Canonical assembly identity.");
        Require(type.IsPublic && !type.IsAbstract && !type.IsSealed && type.BaseType == typeof(object), "Canonical type flags.");
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0, "No extra interfaces or attributes.");
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var constructors = type.GetConstructors(flags).Where(c => c.IsPublic || c.IsFamily || c.IsFamilyOrAssembly).ToArray();
        Require(constructors.Length == 2 && type.GetConstructor(Type.EmptyTypes) is not null, "Exactly two public constructors.");
        var copy = type.GetConstructor([type])!;
        Require(copy.GetParameters() is [{ Name: "settings", Attributes: ParameterAttributes.None }], "Copy parameter name and flags.");
        Require(new NullabilityInfoContext().Create(copy.GetParameters()[0]).ReadState == NullabilityState.Unknown, "Oblivious copy parameter.");
        var properties = type.GetProperties(flags);
        Require(properties.Select(p => p.Name).Order(StringComparer.Ordinal).SequenceEqual(new[] { "AllowProtectedMembersOnRoot", "BaseUri", "IgnoreUidsOnPropertyElements", "LocalAssembly", "ProvideLineInfo", "ValuesMustBeString" }), "Exactly the six canonical properties.");
        Require(type.GetMethods(flags).Count(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly) == 12, "Only twelve accessors.");
        foreach (var property in properties)
        {
            var expected = property.Name switch { "BaseUri" => typeof(Uri), "LocalAssembly" => typeof(Assembly), _ => typeof(bool) };
            Require(property.PropertyType == expected && property.Attributes == PropertyAttributes.None && property.GetIndexParameters().Length == 0, "Canonical property signatures.");
            Require(property.GetCustomAttributesData().Count == 0, "No property attributes.");
            foreach (var method in property.GetAccessors(true))
            {
                Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName), "Canonical accessor flags.");
                Require(method.GetCustomAttributesData().Count == 0 && method.ReturnParameter.GetCustomAttributesData().Count == 0, "No accessor or return attributes.");
            }

            Require(property.SetMethod!.GetParameters() is [{ Name: "value", Attributes: ParameterAttributes.None }], "Canonical setter parameter.");
            if (expected != typeof(bool))
            {
                var nullable = new NullabilityInfoContext().Create(property);
                Require(nullable.ReadState == NullabilityState.Unknown && nullable.WriteState == NullabilityState.Unknown, "Oblivious reference property.");
            }
        }

        return Task.CompletedTask;
    }

    private static void CheckDefaults(XamlReaderSettings settings) => CheckState(settings, 0, null, null);

    private static void CheckState(XamlReaderSettings settings, int mask, Uri? uri, Assembly? assembly)
    {
        Require(settings.AllowProtectedMembersOnRoot == ((mask & 1) != 0), "Protected member setting is retained.");
        Require(settings.IgnoreUidsOnPropertyElements == ((mask & 2) != 0), "UID setting is retained.");
        Require(settings.ProvideLineInfo == ((mask & 4) != 0), "Line setting is retained.");
        Require(settings.ValuesMustBeString == ((mask & 8) != 0), "String setting is retained.");
        Require(ReferenceEquals(settings.BaseUri, uri), "URI identity is retained.");
        Require(ReferenceEquals(settings.LocalAssembly, assembly), "Assembly identity is retained.");
    }

    private static void SetState(XamlReaderSettings settings, int mask, Uri? uri, Assembly? assembly)
    {
        settings.AllowProtectedMembersOnRoot = (mask & 1) != 0;
        settings.IgnoreUidsOnPropertyElements = (mask & 2) != 0;
        settings.ProvideLineInfo = (mask & 4) != 0;
        settings.ValuesMustBeString = (mask & 8) != 0;
        settings.BaseUri = uri;
        settings.LocalAssembly = assembly;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}

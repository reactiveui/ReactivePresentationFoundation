// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text.Json;
using System.Xaml;

namespace RPF.System.Xaml.FocusedTests;

/// <summary>Exercises the writer settings contract on the actual actor assembly.</summary>
public sealed class Contracts
{
    /// <summary>Both constructors produce distinct settings, including a null copy source.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task ConstructionAndCopy()
    {
        GuardActor(nameof(ConstructionAndCopy));
        var original = new XamlWriterSettings();
        var second = new XamlWriterSettings();
        var copy = new XamlWriterSettings(original);
        var nullCopy = new XamlWriterSettings(null!);
        var repeatedCopy = new XamlWriterSettings(copy);
        Require(original.GetType() == typeof(XamlWriterSettings), "The default constructor returns the base settings type.");
        Require(copy.GetType() == typeof(XamlWriterSettings) && nullCopy.GetType() == typeof(XamlWriterSettings), "Both copy inputs produce the canonical settings type.");
        Require(!ReferenceEquals(original, second) && !ReferenceEquals(original, copy) && !ReferenceEquals(copy, repeatedCopy) && !ReferenceEquals(original, nullCopy), "Every construction creates its own settings object.");
        return Task.CompletedTask;
    }

    /// <summary>Subclass constructors can chain to either base constructor and copy base or derived inputs.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task InheritanceAndCopy()
    {
        GuardActor(nameof(InheritanceAndCopy));
        var original = new DerivedSettings { Marker = "source" };
        var baseCopy = new XamlWriterSettings(original);
        var derivedCopy = new DerivedSettings(original);
        var nullCopy = new DerivedSettings(null!);
        var plainCopy = new DerivedSettings(new XamlWriterSettings());
        Require(baseCopy.GetType() == typeof(XamlWriterSettings), "Copying a subclass produces base settings.");
        Require(derivedCopy.Marker is null && nullCopy.Marker is null && plainCopy.Marker is null, "Base construction does not copy subclass state.");
        derivedCopy.Marker = "copy";
        Require(original.Marker == "source", "Derived objects retain independent state.");
        Require(ReferenceEquals(original, Identity(original)) && ReferenceEquals(derivedCopy, Identity(derivedCopy)), "Subclasses remain assignable to the settings API.");
        return Task.CompletedTask;
    }

    /// <summary>The public and protected metadata contains only the canonical constructors.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task PublicMetadata()
    {
        GuardActor(nameof(PublicMetadata));
        var type = typeof(XamlWriterSettings);
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Require(type.Assembly.GetName().Name == "System.Xaml" && type.Assembly.GetName().Version == new Version(10, 0, 0, 0), "Canonical assembly identity.");
        Require(type.IsPublic && !type.IsSealed && !type.IsAbstract && type.BaseType == typeof(object), "Canonical extensible public class.");
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0, "No added interface or type attributes.");
        Require(type.GetProperties(flags).Length == 0 && type.GetEvents(flags).Length == 0, "No settings properties or events.");
        Require(!type.GetFields(flags).Any(field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly), "No public or protected fields.");
        Require(!type.GetMethods(flags).Any(method => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly), "No public or protected methods.");
        var constructors = type.GetConstructors(flags);
        Require(constructors.Length == 2 && type.GetConstructor(Type.EmptyTypes) is not null, "Exactly the default and copy constructors.");
        var copy = type.GetConstructor([type])!;
        Require(copy.GetParameters() is [{ Name: "settings", Attributes: ParameterAttributes.None }], "Canonical copy parameter name and flags.");
        var parameter = copy.GetParameters()[0];
        Require(!parameter.HasDefaultValue && !parameter.IsOptional && !parameter.IsIn && !parameter.IsOut, "The copy argument is a required ordinary input.");
        Require(parameter.GetCustomAttributesData().Count == 0 && parameter.GetRequiredCustomModifiers().Length == 0 && parameter.GetOptionalCustomModifiers().Length == 0, "No copy parameter metadata additions.");
        Require(new NullabilityInfoContext().Create(parameter).ReadState == NullabilityState.Unknown, "Canonical oblivious nullability.");
        foreach (var constructor in constructors)
        {
            Require(constructor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName), "Canonical constructor attributes.");
            Require(constructor.GetMethodImplementationFlags() == MethodImplAttributes.IL && constructor.GetCustomAttributesData().Count == 0, "Canonical managed constructor implementation metadata.");
        }

        return Task.CompletedTask;
    }

    private static XamlWriterSettings Identity(XamlWriterSettings settings) => settings;

    private static void GuardActor(string test)
    {
        var actor = typeof(XamlWriterSettings).Assembly;
        var expectedPath = Environment.GetEnvironmentVariable("XAML_WRITER_SETTINGS_EXPECTED_PATH");
        var expectedMvid = Environment.GetEnvironmentVariable("XAML_WRITER_SETTINGS_EXPECTED_MVID");
        var receiptDirectory = Environment.GetEnvironmentVariable("XAML_WRITER_SETTINGS_RUNTIME_RECEIPTS");
        Require(expectedPath is not null && expectedMvid is not null && receiptDirectory is not null, "The launch must bind the expected actor identity and receipt destination.");
        Require(Path.GetFullPath(actor.Location) == expectedPath, "The test loads the prechecked actor copy.");
        Require(actor.ManifestModule.ModuleVersionId == Guid.Parse(expectedMvid!), "The loaded actor MVID matches the frozen producer.");
        File.WriteAllText(Path.Combine(receiptDirectory!, test + ".json"), JsonSerializer.Serialize(new { test, path = actor.Location, mvid = actor.ManifestModule.ModuleVersionId, expectedPath, expectedMvid }));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class DerivedSettings : XamlWriterSettings
    {
        public DerivedSettings()
        {
        }

        public DerivedSettings(XamlWriterSettings settings)
            : base(settings)
        {
        }

        public string? Marker { get; set; }
    }
}

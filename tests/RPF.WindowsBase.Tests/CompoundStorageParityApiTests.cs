// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.IO.Packaging;
using System.Reflection;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the public surface of <see cref="StorageInfo"/>, <see cref="StreamInfo"/> and their enums against the WPF WindowsBase contract.</summary>
public sealed class CompoundStorageParityApiTests
{
    /// <summary>The name of the compression option type in the WindowsBase assembly.</summary>
    private const string CompressionOptionName = "System.IO.Packaging.CompressionOption";

    /// <summary>The name of the encryption option type in the WindowsBase assembly.</summary>
    private const string EncryptionOptionName = "System.IO.Packaging.EncryptionOption";

    /// <summary>The compression value that means no compression in WPF.</summary>
    private const int NotCompressedValue = -1;

    /// <summary>The compression value of the normal level.</summary>
    private const int NormalValue = 0;

    /// <summary>The compression value of the maximum level.</summary>
    private const int MaximumValue = 1;

    /// <summary>The compression value of the fast level.</summary>
    private const int FastValue = 2;

    /// <summary>The compression value of the super-fast level.</summary>
    private const int SuperFastValue = 3;

    /// <summary>The encryption value of no encryption.</summary>
    private const int NoEncryptionValue = 0;

    /// <summary>The encryption value of rights management.</summary>
    private const int RightsManagementValue = 1;

    /// <summary>The complete public instance surface of WPF's StorageInfo, as method signatures.</summary>
    private static readonly string[] ExpectedStorageMembers =
    [
        "CreateStream(System.String):System.IO.Packaging.StreamInfo",
        "CreateStream(System.String,System.IO.Packaging.CompressionOption,System.IO.Packaging.EncryptionOption):System.IO.Packaging.StreamInfo",
        "CreateSubStorage(System.String):System.IO.Packaging.StorageInfo",
        "DeleteStream(System.String):System.Void",
        "DeleteSubStorage(System.String):System.Void",
        "GetStreamInfo(System.String):System.IO.Packaging.StreamInfo",
        "GetStreams():System.IO.Packaging.StreamInfo[]",
        "GetSubStorageInfo(System.String):System.IO.Packaging.StorageInfo",
        "GetSubStorages():System.IO.Packaging.StorageInfo[]",
        "StreamExists(System.String):System.Boolean",
        "SubStorageExists(System.String):System.Boolean",
        "get_Name():System.String",
    ];

    /// <summary>The complete public instance surface of WPF's StreamInfo, as method signatures.</summary>
    private static readonly string[] ExpectedStreamMembers =
    [
        "GetStream():System.IO.Stream",
        "GetStream(System.IO.FileMode):System.IO.Stream",
        "GetStream(System.IO.FileMode,System.IO.FileAccess):System.IO.Stream",
        "get_CompressionOption():System.IO.Packaging.CompressionOption",
        "get_EncryptionOption():System.IO.Packaging.EncryptionOption",
        "get_Name():System.String",
    ];

    /// <summary>The names of the compression option values in WPF.</summary>
    private static readonly string[] ExpectedCompressionNames = ["Normal", "Maximum", "Fast", "SuperFast", "NotCompressed"];

    /// <summary>The names of the encryption option values in WPF.</summary>
    private static readonly string[] ExpectedEncryptionNames = ["None", "RightsManagement"];

    /// <summary>The public properties of WPF's StorageInfo, as name, type and public accessors.</summary>
    private static readonly string[] ExpectedStorageProperties = ["Name:System.String:get"];

    /// <summary>The public properties of WPF's StreamInfo, as name, type and public accessors.</summary>
    private static readonly string[] ExpectedStreamProperties =
    [
        "CompressionOption:System.IO.Packaging.CompressionOption:get",
        "EncryptionOption:System.IO.Packaging.EncryptionOption:get",
        "Name:System.String:get",
    ];

    /// <summary>StorageInfo is a public, non-sealed class that derives from object and exposes no constructors or statics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StorageInfoIsAPublicUnsealedClassWithoutPublicConstructors()
    {
        var type = typeof(StorageInfo);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
    }

    /// <summary>StreamInfo is a public, non-sealed class that derives from object and exposes no constructors or statics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamInfoIsAPublicUnsealedClassWithoutPublicConstructors()
    {
        var type = typeof(StreamInfo);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
    }

    /// <summary>The public instance members of StorageInfo match the WPF reference signatures exactly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StorageInfoPublicMembersMatchTheWpfReference()
    {
        var actual = Signatures(typeof(StorageInfo).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        await Assert.That(actual).IsEquivalentTo(ExpectedStorageMembers);
    }

    /// <summary>The public instance members of StreamInfo match the WPF reference signatures exactly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamInfoPublicMembersMatchTheWpfReference()
    {
        var actual = Signatures(typeof(StreamInfo).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        await Assert.That(actual).IsEquivalentTo(ExpectedStreamMembers);
    }

    /// <summary>The name properties are read-only, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamePropertiesHaveNoSetters()
    {
        await Assert.That(typeof(StorageInfo).GetProperty(nameof(StorageInfo.Name))!.CanWrite).IsFalse();
        await Assert.That(typeof(StreamInfo).GetProperty(nameof(StreamInfo.Name))!.CanWrite).IsFalse();
    }

    /// <summary>The compression option values match the WPF enumeration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompressionOptionValuesMatchTheWpfEnumeration()
    {
        var type = typeof(StorageInfo).Assembly.GetType(CompressionOptionName)!;
        await Assert.That(type.IsEnum).IsTrue();
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(Enum.GetUnderlyingType(type)).IsEqualTo(typeof(int));
        await Assert.That(Enum.GetNames(type).Length).IsEqualTo(ExpectedCompressionNames.Length);
        await Assert.That(Enum.GetNames(type)).IsEquivalentTo(ExpectedCompressionNames);
        await Assert.That(Convert.ToInt32(Enum.Parse(type, "NotCompressed"), CultureInfo.InvariantCulture)).IsEqualTo(NotCompressedValue);
        await Assert.That(Convert.ToInt32(Enum.Parse(type, "Normal"), CultureInfo.InvariantCulture)).IsEqualTo(NormalValue);
        await Assert.That(Convert.ToInt32(Enum.Parse(type, "Maximum"), CultureInfo.InvariantCulture)).IsEqualTo(MaximumValue);
        await Assert.That(Convert.ToInt32(Enum.Parse(type, "Fast"), CultureInfo.InvariantCulture)).IsEqualTo(FastValue);
        await Assert.That(Convert.ToInt32(Enum.Parse(type, "SuperFast"), CultureInfo.InvariantCulture)).IsEqualTo(SuperFastValue);
    }

    /// <summary>The encryption option values match the WPF enumeration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncryptionOptionValuesMatchTheWpfEnumeration()
    {
        var type = typeof(StorageInfo).Assembly.GetType(EncryptionOptionName)!;
        await Assert.That(type.IsEnum).IsTrue();
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(Enum.GetUnderlyingType(type)).IsEqualTo(typeof(int));
        await Assert.That(Enum.GetNames(type)).IsEquivalentTo(ExpectedEncryptionNames);
        await Assert.That(Convert.ToInt32(Enum.Parse(type, "None"), CultureInfo.InvariantCulture)).IsEqualTo(NoEncryptionValue);
        await Assert.That(Convert.ToInt32(Enum.Parse(type, "RightsManagement"), CultureInfo.InvariantCulture)).IsEqualTo(RightsManagementValue);
    }

    /// <summary>The public properties of StorageInfo and StreamInfo match the WPF reference, including their accessors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicPropertiesMatchTheWpfReference()
    {
        await Assert.That(PropertySignatures(typeof(StorageInfo))).IsEquivalentTo(ExpectedStorageProperties);
        await Assert.That(PropertySignatures(typeof(StreamInfo))).IsEquivalentTo(ExpectedStreamProperties);
    }

    /// <summary>StorageInfo and StreamInfo expose no public fields, events or nested types, as in the WPF reference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicFieldsEventsAndNestedTypesMatchTheWpfReference()
    {
        const BindingFlags publicMembers = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        foreach (var type in new[] { typeof(StorageInfo), typeof(StreamInfo) })
        {
            await Assert.That(type.GetFields(publicMembers)).IsEmpty();
            await Assert.That(type.GetEvents(publicMembers)).IsEmpty();
            await Assert.That(type.GetNestedTypes(BindingFlags.Public)).IsEmpty();
        }
    }

    /// <summary>Builds the sorted accessor signatures of the public properties of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The signatures, each of which names the property, its type and its public accessors.</returns>
    private static string[] PropertySignatures(Type type)
    {
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var signatures = new string[properties.Length];
        for (var i = 0; i < properties.Length; i++)
        {
            var property = properties[i];
            var getter = property.GetMethod is { IsPublic: true } ? "get" : string.Empty;
            var setter = property.SetMethod is { IsPublic: true } ? "set" : string.Empty;
            signatures[i] = $"{property.Name}:{property.PropertyType.FullName}:{getter}{setter}";
        }

        Array.Sort(signatures, StringComparer.Ordinal);
        return signatures;
    }

    /// <summary>Builds a sorted array of member signatures.</summary>
    /// <param name="methods">The methods to describe.</param>
    /// <returns>The signatures.</returns>
    private static string[] Signatures(MethodInfo[] methods)
    {
        var signatures = new string[methods.Length];
        for (var i = 0; i < methods.Length; i++)
        {
            signatures[i] = Signature(methods[i]);
        }

        Array.Sort(signatures, StringComparer.Ordinal);
        return signatures;
    }

    /// <summary>Describes one method as its name, parameter types and return type.</summary>
    /// <param name="method">The method.</param>
    /// <returns>The signature.</returns>
    private static string Signature(MethodInfo method)
    {
        var parameters = method.GetParameters();
        var names = new string[parameters.Length];
        for (var i = 0; i < parameters.Length; i++)
        {
            names[i] = parameters[i].ParameterType.FullName!;
        }

        return $"{method.Name}({string.Join(",", names)}):{method.ReturnType.FullName}";
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents.Serialization;
using Microsoft.Win32;

namespace RPF.WpfValidation;

/// <summary>Compares lazy registry updates and partial failure with the genuine descriptor writer.</summary>
public sealed partial class RegistrySerializerCatalogOracleTests
{
    /// <summary>The website getter index in WPF metadata order.</summary>
    private const int WebsiteIndex = 2;

    /// <summary>The extension getter index in WPF metadata order.</summary>
    private const int ExtensionIndex = 3;

    /// <summary>An additional registry value that WPF leaves intact during replacement.</summary>
    private const string SentinelName = "sentinel";

    /// <summary>The additional registry value retained by successful and failed overwrites.</summary>
    private const string SentinelValue = "untouched";

    /// <summary>Checks each failure point retains the same previously written values and untouched fields.</summary>
    /// <param name="nullIndex">The captured null metadata index, or minus one for successful replacement.</param>
    /// <param name="overwrite">Whether to seed an existing registration.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(WebsiteIndex, false)]
    [Arguments(ExtensionIndex, false)]
    [Arguments(0, true)]
    [Arguments(1, true)]
    [Arguments(WebsiteIndex, true)]
    [Arguments(ExtensionIndex, true)]
    [Arguments(-1, true)]
    public async Task RegistryOrderedWritesMatchGenuineWpf(int nullIndex, bool overwrite)
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new SecondReadNullFactory(nullIndex));
        var keyName = $"{descriptor.DisplayName}/{descriptor.AssemblyName}/{descriptor.AssemblyVersion}/{descriptor.WinFXVersion}";
        var path = @"SOFTWARE\RPF.Tests\SerializerCatalogOrderedOracle\" + Guid.NewGuid().ToString("N");
        try
        {
            using var root = Registry.CurrentUser.CreateSubKey(path);
            using var expected = root.CreateSubKey("expected");
            var catalog = new RegistrySerializerCatalog(root, "actual");
            if (overwrite)
            {
                Dictionary<string, string> values = [with(comparer: StringComparer.Ordinal)];
                foreach (var name in SerializerCatalogEntry.ValueNames)
                {
                    var value = $"original-{name}";
                    values.Add(name, value);
                    expected.SetValue(name, value);
                }

                catalog.Register(new(values, keyName), false);
                using var original = root.OpenSubKey($"actual\\{keyName}", true)!;
                original.SetValue(SentinelName, SentinelValue);
                expected.SetValue(SentinelName, SentinelValue);
            }

            var write = typeof(SerializerDescriptor).GetMethod("WriteToRegistryKey", BindingFlags.Instance | BindingFlags.NonPublic)!;
            if (nullIndex < 0)
            {
                _ = write.Invoke(descriptor, [expected]);
                SerializerCatalogRegistration.Register(catalog, descriptor, overwrite);
            }
            else
            {
                var genuine = await Assert.That(() => write.Invoke(descriptor, [expected])).Throws<TargetInvocationException>();
                var genuineInner = await Assert.That(genuine!.InnerException).IsTypeOf<ArgumentNullException>();
                var actualFailure = await Assert.That(() => SerializerCatalogRegistration.Register(catalog, descriptor, overwrite)).Throws<ArgumentNullException>();
                await Assert.That(actualFailure!.ParamName).IsEqualTo(genuineInner!.ParamName);
                await Assert.That(actualFailure.Message).IsEqualTo(genuineInner.Message);
            }

            using var actual = root.OpenSubKey($"actual\\{keyName}")!;
            await AssertRegistryValuesEqual(actual, expected);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
        }
    }

    /// <summary>Checks duplicate detection occurs before a captured null website can be evaluated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistryDuplicatePrecedesInvalidMetadata()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new SecondReadNullFactory(WebsiteIndex));
        var keyName = $"{descriptor.DisplayName}/{descriptor.AssemblyName}/{descriptor.AssemblyVersion}/{descriptor.WinFXVersion}";
        var path = @"SOFTWARE\RPF.Tests\SerializerCatalogDuplicateOracle\" + Guid.NewGuid().ToString("N");
        try
        {
            using var root = Registry.CurrentUser.CreateSubKey(path);
            using var existing = root.CreateSubKey(keyName);
            existing.SetValue(SentinelName, SentinelValue);
            var catalog = new RegistrySerializerCatalog(Registry.CurrentUser, path);
            var exception = await Assert.That(() => SerializerCatalogRegistration.Register(catalog, descriptor, false)).Throws<ArgumentException>();
            await Assert.That(exception!.ParamName).IsEqualTo(keyName);
            await Assert.That(exception.Message).Contains("already registered");
            await Assert.That(existing.GetValueNames().Length).IsEqualTo(1);
            await Assert.That(existing.GetValue(SentinelName)).IsEqualTo(SentinelValue);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
        }
    }

    /// <summary>Compares all names, values and value kinds in the registry keys.</summary>
    /// <param name="actual">The RPF registry key.</param>
    /// <param name="expected">The WPF registry key.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertRegistryValuesEqual(RegistryKey actual, RegistryKey expected)
    {
        await Assert.That(actual).IsNotNull();
        await Assert.That(string.Join(",", actual.GetValueNames().Order(StringComparer.Ordinal))).IsEqualTo(
            string.Join(",", expected.GetValueNames().Order(StringComparer.Ordinal)));
        foreach (var name in expected.GetValueNames())
        {
            await Assert.That(actual.GetValue(name)).IsEqualTo(expected.GetValue(name));
            await Assert.That(actual.GetValueKind(name)).IsEqualTo(expected.GetValueKind(name));
        }
    }

    /// <summary>Passes factory validation but supplies one null value during descriptor capture.</summary>
    /// <param name="nullIndex">The metadata getter index that becomes null.</param>
    private sealed class SecondReadNullFactory(int nullIndex) : ISerializerFactory
    {
        /// <summary>The number of metadata getters used for initial validation.</summary>
        private const int GetterCount = 4;

        /// <summary>The number of property reads completed so far.</summary>
        private int _reads;

        /// <inheritdoc/>
        public string DisplayName => Read(0, "Serializer");

        /// <inheritdoc/>
        public string ManufacturerName => Read(1, "Manufacturer");

        /// <inheritdoc/>
        public Uri ManufacturerWebsite => Read(WebsiteIndex, new Uri("https://example.com/"));

        /// <inheritdoc/>
        public string DefaultFileExtension => Read(ExtensionIndex, ".document");

        /// <inheritdoc/>
        public SerializerWriter CreateSerializerWriter(System.IO.Stream stream) => throw new NotSupportedException();

        /// <summary>Returns null at the selected second-read position after initial validation.</summary>
        /// <typeparam name="T">The metadata type.</typeparam>
        /// <param name="index">The property index.</param>
        /// <param name="value">The initial property value.</param>
        /// <returns>The initial value or the selected null capture.</returns>
        private T Read<T>(int index, T value)
            where T : class
        {
            var captured = _reads >= GetterCount;
            _reads++;
            return captured && index == nullIndex ? null! : value;
        }
    }
}

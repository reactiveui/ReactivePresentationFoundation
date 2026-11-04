// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace ColdDictionaryConverterOracle;

/// <summary>Characterizes converter registration in one fresh process per invocation.</summary>
public sealed class ConverterTests
{
    /// <summary>Checks source assignment and its state, selected through environment variables.</summary>
    /// <returns>A task for assertions.</returns>
    [Test]
    public async Task Probe()
    {
        const int InitializedConverterCount = 9;
        const string MergedKey = "merged";
        string format = Environment.GetEnvironmentVariable("RPF_PROBE_FORMAT")!;
        bool initialized = Environment.GetEnvironmentVariable("RPF_PROBE_INITIALIZED") == "1";
        string directory = Environment.GetEnvironmentVariable("RPF_PROBE_DIRECTORY")!;
        var factory = typeof(ResourceDictionary).Assembly.GetType("MS.Internal.AppModel.MimeObjectFactory")!;
        var field = factory.GetField("_objectConvertersCore", BindingFlags.NonPublic | BindingFlags.Static)!;
        var converters = (IDictionary)field.GetValue(null)!;
        await Assert.That(converters.Count).IsEqualTo(0);
        string path = Path.Combine(directory, $"source.{format}");
        await File.WriteAllTextAsync(path, "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><SolidColorBrush x:Key='loaded' Color='Red'/></ResourceDictionary>");
        if (initialized)
        {
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        }

        await Assert.That(converters.Count).IsEqualTo(initialized ? InitializedConverterCount : 0);
        var merged = new ResourceDictionary { [MergedKey] = "merged value" };
        var dictionary = new ResourceDictionary { ["local"] = "local value" };
        dictionary.MergedDictionaries.Add(merged);
        await Assert.That(converters.Count).IsEqualTo(initialized ? InitializedConverterCount : 0);
        var source = new Uri(path);
        Exception? failure = null;
        try
        {
            dictionary.Source = source;
        }
        catch (Exception error)
        {
            failure = error;
        }

        await Assert.That(dictionary.Source).IsEqualTo(source);
        await Assert.That(dictionary.Contains("local")).IsFalse();
        if (initialized && format == "xaml")
        {
            await Assert.That(failure).IsNull();
            await Assert.That(dictionary.Count).IsEqualTo(1);
            await Assert.That(dictionary["loaded"]).IsTypeOf<SolidColorBrush>();
            await Assert.That(dictionary.Contains(MergedKey)).IsFalse();
            await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(0);
        }
        else
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            string message = initialized && format == "baml"
                ? "Navigation to BAML outside of the application is not supported."
                : $"ResourceDictionary LoadFrom operation failed with URI '{source}'.";
            await Assert.That(failure!.Message).IsEqualTo(message);
            await Assert.That(dictionary.Count).IsEqualTo(0);
            await Assert.That(dictionary.Contains("loaded")).IsFalse();
            await Assert.That(dictionary.Contains(MergedKey)).IsTrue();
            await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
        }
    }
}

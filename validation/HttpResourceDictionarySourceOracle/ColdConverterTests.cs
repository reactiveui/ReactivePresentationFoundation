// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace HttpResourceDictionarySourceOracle;

/// <summary>Checks initial converter registration in an independently launched process.</summary>
public sealed class ColdConverterTests
{
    /// <summary>Fetches HTTP responses before converter lookup, then permits retry after Application initialization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [Explicit]
    public async Task FreshProcessConverterInitialization()
    {
        var factory = typeof(ResourceDictionary).Assembly.GetType("MS.Internal.AppModel.MimeObjectFactory")!;
        var converters = (IDictionary)factory.GetField("_objectConvertersCore", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        await Assert.That(converters.Count).IsEqualTo(0);
        await using var server = new DictionaryServer();
        var dictionary = new ResourceDictionary { ["local"] = "old" };
        var retained = new ResourceDictionary { ["merged"] = "old" };
        dictionary.MergedDictionaries.Add(retained);
        Uri missing = new(server.BaseUri, "/dict/missing.xaml");
        await Assert.That(() => dictionary.Source = missing).Throws<WebException>();
        await Assert.That(converters.Count).IsEqualTo(0);
        await Assert.That(dictionary.Source).IsEqualTo(missing);
        await Assert.That(dictionary.Contains("local")).IsFalse();
        Uri source = new(server.BaseUri, "/dict/ok.bin");
        await Assert.That(() => dictionary.Source = source).Throws<InvalidOperationException>()
            .WithMessage($"ResourceDictionary LoadFrom operation failed with URI '{source}'.");
        await Assert.That(converters.Count).IsEqualTo(0);
        await Assert.That(dictionary.Source).IsEqualTo(source);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(retained);
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        dictionary.Source = source;
        await Assert.That(dictionary["loaded"]).IsTypeOf<SolidColorBrush>();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(0);
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/dict/missing.xaml,/dict/ok.bin,/dict/ok.bin");
    }
}

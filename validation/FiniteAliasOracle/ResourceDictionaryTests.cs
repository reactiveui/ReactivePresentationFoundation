// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;

namespace FiniteAliasOracle;

/// <summary>Checks source resolution when two lexical paths refer to one file.</summary>
public sealed class ResourceDictionaryTests
{
    /// <summary>A hardlinked dictionary can lead to a different terminating relative source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SourceHardLinkWithDifferentBaseLoadsTerminatingDictionary()
    {
        const string DictionaryName = "dict.xaml";
        const string TerminalKey = "terminal";
        string directory = Environment.GetEnvironmentVariable("RPF_ALIAS_DIRECTORY")!;
        string first = Path.Combine(directory, DictionaryName);
        string alias = Path.Combine(directory, "sub", DictionaryName);
        string terminal = Path.Combine(directory, "sub", "sub", DictionaryName);
        const string ChainedMarkup = "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
            "<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='sub/dict.xaml'/>" +
            "</ResourceDictionary.MergedDictionaries></ResourceDictionary>";
        const string TerminalMarkup = "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><SolidColorBrush x:Key='terminal' Color='Red'/></ResourceDictionary>";
        await File.WriteAllTextAsync(first, ChainedMarkup);
        await File.WriteAllTextAsync(terminal, TerminalMarkup);
        await Assert.That(await File.ReadAllTextAsync(alias)).IsEqualTo(ChainedMarkup);
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);

        var dictionary = new ResourceDictionary { Source = new(first) };

        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
        await Assert.That(dictionary.Contains(TerminalKey)).IsTrue();
    }
}

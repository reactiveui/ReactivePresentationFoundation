// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the restrictive and asynchronous XAML reader overloads.</summary>
public sealed class XamlReaderParityTests
{
    /// <summary>Markup describing a single border.</summary>
    private const string BorderXaml = "<Border xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"/>";

    /// <summary>Restrictive parsing still creates allow-listed WPF elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RestrictiveParseCreatesAllowedTypes()
    {
        var root = XamlReader.Parse(BorderXaml, true);
        await Assert.That(root is Border).IsTrue();
    }

    /// <summary>The asynchronous load returns the root and cancellation reports through LoadCompleted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadAsyncReturnsRootAndCancelRaisesCompleted()
    {
        var reader = new XamlReader();
        var canceled = false;
        reader.LoadCompleted += (_, args) => canceled = args.Cancelled;
        await using var stream = new MemoryStream("<Border xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"/>"u8.ToArray());
        var root = reader.LoadAsync(stream);
        reader.CancelAsync();
        await Assert.That(root is Border).IsTrue();
        await Assert.That(canceled).IsTrue();
    }
}

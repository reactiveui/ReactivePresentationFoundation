// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.TextFormatting;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace TextRunCacheOracle;

/// <summary>Ensures the reference tests execute against the genuine pinned Windows framework.</summary>
public sealed class WpfRuntimeTests
{
    /// <summary>The oracle must resolve PresentationCore from the WPF 10.0.13 shared framework.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OracleUsesGenuineWpf10013()
    {
        var assembly = typeof(TextRunCache).Assembly;
        await Assert.That(assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(assembly.Location.Replace('\\', '/')).Contains("/shared/Microsoft.WindowsDesktop.App/10.0.13/");
    }
}

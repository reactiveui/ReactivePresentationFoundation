// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Text.Json.Nodes;
using TUnit.Assertions;

namespace BitmapPalettesOracle;

/// <summary>Checks genuine Windows WPF against the checked-in ordered palette snapshot.</summary>
public sealed class BitmapPalettesTests
{
    /// <summary>Verifies every color, alias, cache, collection mutation, and thread-access observation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AllPublicPalettePropertiesMatchWpfSnapshot()
    {
        const int propertyCount = 24;
        const string paletteKey = "palettes";
        var expected = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "wpf-10.0.13-palettes.json")))!;
        var actual = await PaletteProbe.CaptureAsync();
        await Assert.That(actual["runtimeVersion"]!.GetValue<string>()).IsEqualTo("10.0.13");
        await Assert.That(actual["presentationCoreLocation"]!.GetValue<string>().Replace('\\', '/')).Contains("/Microsoft.WindowsDesktop.App/10.0.13/PresentationCore.dll");
        await Assert.That(actual["presentationCoreProductVersion"]!.GetValue<string>()).IsEqualTo(expected["presentationCoreProductVersion"]!.GetValue<string>());
        await Assert.That(actual[nameof(propertyCount)]!.GetValue<int>()).IsEqualTo(propertyCount);
        await Assert.That(actual["paletteBaseType"]!.GetValue<string>()).IsEqualTo(expected["paletteBaseType"]!.GetValue<string>());
        await Assert.That(actual["aliases"]!.ToJsonString()).IsEqualTo(expected["aliases"]!.ToJsonString());
        await Assert.That(actual[paletteKey]!.AsArray().Count).IsEqualTo(expected[paletteKey]!.AsArray().Count);
        for (var index = 0; index < propertyCount; index++)
        {
            await Assert.That(actual[paletteKey]![index]!.ToJsonString()).IsEqualTo(expected[paletteKey]![index]!.ToJsonString());
        }
    }
}

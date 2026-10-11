// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml;
using RPF.Designer.Host;

namespace RPF.Sdk.Tests;

/// <summary>Checks that preview input is rejected before it reaches the designer compiler.</summary>
public sealed class DesignerXamlSecurityTests
{
    /// <summary>Rejects an internal DTD before design-surface selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreviewRejectsDtdBeforeDesignSurfaceSelection()
    {
        const string xaml = "<!DOCTYPE ResourceDictionary [<!ENTITY value \"expanded\">]><ResourceDictionary />";

        var response = new DesignerSession().Handle(new RenderRequest { Xaml = xaml });

        await Assert.That(response.Ok).IsFalse();
        await Assert.That(response.Diagnostics.Count).IsEqualTo(1);
        await Assert.That(response.Diagnostics[0].Column).IsEqualTo(0);
    }

    /// <summary>Rejects a DTD in an on-disk XML input before its entities are expanded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProjectXmlFileRejectsDtd()
    {
        var file = Path.Combine(Path.GetTempPath(), $"rpf-designer-dtd-{Guid.NewGuid():N}.xaml");
        try
        {
            await File.WriteAllTextAsync(file, "<!DOCTYPE Application [<!ENTITY value \"expanded\">]><Application>&value;</Application>");

            _ = await Assert.That(() => DesignerXml.Load(file)).ThrowsExactly<XmlException>();
        }
        finally
        {
            File.Delete(file);
        }
    }
}

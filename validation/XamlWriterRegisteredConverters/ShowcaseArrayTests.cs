// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.XamlWriterRegisteredConverters.Tests;

/// <summary>Checks the array example used by the showcase.</summary>
public sealed class ShowcaseArrayTests
{
    /// <summary>The showcase array example writes both items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArraySerializesItems()
    {
        var value = new SerializerContext.ArrayEnvelope { Items = ["alpha", "beta"] };
        var markup = XamlWriter.Save(value);
        await Assert.That(markup).Contains("alpha");
        await Assert.That(markup).Contains("beta");
    }
}

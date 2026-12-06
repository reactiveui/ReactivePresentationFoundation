// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Presentation.Tests;

/// <summary>Checks that the JSON metadata of a registered source-generated context drives the JSON data of a data object.</summary>
[NotInParallel]
public sealed class DataObjectJsonResolverRegistryTests
{
    /// <summary>A format that an application defines.</summary>
    private const string Format = "application/x-rpf-json-registry-test";

    /// <summary>The value of the first member.</summary>
    private const int FirstValue = 11;

    /// <summary>The value of the second member.</summary>
    private const int SecondValue = 22;

    /// <summary>Registered metadata decides the JSON text, and the value is read back through the same metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredContextDrivesTheJsonOfAType()
    {
        DataObjectJsonResolverRegistry.Register(RegistryTestJsonContext.Default);
        DataObject source = new();
        RegistryTestPair expected = new() { First = FirstValue, Second = SecondValue };

        source.SetDataAsJson(Format, expected);
        var encoded = DataObjectSerialization.TryEncode(source, Format, out var wire);
        DataObject received = new();
        _ = DataObjectSerialization.TryDecode(Format, wire, out var payload);
        received.SetData(Format, payload!, false);
        var read = received.TryGetData<RegistryTestPair>(Format, out var actual);

        await Assert.That(encoded).IsTrue();
        await Assert.That(Encoding.UTF8.GetString(wire).Contains("\"First\":11", StringComparison.Ordinal)).IsTrue();
        await Assert.That(read).IsTrue();
        await Assert.That(actual.First).IsEqualTo(FirstValue);
        await Assert.That(actual.Second).IsEqualTo(SecondValue);
    }

    /// <summary>A resolver is required.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisterRefusesNull()
    {
        await Assert.That(static () => DataObjectJsonResolverRegistry.Register(null!)).Throws<ArgumentNullException>();
    }
}

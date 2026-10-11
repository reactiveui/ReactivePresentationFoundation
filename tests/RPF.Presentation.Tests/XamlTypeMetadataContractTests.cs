// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the metadata contract on the CLR type exposed by XAML.</summary>
public sealed class XamlTypeMetadataContractTests
{
    /// <summary>The type identity getter does not promise preservation of arbitrary members.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnderlyingTypeDoesNotPromiseUnpreservedMembers()
    {
        var getter = typeof(XamlType).GetProperty(nameof(XamlType.UnderlyingType))!.GetMethod!;
        var attributes = getter.ReturnParameter.GetCustomAttributes(typeof(DynamicallyAccessedMembersAttribute), inherit: false);
        await Assert.That(attributes.Length).IsEqualTo(0);
    }
}

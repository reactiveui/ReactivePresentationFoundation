// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using RPF;
using RPF.ValueSerializerAot.ExternalTypes;

namespace RPF.ValueSerializerWindowsBaseJit.Tests;

/// <summary>Checks generated external converter registration with WindowsBase present.</summary>
public sealed class ValueSerializerWindowsBaseJitTests
{
    /// <summary>A direct serializer lookup also registers the exact type with the WindowsBase converter registry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExternalConverterUsesWindowsBaseRegistration()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(ExternalConvertible));
        await Assert.That(serializer).IsNotNull();
        await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(ExternalConvertible)).GetType()).IsEqualTo(typeof(ExternalConverter));
    }

    /// <summary>Dynamic-code runtimes also register explicitly converted external enums.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExternalEnumConverterUsesWindowsBaseRegistration()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(ExternalChoice));
        await Assert.That(serializer).IsNotNull();
        await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(ExternalChoice)).GetType()).IsEqualTo(typeof(ExternalConverter));
    }
}

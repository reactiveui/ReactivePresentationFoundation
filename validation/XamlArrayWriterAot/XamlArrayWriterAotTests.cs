// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.XamlArrayWriterAot.Tests;

/// <summary>Checks registered vector types for XAML writer array comparisons.</summary>
public sealed class XamlArrayWriterAotTests
{
    /// <summary>Registered vector identities retain CLR array assignability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredArraysRetainRuntimeAssignability()
    {
        ArrayWriterProbe.RegisterKnownTypes();
        await Assert.That(typeof(object[]).IsAssignableFrom(ArrayWriterProbe.GetArrayType(typeof(string)))).IsTrue();
        await Assert.That(typeof(object[]).IsAssignableFrom(ArrayWriterProbe.GetArrayType(typeof(int)))).IsFalse();
        await Assert.That(typeof(int[]).IsAssignableFrom(ArrayWriterProbe.GetArrayType(typeof(uint)))).IsTrue();
        await Assert.That(typeof(object[][]).IsAssignableFrom(ArrayWriterProbe.GetArrayType(typeof(string[])))).IsTrue();
    }

    /// <summary>Lookup requires the exact registered type and keeps the null failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LookupRequiresExactRegistration()
    {
        ArrayWriterProbe.RegisterKnownTypes();
        var projected = new TypeDelegator(typeof(int));
        await Assert.That(() => ArrayWriterProbe.GetArrayType(projected)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(static () => ArrayWriterProbe.GetArrayType(typeof(DateTimeOffset))).ThrowsExactly<InvalidOperationException>();
        await Assert.That(static () => ArrayWriterProbe.GetArrayType(null!)).ThrowsExactly<NullReferenceException>();
    }
}

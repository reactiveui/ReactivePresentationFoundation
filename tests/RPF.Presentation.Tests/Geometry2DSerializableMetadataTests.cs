// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF-compatible serializable metadata on 2D geometry value types.</summary>
public sealed class Geometry2DSerializableMetadataTests
{
    /// <summary>Each WPF 2D geometry value type exposes serializable metadata.</summary>
    /// <param name="type">The public value type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(Point))]
    [Arguments(typeof(Vector))]
    [Arguments(typeof(Size))]
    [Arguments(typeof(Rect))]
    [Arguments(typeof(Matrix))]
    public async Task GeometryTypeHasSerializableMetadata(Type type)
    {
        await Assert.That(Attribute.IsDefined(type, typeof(SerializableAttribute))).IsTrue();
    }
}

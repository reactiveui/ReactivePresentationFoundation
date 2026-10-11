// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF-compatible serializable metadata on 3D value types.</summary>
public sealed class Media3DSerializableMetadataTests
{
    /// <summary>Each WPF 3D math value type exposes serializable metadata.</summary>
    /// <param name="type">The public value type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(Point3D))]
    [Arguments(typeof(Vector3D))]
    [Arguments(typeof(Point4D))]
    [Arguments(typeof(Size3D))]
    [Arguments(typeof(Rect3D))]
    [Arguments(typeof(Quaternion))]
    [Arguments(typeof(Matrix3D))]
    public async Task MathValueTypeHasSerializableMetadata(Type type)
    {
        await Assert.That(Attribute.IsDefined(type, typeof(SerializableAttribute))).IsTrue();
    }
}

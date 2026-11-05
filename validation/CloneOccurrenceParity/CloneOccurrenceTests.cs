// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace RPF.CloneOccurrenceParity;

/// <summary>Compares clone occurrence identity against genuine WPF 10.0.13.</summary>
public sealed class CloneOccurrenceTests
{
    /// <summary>Identifies a frozen base-value copy.</summary>
    private const int FrozenBase = 2;

    /// <summary>Identifies a frozen current-value copy.</summary>
    private const int FrozenCurrent = 3;

    /// <summary>Defines the original position Y coordinate.</summary>
    private const int InitialY = 2;

    /// <summary>Defines the original position Z coordinate.</summary>
    private const int InitialZ = 3;

    /// <summary>Defines the edited position X coordinate.</summary>
    private const int EditedX = 4;

    /// <summary>Defines the edited position Y coordinate.</summary>
    private const int EditedY = 5;

    /// <summary>Defines the edited position Z coordinate.</summary>
    private const int EditedZ = 6;

    /// <summary>Each mutable child occurrence is copied independently by every clone variant.</summary>
    /// <param name="kind">The clone variant.</param>
    /// <returns>The assertion sequence.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(FrozenBase)]
    [Arguments(FrozenCurrent)]
    public async Task MutableBrushOccurrencesAreIndependent(int kind)
    {
        var brush = new SolidColorBrush(Colors.Red);
        var group = new MaterialGroup();
        group.Children.Add(new DiffuseMaterial(brush));
        group.Children.Add(new EmissiveMaterial(brush));
        var clone = (MaterialGroup)Copy(group, kind);
        var first = (SolidColorBrush)((DiffuseMaterial)clone.Children[0]).Brush;
        var second = (SolidColorBrush)((EmissiveMaterial)clone.Children[1]).Brush;
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first, brush)).IsFalse();
        await Assert.That(ReferenceEquals(second, brush)).IsFalse();
        await Assert.That(first.IsFrozen).IsEqualTo(kind >= FrozenBase);
        await Assert.That(second.Color).IsEqualTo(Colors.Red);
        if (kind >= FrozenBase)
        {
            return;
        }

        first.Color = Colors.Blue;
        await Assert.That(second.Color).IsEqualTo(Colors.Red);
        await Assert.That(brush.Color).IsEqualTo(Colors.Red);
    }

    /// <summary>Each mesh occurrence and its mutable position collection are copied independently.</summary>
    /// <param name="kind">The clone variant.</param>
    /// <returns>The assertion sequence.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(FrozenBase)]
    [Arguments(FrozenCurrent)]
    public async Task MutableMeshOccurrencesAreIndependent(int kind)
    {
        var mesh = new MeshGeometry3D();
        mesh.Positions.Add(new(1, InitialY, InitialZ));
        var group = new Model3DGroup();
        group.Children.Add(new GeometryModel3D { Geometry = mesh });
        group.Children.Add(new GeometryModel3D { Geometry = mesh });
        var clone = (Model3DGroup)Copy(group, kind);
        var first = (MeshGeometry3D)((GeometryModel3D)clone.Children[0]).Geometry;
        var second = (MeshGeometry3D)((GeometryModel3D)clone.Children[1]).Geometry;
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first, mesh)).IsFalse();
        await Assert.That(ReferenceEquals(second, mesh)).IsFalse();
        await Assert.That(ReferenceEquals(first.Positions, second.Positions)).IsFalse();
        await Assert.That(ReferenceEquals(first.Positions, mesh.Positions)).IsFalse();
        await Assert.That(first.IsFrozen).IsEqualTo(kind >= FrozenBase);
        if (kind >= FrozenBase)
        {
            return;
        }

        first.Positions[0] = new(EditedX, EditedY, EditedZ);
        await Assert.That(second.Positions[0]).IsEqualTo(new(1, InitialY, InitialZ));
        await Assert.That(mesh.Positions[0]).IsEqualTo(new(1, InitialY, InitialZ));
    }

    /// <summary>Only frozen-copy variants retain frozen child identities.</summary>
    /// <param name="kind">The clone variant.</param>
    /// <returns>The assertion sequence.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(FrozenBase)]
    [Arguments(FrozenCurrent)]
    public async Task FrozenBrushOccurrencesAreReusedOnlyByFrozenCopies(int kind)
    {
        var brush = new SolidColorBrush(Colors.Red);
        brush.Freeze();
        var group = new MaterialGroup();
        group.Children.Add(new DiffuseMaterial(brush));
        group.Children.Add(new EmissiveMaterial(brush));
        var clone = (MaterialGroup)Copy(group, kind);
        var first = ((DiffuseMaterial)clone.Children[0]).Brush;
        var second = ((EmissiveMaterial)clone.Children[1]).Brush;
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(kind >= FrozenBase);
        await Assert.That(ReferenceEquals(first, brush)).IsEqualTo(kind >= FrozenBase);
        await Assert.That(ReferenceEquals(second, brush)).IsEqualTo(kind >= FrozenBase);
    }

    /// <summary>Invokes the selected public copy API.</summary>
    /// <param name="source">The source graph.</param>
    /// <param name="kind">The copy variant.</param>
    /// <returns>The copied graph.</returns>
    private static Freezable Copy(Freezable source, int kind) => kind switch
    {
        0 => source.Clone(),
        1 => source.CloneCurrentValue(),
        FrozenBase => source.GetAsFrozen(),
        _ => source.GetCurrentValueAsFrozen(),
    };
}

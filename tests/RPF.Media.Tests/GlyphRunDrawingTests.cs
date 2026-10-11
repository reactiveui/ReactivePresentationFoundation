// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks retained glyph drawing resources and baseline translation.</summary>
public sealed class GlyphRunDrawingTests
{
    /// <summary>The controlled rendering size and horizontal origin.</summary>
    private const double Extent = 10;

    /// <summary>The number of public WPF constructors.</summary>
    private const int ConstructorCount = 2;

    /// <summary>Checks absent resources and deferred validation of incomplete runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsentResourcesHaveEmptyBounds()
    {
        var drawing = new GlyphRunDrawing();
        await Assert.That(drawing.GlyphRun).IsNull();
        await Assert.That(drawing.ForegroundBrush).IsNull();
        await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
        drawing.GlyphRun = new(1);
        await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
        drawing.ForegroundBrush = new SolidColorBrush(Colors.Transparent);
        await Assert.That(() => drawing.Bounds).ThrowsExactly<InvalidOperationException>();
        drawing.GlyphRun = null;
        await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Checks live bounds, transparent brushes, shared runs, and cloned brush ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsTranslateInkAndClonesRetainRunIdentity()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.GlyphTypeface = new(fixture.Uri);
        run.GlyphIndices = [1];
        run.AdvanceWidths = [Extent];
        run.FontRenderingEmSize = Extent;
        run.BaselineOrigin = new(Extent, -Extent);
        init.EndInit();
        var brush = new SolidColorBrush(Colors.Transparent);
        var drawing = new GlyphRunDrawing(brush, run);
        var expected = run.ComputeInkBoundingBox();
        expected.Offset(Extent, -Extent);
        await Assert.That(expected.IsEmpty).IsFalse();
        await Assert.That(drawing.Bounds).IsEqualTo(expected);
        var clone = drawing.Clone();
        var current = drawing.CloneCurrentValue();
        await Assert.That(clone.GlyphRun).IsSameReferenceAs(run);
        await Assert.That(current.GlyphRun).IsSameReferenceAs(run);
        await Assert.That(ReferenceEquals(clone.ForegroundBrush, brush)).IsFalse();
        await Assert.That(ReferenceEquals(current.ForegroundBrush, brush)).IsFalse();
        await Assert.That(clone.Bounds).IsEqualTo(expected);
        drawing.Freeze();
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(drawing.IsFrozen).IsTrue();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(() => drawing.GlyphRun = null).ThrowsExactly<InvalidOperationException>();
        clone.ClearValue(GlyphRunDrawing.ForegroundBrushProperty);
        await Assert.That(clone.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Checks the declared WPF public surface and dependency property contracts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicContractMatchesWpf()
    {
        var type = typeof(GlyphRunDrawing);
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(Drawing));
        await Assert.That(type.GetConstructors().Length).IsEqualTo(ConstructorCount);
        await Assert.That(type.GetConstructor(Type.EmptyTypes)).IsNotNull();
        await Assert.That(type.GetConstructor([typeof(Brush), typeof(GlyphRun)])).IsNotNull();
        List<string> properties = [];
        foreach (var property in type.GetProperties(flags))
        {
            properties.Add(property.Name);
        }

        List<string> fields = [];
        foreach (var field in type.GetFields(flags))
        {
            fields.Add(field.Name);
            await Assert.That(field.IsInitOnly).IsTrue();
        }

        List<string> methods = [];
        foreach (var method in type.GetMethods(flags))
        {
            if (!method.IsSpecialName)
            {
                methods.Add(method.Name);
                await Assert.That(method.ReturnType).IsEqualTo(type);
                await Assert.That(method.GetParameters().Length).IsEqualTo(0);
            }
        }

        await Assert.That(properties).IsEquivalentTo(["ForegroundBrush", "GlyphRun"]);
        await Assert.That(fields).IsEquivalentTo(["ForegroundBrushProperty", "GlyphRunProperty"]);
        await Assert.That(methods).IsEquivalentTo(["Clone", "CloneCurrentValue"]);
        await Assert.That(GlyphRunDrawing.GlyphRunProperty.PropertyType).IsEqualTo(typeof(GlyphRun));
        await Assert.That(GlyphRunDrawing.ForegroundBrushProperty.PropertyType).IsEqualTo(typeof(Brush));
        await Assert.That(GlyphRunDrawing.GlyphRunProperty.OwnerType).IsEqualTo(type);
        await Assert.That(GlyphRunDrawing.ForegroundBrushProperty.OwnerType).IsEqualTo(type);
    }
}

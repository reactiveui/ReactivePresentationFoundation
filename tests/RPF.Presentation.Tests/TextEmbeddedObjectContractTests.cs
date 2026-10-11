// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the application-defined embedded text object extension point.</summary>
public sealed class TextEmbeddedObjectContractTests
{
    /// <summary>The remaining width supplied to an application measurement callback.</summary>
    private const double RemainingWidth = 17;

    /// <summary>The rectangle supplied by the application drawing callback.</summary>
    private static readonly Rect ObjectBounds = new(1, 2, 3, 4);

    /// <summary>The object origin supplied to the drawing callback.</summary>
    private static readonly Point ObjectOrigin = new(5, 6);

    /// <summary>The canonical base preserves protected construction and abstract slots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicSurfacePreservesAbstractExtensionSlots()
    {
        Type type = typeof(TextEmbeddedObject);
        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(TextRun));
        ConstructorInfo constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null)!;
        await Assert.That(constructor.IsFamily).IsTrue();
        foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            await Assert.That(method.IsAbstract).IsTrue();
            await Assert.That(method.IsVirtual).IsTrue();
            await Assert.That(method.IsFinal).IsFalse();
        }
    }

    /// <summary>Abstract calls dispatch through the base and can retain real drawing content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationOverridesMeasureAndDrawThroughBaseSlots()
    {
        ProbeTextEmbeddedObject instance = new();
        TextEmbeddedObject contract = instance;
        TextEmbeddedObjectMetrics metrics = contract.Format(RemainingWidth);
        await Assert.That(metrics).IsSameReferenceAs(instance.Metrics);
        await Assert.That(instance.LastRemainingParagraphWidth).IsEqualTo(RemainingWidth);
        await Assert.That(contract.BreakBefore).IsEqualTo(LineBreakCondition.BreakDesired);
        await Assert.That(contract.BreakAfter).IsEqualTo(LineBreakCondition.BreakAlways);
        await Assert.That(contract.HasFixedSize).IsTrue();
        await Assert.That(contract.ComputeBoundingBox(true, false)).IsEqualTo(ObjectBounds);
        await Assert.That(instance.LastRightToLeft).IsTrue();
        await Assert.That(instance.LastSideways).IsFalse();
        DrawingVisual visual = new();
        using (DrawingContext context = visual.RenderOpen())
        {
            contract.Draw(context, ObjectOrigin, false, true);
            await Assert.That(instance.LastDrawingContext).IsSameReferenceAs(context);
        }

        await Assert.That(instance.LastOrigin).IsEqualTo(ObjectOrigin);
        await Assert.That(instance.LastRightToLeft).IsFalse();
        await Assert.That(instance.LastSideways).IsTrue();
        await Assert.That(visual.Drawing!.Bounds).IsEqualTo(ObjectBounds);
    }

    /// <summary>Provides application-defined metrics and retained drawing callbacks.</summary>
    private sealed class ProbeTextEmbeddedObject : TextEmbeddedObject
    {
        /// <summary>Gets the application metric result.</summary>
        public TextEmbeddedObjectMetrics Metrics { get; } = new(ObjectBounds.Width, ObjectBounds.Height, ObjectBounds.Y);

        /// <summary>Gets the last measurement width.</summary>
        public double LastRemainingParagraphWidth { get; private set; }

        /// <summary>Gets the last drawing context.</summary>
        public DrawingContext? LastDrawingContext { get; private set; }

        /// <summary>Gets the last drawing origin.</summary>
        public Point LastOrigin { get; private set; }

        /// <summary>Gets the last flow direction flag.</summary>
        public bool LastRightToLeft { get; private set; }

        /// <summary>Gets the last sideways flag.</summary>
        public bool LastSideways { get; private set; }

        /// <inheritdoc />
        public override LineBreakCondition BreakBefore => LineBreakCondition.BreakDesired;

        /// <inheritdoc />
        public override LineBreakCondition BreakAfter => LineBreakCondition.BreakAlways;

        /// <inheritdoc />
        public override bool HasFixedSize => true;

        /// <inheritdoc />
        public override CharacterBufferReference CharacterBufferReference => default;

        /// <inheritdoc />
        public override int Length => 1;

        /// <inheritdoc />
        public override TextRunProperties Properties => null!;

        /// <inheritdoc />
        public override TextEmbeddedObjectMetrics Format(double remainingParagraphWidth)
        {
            LastRemainingParagraphWidth = remainingParagraphWidth;
            return Metrics;
        }

        /// <inheritdoc />
        public override Rect ComputeBoundingBox(bool rightToLeft, bool sideways)
        {
            LastRightToLeft = rightToLeft;
            LastSideways = sideways;
            return ObjectBounds;
        }

        /// <inheritdoc />
        public override void Draw(DrawingContext drawingContext, Point origin, bool rightToLeft, bool sideways)
        {
            LastDrawingContext = drawingContext;
            LastOrigin = origin;
            LastRightToLeft = rightToLeft;
            LastSideways = sideways;
            drawingContext.DrawRectangle(Brushes.Black, null, ObjectBounds);
        }
    }
}

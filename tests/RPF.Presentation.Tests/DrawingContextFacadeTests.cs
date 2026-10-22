// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical drawing facade and real recorder lifecycle.</summary>
public sealed class DrawingContextFacadeTests
{
    /// <summary>The draw, close and interface disposal operations rejected on a foreign thread.</summary>
    private const int ForeignOperationCount = 3;

    /// <summary>External callers cannot construct or inspect the canonical abstract facade.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FacadeExposesAbstractDispatcherOwnedCanonicalMembers()
    {
        var type = typeof(DrawingContext);
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var inaccessible = Array.TrueForAll(constructors, static constructor => constructor.IsAssembly);
        var commands = type.GetProperty("Commands");
        var dispose = type.GetMethod("Dispose", BindingFlags.Instance | BindingFlags.Public);
        var drawMethods = Array.FindAll(
            type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly),
            static method => method.Name.StartsWith("Draw", StringComparison.Ordinal) && method.Name != nameof(DrawingContext.DrawText));
        var text = type.GetMethod(nameof(DrawingContext.DrawText), [typeof(FormattedText), typeof(Point)]);
        var disposeMap = type.GetInterfaceMap(typeof(IDisposable));
        var explicitDispose = disposeMap.TargetMethods[0];
        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(type.BaseType == typeof(DispatcherObject)).IsTrue();
        await Assert.That(constructors.Length > 0 && inaccessible).IsTrue();
        await Assert.That(commands is null && dispose is null).IsTrue();
        await Assert.That(drawMethods.Length > 0 && Array.TrueForAll(drawMethods, static method => method.IsAbstract && method.IsVirtual)).IsTrue();
        await Assert.That(text is { IsVirtual: false, IsAbstract: false }).IsTrue();
        await Assert.That(explicitDispose.IsPrivate && explicitDispose.IsFinal && explicitDispose.IsVirtual).IsTrue();
    }

    /// <summary>Convenience entry points do not become canonical instance overloads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvenienceDrawingRemainsOutsideTheFacade()
    {
        var type = typeof(DrawingContext);
        var drawVisual = type.GetMethod("DrawVisual", [typeof(Visual)]);
        var rectangleClip = type.GetMethod("PushClip", [typeof(Rect)]);
        var stringText = type.GetMethod(nameof(DrawingContext.DrawText), [typeof(string), typeof(Brush), typeof(double), typeof(Point)]);
        var disposeCore = type.GetMethod("DisposeCore", BindingFlags.Instance | BindingFlags.NonPublic);
        var verify = type.GetMethod("VerifyApiNonstructuralChange", BindingFlags.Instance | BindingFlags.NonPublic);
        await Assert.That(drawVisual is null && rectangleClip is null && stringText is null).IsTrue();
        await Assert.That(disposeCore is { IsFamily: true, IsAbstract: true }).IsTrue();
        await Assert.That(verify is { IsFamily: true, IsVirtual: true, IsAbstract: false }).IsTrue();
    }

    /// <summary>A real recorder retains drawing and publishes a visual transaction on close.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecorderAndVisualTransactionsRetainRealDrawing()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var visual = new DrawingVisual();
        var transaction = visual.RenderOpen();
        transaction.DrawRectangle(brush, null, default);
        transaction.Close();
        ((IDisposable)transaction).Dispose();
        var recorder = new DrawingRecorder();
        visual.RenderDrawing(recorder);
        recorder.Close();
        recorder.Dispose();
        var published = recorder.Commands.Count == 1 && recorder.Commands[0] is RectangleDrawCommand rectangle &&
            ReferenceEquals(rectangle.Brush, brush);
        var closed = CaptureFailure(recorder.Close) is ObjectDisposedException;
        await Assert.That(published).IsTrue();
        await Assert.That(closed).IsTrue();
    }

    /// <summary>Null formatted text remains a no-op after the overridable verification hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullFormattedTextVerifiesBeforeReturningWithoutRecording()
    {
        var recorder = new VerificationRecorder();
        recorder.DrawText(null!, default);
        var verified = recorder.Verifications > 0;
        var empty = recorder.Commands.Count == 0;
        recorder.Close();
        var closedNull = CaptureFailure(() => recorder.DrawText(null!, default));
        await Assert.That(verified && empty).IsTrue();
        await Assert.That(closedNull is ObjectDisposedException).IsTrue();
    }

    /// <summary>Foreign-thread failures leave the owning thread able to draw and publish.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadDrawingCloseAndDisposeDoNotCloseTheTransaction()
    {
        var visual = new DrawingVisual();
        var transaction = visual.RenderOpen();
        Exception?[] failures = new Exception?[ForeignOperationCount];
        var worker = new Thread(() =>
        {
            failures[0] = CaptureFailure(() => transaction.DrawRectangle(null, null, default));
            failures[1] = CaptureFailure(transaction.Close);
            failures[2] = CaptureFailure(((IDisposable)transaction).Dispose);
        });
        worker.Start();
        worker.Join();
        transaction.DrawRectangle(new SolidColorBrush(Colors.Blue), null, default);
        transaction.Close();
        ((IDisposable)transaction).Dispose();
        var output = new DrawingRecorder();
        visual.RenderDrawing(output);
        var count = output.Commands.Count;
        output.Dispose();
        var rejected = Array.TrueForAll(failures, static failure => failure is InvalidOperationException);
        await Assert.That(rejected).IsTrue();
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Captures an operation failure without moving owner-thread operations across awaits.</summary>
    /// <param name="operation">The operation to execute synchronously.</param>
    /// <returns>The actual exception, or null when the operation succeeds.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Observes the real verification hook without replacing recorder behavior.</summary>
    private sealed class VerificationRecorder : DrawingRecorder
    {
        /// <summary>Gets the number of verification calls.</summary>
        public int Verifications { get; private set; }

        /// <inheritdoc/>
        protected override void VerifyApiNonstructuralChange()
        {
            Verifications++;
            base.VerifyApiNonstructuralChange();
        }
    }
}

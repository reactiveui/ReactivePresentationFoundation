// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks RelativeSource initialization against the WPF source state machine.</summary>
/// <remarks>These are source-derived expectations; native WPF was not executed.</remarks>
public sealed class RelativeSourceInitializationParityTests
{
    /// <summary>An unset instance is returned by ProvideValue but cannot complete initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UninitializedSourceProvidesItselfAndSerializesAncestorProperties()
    {
        var source = new RelativeSource();
        var initialMode = source.Mode;
        var initialLevel = source.AncestorLevel;
        var provided = source.ProvideValue(null);
        var endFailure = CaptureFailure(() => ((ISupportInitialize)source).EndInit());
        var typeSerialization = source.ShouldSerializeAncestorType();
        var levelSerialization = source.ShouldSerializeAncestorLevel();
        ((ISupportInitialize)source).BeginInit();
        source.Mode = RelativeSourceMode.Self;
        ((ISupportInitialize)source).EndInit();
        var completed = source.ProvideValue(null);

        await Assert.That(initialMode).IsEqualTo(RelativeSourceMode.FindAncestor);
        await Assert.That(initialLevel).IsEqualTo(-1);
        await Assert.That(provided).IsSameReferenceAs(source);
        await Assert.That(endFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(typeSerialization && levelSerialization).IsTrue();
        await Assert.That(completed).IsSameReferenceAs(RelativeSource.Self);
    }

    /// <summary>Setting even a null type locks the default mode and initializes its level.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullTypeInitializesAncestorModeButDoesNotCompleteIt()
    {
        var source = new RelativeSource { AncestorType = null };
        var modeChange = CaptureFailure(() => source.Mode = RelativeSourceMode.Self);
        var endFailure = CaptureFailure(() => ((ISupportInitialize)source).EndInit());
        var provided = source.ProvideValue(null);
        source.AncestorType = typeof(Border);
        ((ISupportInitialize)source).EndInit();
        source.AncestorType = null;
        var resetFailure = CaptureFailure(() => ((ISupportInitialize)source).EndInit());

        await Assert.That(source.Mode).IsEqualTo(RelativeSourceMode.FindAncestor);
        await Assert.That(source.AncestorLevel).IsEqualTo(1);
        await Assert.That(modeChange).IsTypeOf<InvalidOperationException>();
        await Assert.That(endFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(resetFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(provided).IsSameReferenceAs(source);
        await Assert.That(source.ShouldSerializeAncestorType() && source.ShouldSerializeAncestorLevel()).IsTrue();
    }

    /// <summary>An invalid level leaves an unset instance available for another mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidLevelDoesNotLockUninitializedMode()
    {
        var source = new RelativeSource();
        var failure = CaptureFailure(() => source.AncestorLevel = 0);
        var levelAfterFailure = source.AncestorLevel;
        source.Mode = RelativeSourceMode.TemplatedParent;
        source.Mode = RelativeSourceMode.TemplatedParent;
        ((ISupportInitialize)source).EndInit();

        await Assert.That(failure).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(((ArgumentOutOfRangeException)failure!).ParamName).IsEqualTo("AncestorLevel cannot be set to less than 1.");
        await Assert.That(levelAfterFailure).IsEqualTo(-1);
        await Assert.That(source.AncestorLevel).IsEqualTo(0);
        await Assert.That(source.ProvideValue(null)).IsSameReferenceAs(RelativeSource.TemplatedParent);
    }

    /// <summary>Mode and qualifier validation occur in WPF constructor and setter order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidationPreservesExceptionTypeAndParameterName()
    {
        const RelativeSourceMode invalidMode = (RelativeSourceMode)int.MaxValue;
        var invalidConstructor = CaptureFailure(static () => _ = new RelativeSource(invalidMode, typeof(Border), 0));
        var invalidSetter = CaptureFailure(static () => new RelativeSource().Mode = invalidMode);
        var immutable = CaptureFailure(static () => new RelativeSource(RelativeSourceMode.Self).Mode = invalidMode);
        var wrongQualifier = CaptureFailure(static () => _ = new RelativeSource(RelativeSourceMode.Self, typeof(Border), -1));
        var invalidAncestorLevel = CaptureFailure(static () => _ = new RelativeSource(RelativeSourceMode.FindAncestor, null, 0));

        await Assert.That(invalidConstructor).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)invalidConstructor!).ParamName).IsEqualTo("mode");
        await Assert.That(invalidSetter).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)invalidSetter!).ParamName).IsEqualTo("mode");
        await Assert.That(immutable).IsTypeOf<InvalidOperationException>();
        await Assert.That(wrongQualifier).IsTypeOf<InvalidOperationException>();
        await Assert.That(invalidAncestorLevel).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(((ArgumentOutOfRangeException)invalidAncestorLevel!).ParamName).IsEqualTo("AncestorLevel cannot be set to less than 1.");
    }

    /// <summary>Captures a synchronous validation failure.</summary>
    /// <param name="action">The operation to perform.</param>
    /// <returns>The thrown exception, or null if the operation succeeds.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}

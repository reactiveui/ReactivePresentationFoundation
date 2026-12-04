// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the gesture recognizer follows the contract of WPF with and without a recognizer; the system without one is made with an engine that has no recognizer.</summary>
public sealed class GestureRecognizerContractTests
{
    /// <summary>A value that is no member of <see cref="ApplicationGesture"/>.</summary>
    private const int InvalidGesture = 12_345;

    /// <summary>The number of gestures that are enabled by the list of two.</summary>
    private const int TwoGestures = 2;

    /// <summary>The number of strokes that is one more than a gesture can have.</summary>
    private const int TooManyStrokes = 3;

    /// <summary>The constructors accept the default, a list and AllGestures alone, and the recognizer reports that it is unavailable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidConstructorsAreAcceptedAndNothingIsAvailable()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        using var all = new GestureRecognizer();
        using var some = new GestureRecognizer([ApplicationGesture.Tap, ApplicationGesture.Circle]);

        await Assert.That(all.IsRecognizerAvailable).IsFalse();
        await Assert.That(some.IsRecognizerAvailable).IsFalse();
    }

    /// <summary>The constructor rejects null, an empty list, a gesture that is not defined, a repeated gesture, and AllGestures with another gesture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidGestureListsAreRejected()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        await Assert.That(static () => new GestureRecognizer(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new GestureRecognizer([])).Throws<ArgumentException>();
        await Assert.That(static () => new GestureRecognizer([(ApplicationGesture)InvalidGesture])).Throws<ArgumentException>();
        await Assert.That(static () => new GestureRecognizer([ApplicationGesture.Tap, ApplicationGesture.Tap])).Throws<ArgumentException>();
        await Assert.That(static () => new GestureRecognizer([ApplicationGesture.AllGestures, ApplicationGesture.Tap])).Throws<ArgumentException>();
    }

    /// <summary>Setting, getting and recognizing throw while no recognizer exists, and more than two strokes are an argument error before that.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MembersThatNeedARecognizerThrow()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        using var recognizer = new GestureRecognizer();
        var strokes = new StrokeCollection();
        for (var index = 0; index < TooManyStrokes; index++)
        {
            strokes.Add(new Stroke(new StylusPointCollection([new Point(0, 0), new Point(1, 1)])));
        }

        await Assert.That(() => recognizer.GetEnabledGestures()).Throws<InvalidOperationException>();
        await Assert.That(() => recognizer.SetEnabledGestures([ApplicationGesture.Tap])).Throws<InvalidOperationException>();
        await Assert.That(() => recognizer.Recognize(new())).Throws<InvalidOperationException>();
        await Assert.That(() => recognizer.Recognize(strokes)).Throws<ArgumentException>();
        await Assert.That(() => recognizer.Recognize(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>With a recognizer the members work: the default enables all gestures, the lists are validated, and recognizing needs at most two strokes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MembersWorkWithARecognizer()
    {
        using var recognizer = new GestureRecognizer();
        var strokes = new StrokeCollection();
        for (var index = 0; index < TooManyStrokes; index++)
        {
            strokes.Add(new Stroke(new StylusPointCollection([new Point(0, 0), new Point(1, 1)])));
        }

        await Assert.That(recognizer.IsRecognizerAvailable).IsTrue();
        await Assert.That(recognizer.GetEnabledGestures().Count).IsEqualTo(1);
        recognizer.SetEnabledGestures([ApplicationGesture.Tap, ApplicationGesture.Circle]);
        await Assert.That(recognizer.GetEnabledGestures().Count).IsEqualTo(TwoGestures);
        await Assert.That(() => recognizer.SetEnabledGestures([ApplicationGesture.Tap, ApplicationGesture.Tap])).Throws<ArgumentException>();
        await Assert.That(recognizer.GetEnabledGestures().Count).IsEqualTo(TwoGestures);
        await Assert.That(() => recognizer.Recognize(strokes)).Throws<ArgumentException>();
        await Assert.That(() => recognizer.Recognize(null!)).Throws<ArgumentNullException>();
        await Assert.That(recognizer.Recognize(new()).Count).IsEqualTo(0);
    }

    /// <summary>A disposed recognizer throws an object disposed exception from every member, and disposing again is allowed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADisposedRecognizerRefusesUse()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        var recognizer = new GestureRecognizer();
        recognizer.Dispose();
        recognizer.Dispose();

        await Assert.That(() => recognizer.IsRecognizerAvailable).Throws<ObjectDisposedException>();
        await Assert.That(() => recognizer.GetEnabledGestures()).Throws<ObjectDisposedException>();
        await Assert.That(() => recognizer.SetEnabledGestures([ApplicationGesture.Tap])).Throws<ObjectDisposedException>();
    }
}

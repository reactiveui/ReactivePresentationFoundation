// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the gesture recognizer follows the contract of WPF on a system without a handwriting recognizer.</summary>
public sealed class GestureRecognizerContractTests
{
    /// <summary>A value that is no member of <see cref="ApplicationGesture"/>.</summary>
    private const int InvalidGesture = 12_345;

    /// <summary>The number of strokes that is one more than a gesture can have.</summary>
    private const int TooManyStrokes = 3;

    /// <summary>The constructors accept the default, a list and AllGestures alone, and the recognizer reports that it is unavailable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidConstructorsAreAcceptedAndNothingIsAvailable()
    {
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

    /// <summary>A disposed recognizer throws an object disposed exception from every member, and disposing again is allowed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADisposedRecognizerRefusesUse()
    {
        var recognizer = new GestureRecognizer();
        recognizer.Dispose();
        recognizer.Dispose();

        await Assert.That(() => recognizer.IsRecognizerAvailable).Throws<ObjectDisposedException>();
        await Assert.That(() => recognizer.GetEnabledGestures()).Throws<ObjectDisposedException>();
        await Assert.That(() => recognizer.SetEnabledGestures([ApplicationGesture.Tap])).Throws<ObjectDisposedException>();
    }
}

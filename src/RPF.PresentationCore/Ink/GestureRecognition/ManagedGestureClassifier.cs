// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>Recognizes application gestures in one or two strokes by the rules for legs and counts and by matching shapes against templates, and ranks what it finds.</summary>
internal static class ManagedGestureClassifier
{
    /// <summary>The error up to which a match has a strong confidence.</summary>
    private const double StrongError = 0.45;

    /// <summary>The error up to which a match has an intermediate confidence.</summary>
    private const double IntermediateError = 0.75;

    /// <summary>The error by which an alternative may be worse than the best match and still be reported.</summary>
    private const double AlternateMargin = 0.3;

    /// <summary>The largest number of gestures that are reported.</summary>
    private const int MaximumResults = 3;

    /// <summary>Recognizes gestures.</summary>
    /// <param name="strokes">The strokes, one or two.</param>
    /// <param name="enabledGestures">The gestures that may be reported.</param>
    /// <returns>The gestures from the best to the worst match, or <see cref="ApplicationGesture.NoGesture"/> when none matches.</returns>
    internal static GestureRecognitionResult[] Recognize(GestureStroke[] strokes, ApplicationGesture[] enabledGestures) => Rank(Evaluate(strokes), enabledGestures);

    /// <summary>Finds every gesture that the strokes can be, with the error of the match.</summary>
    /// <param name="strokes">The strokes, one or two.</param>
    /// <returns>The candidates in no particular order.</returns>
    internal static List<GestureCandidate> Evaluate(GestureStroke[] strokes)
    {
        var candidates = new List<GestureCandidate>();
        if (strokes.Length == 1)
        {
            EvaluateOne(strokes[0], candidates);
        }
        else
        {
            EvaluateTwo(strokes[0], strokes[1], candidates);
        }

        return candidates;
    }

    /// <summary>Maps the error of a match to a confidence.</summary>
    /// <param name="error">The error.</param>
    /// <returns>The confidence.</returns>
    internal static RecognitionConfidence ConfidenceOf(double error)
    {
        if (error <= StrongError)
        {
            return RecognitionConfidence.Strong;
        }

        return error <= IntermediateError ? RecognitionConfidence.Intermediate : RecognitionConfidence.Poor;
    }

    /// <summary>Looks for the gestures of one stroke.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="candidates">Receives the gestures.</param>
    private static void EvaluateOne(GestureStroke stroke, List<GestureCandidate> candidates)
    {
        if (stroke.Diagonal <= GestureCompoundRules.TapSize)
        {
            GestureCompoundRules.EvaluateTap(stroke, candidates);
            return;
        }

        if (stroke.Diagonal < GestureCompoundRules.MinimumShapeSize)
        {
            return;
        }

        GesturePolylineRules.Evaluate(stroke, candidates);
        GestureCompoundRules.EvaluateScratchOut(stroke, candidates);
        GestureTemplateMatcher.Evaluate(stroke, false, candidates);
    }

    /// <summary>Looks for the gestures of two strokes.</summary>
    /// <param name="first">The stroke that was drawn first.</param>
    /// <param name="second">The stroke that was drawn second.</param>
    /// <param name="candidates">Receives the gestures.</param>
    private static void EvaluateTwo(GestureStroke first, GestureStroke second, List<GestureCandidate> candidates)
    {
        GestureCompoundRules.EvaluateDoubleTap(first, second, candidates);
        GestureCompoundRules.EvaluateExclamation(first, second, candidates);
        if (first.Diagonal <= GestureCompoundRules.TapSize && second.Diagonal <= GestureCompoundRules.TapSize)
        {
            return;
        }

        var firstWays = new[] { first, first.Reversed() };
        var secondWays = new[] { second, second.Reversed() };
        for (var one = 0; one < firstWays.Length; one++)
        {
            for (var two = 0; two < secondWays.Length; two++)
            {
                EvaluateJoined(GestureStroke.Join(firstWays[one], secondWays[two]), candidates);
                EvaluateJoined(GestureStroke.Join(secondWays[two], firstWays[one]), candidates);
            }
        }
    }

    /// <summary>Matches the path of two strokes that are joined into one against the gestures that can have two strokes.</summary>
    /// <param name="joined">The joined strokes.</param>
    /// <param name="candidates">Receives the gestures.</param>
    private static void EvaluateJoined(GestureStroke joined, List<GestureCandidate> candidates)
    {
        if (joined.Diagonal >= GestureCompoundRules.MinimumShapeSize)
        {
            GestureTemplateMatcher.Evaluate(joined, true, candidates);
        }
    }

    /// <summary>Keeps the enabled gestures, ordered by error, with the best match of each gesture, and converts them to results.</summary>
    /// <param name="candidates">The candidates.</param>
    /// <param name="enabledGestures">The gestures that may be reported.</param>
    /// <returns>The results, or a result for no gesture.</returns>
    private static GestureRecognitionResult[] Rank(List<GestureCandidate> candidates, ApplicationGesture[] enabledGestures)
    {
        candidates.Sort(static (left, right) =>
        {
            var byError = left.Error.CompareTo(right.Error);
            return byError != 0 ? byError : left.Gesture.CompareTo(right.Gesture);
        });
        var results = new List<GestureRecognitionResult>(MaximumResults);
        var best = 0.0;
        for (var index = 0; index < candidates.Count && results.Count < MaximumResults; index++)
        {
            var candidate = candidates[index];
            if (!ApplicationGestureValidator.IsEnabled(enabledGestures, candidate.Gesture) || Reported(results, candidate.Gesture))
            {
                continue;
            }

            if (results.Count == 0)
            {
                best = candidate.Error;
            }
            else if (candidate.Error > best + AlternateMargin)
            {
                break;
            }

            results.Add(new(ConfidenceOf(candidate.Error), candidate.Gesture));
        }

        if (results.Count == 0)
        {
            results.Add(new(RecognitionConfidence.Strong, ApplicationGesture.NoGesture));
        }

        return results.ToArray();
    }

    /// <summary>Determines whether a gesture is already among the results.</summary>
    /// <param name="results">The results.</param>
    /// <param name="gesture">The gesture.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool Reported(List<GestureRecognitionResult> results, ApplicationGesture gesture)
    {
        for (var index = 0; index < results.Count; index++)
        {
            if (results[index].ApplicationGesture == gesture)
            {
                return true;
            }
        }

        return false;
    }
}

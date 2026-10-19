// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13 GestureRecognitionResult.cs.
namespace System.Windows.Ink;

/// <summary>Contains the result of recognizing an ink gesture.</summary>
public class GestureRecognitionResult
{
    /// <summary>The recognition confidence.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1169", Justification = "The canonical runtime field is mutable.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "The canonical runtime field is mutable.")]
    private RecognitionConfidence _confidence;

    /// <summary>The recognized gesture.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1169", Justification = "The canonical runtime field is mutable.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "The canonical runtime field is mutable.")]
    private ApplicationGesture _gesture;

    /// <summary>Initializes a new instance of the <see cref="GestureRecognitionResult"/> class.</summary>
    /// <param name="confidence">The confidence assigned to the recognized gesture.</param>
    /// <param name="gesture">The recognized gesture.</param>
    internal GestureRecognitionResult(RecognitionConfidence confidence, ApplicationGesture gesture)
    {
        _confidence = confidence;
        _gesture = gesture;
    }

    /// <summary>Gets the confidence assigned to the recognized gesture.</summary>
    public RecognitionConfidence RecognitionConfidence => _confidence;

    /// <summary>Gets the recognized gesture.</summary>
    public ApplicationGesture ApplicationGesture => _gesture;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/GestureRecognizer/NativeRecognizer.cs.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The gesture recognizer of the Tablet PC component of Windows, reached through <see cref="IMshwgstApi"/>.</summary>
internal sealed class NativeGestureEngine : IGestureRecognizerEngine
{
    /// <summary>The class of the gesture recognizer.</summary>
    internal static readonly Guid GestureRecognizerClass = new("BED9A940-7D48-48E3-9A68-F4887A5A1B2E");

    /// <summary>The functions of the library.</summary>
    private readonly IMshwgstApi _api;

    /// <summary>The handle of the recognizer, which lives as long as the process.</summary>
    private readonly nint _recognizer;

    /// <summary>Initializes a new instance of the <see cref="NativeGestureEngine"/> class.</summary>
    /// <param name="api">The functions of the library.</param>
    /// <param name="recognizer">The handle of the recognizer.</param>
    private NativeGestureEngine(IMshwgstApi api, nint recognizer)
    {
        _api = api;
        _recognizer = recognizer;
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">The recognizer could not create a context.</exception>
    public IGestureRecognizerContext? CreateContext()
    {
        var hr = _api.CreateContext(_recognizer, out var context);
        if (hr < 0 || context == 0)
        {
            throw new InvalidOperationException("The gesture recognizer could not be created.");
        }

        return new NativeGestureContext(_api, context);
    }

    /// <summary>Creates the engine when the library is loaded and creates its gesture recognizer.</summary>
    /// <param name="api">The functions of the library, or null when the component is not installed.</param>
    /// <returns>The engine, or <see langword="null"/> when there is no recognizer.</returns>
    internal static NativeGestureEngine? TryCreate(IMshwgstApi? api)
    {
        if (api is null)
        {
            return null;
        }

        var hr = api.CreateRecognizer(in GestureRecognizerClass, out var recognizer);
        return hr < 0 || recognizer == 0 ? null : new(api, recognizer);
    }
}

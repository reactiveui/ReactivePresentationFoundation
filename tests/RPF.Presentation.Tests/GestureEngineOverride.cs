// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace RPF.Presentation.Tests;

/// <summary>Replaces the gesture recognizer engine of the process for the flow of execution of a test, so a test can run as on a system without a recognizer.</summary>
internal static class GestureEngineOverride
{
    /// <summary>The name of the type that selects the engine.</summary>
    private const string EnginesTypeName = "MS.Internal.Ink.GestureRecognition.GestureRecognizerEngines";

    /// <summary>The binding flags of the internal static members of the type.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Static;

    /// <summary>Makes every gesture recognizer created until the result is disposed find no recognizer.</summary>
    /// <returns>The scope, which restores the previous engine when it is disposed.</returns>
    internal static IDisposable WithoutRecognizer()
    {
        var engines = typeof(GestureRecognizer).Assembly.GetType(EnginesTypeName, true)!;
        var overrideProperty = engines.GetProperty("Override", Internal)!;
        var none = engines.GetProperty("None", Internal)!.GetValue(null);
        var previous = overrideProperty.GetValue(null);
        overrideProperty.SetValue(null, none);
        return new Scope(overrideProperty, previous);
    }

    /// <summary>Restores the engine that was replaced.</summary>
    /// <param name="property">The property that holds the replacement.</param>
    /// <param name="previous">The previous value.</param>
    private sealed class Scope(PropertyInfo property, object? previous) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose() => property.SetValue(null, previous);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies publication after genuine derived application construction.</summary>
[NotInParallel]
public sealed class ApplicationTests
{
    /// <summary>Keeps Current unavailable during construction and publishes the completed instance without replacement.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ActivateApplicationPublishesCompletedDerivedInstance()
    {
        var currentField = typeof(Application).GetField("_current", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application current field was not found.");
        var previous = currentField.GetValue(null);
        try
        {
            currentField.SetValue(null, null);
            var application = new ConstructedApplication();
            var replacement = new ConstructedApplication();
            var unpublished = CaptureCurrentFailure();
            RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            var firstActivation = Application.Current;
            RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            var repeatedActivation = Application.Current;
            var replacementRejected = CaptureActivationFailure(replacement);
            var constructorRejected = CaptureConstructionFailure();
            await Assert.That(application.ConstructionCompleted).IsTrue();
            await Assert.That(application.SawUnavailableCurrentInsideConstructor).IsTrue();
            await Assert.That(replacement.SawUnavailableCurrentInsideConstructor).IsTrue();
            await Assert.That(unpublished).IsTrue();
            await Assert.That(firstActivation).IsSameReferenceAs(application);
            await Assert.That(((ConstructedApplication)firstActivation).ConstructionCompleted).IsTrue();
            await Assert.That(repeatedActivation).IsSameReferenceAs(application);
            await Assert.That(replacementRejected).IsTrue();
            await Assert.That(constructorRejected).IsTrue();
            await Assert.That(Application.Current).IsSameReferenceAs(application);
            await Assert.That(static () => RPF.Presentation.PresentationRuntime.ActivateApplication(null!)).Throws<ArgumentNullException>();
        }
        finally
        {
            currentField.SetValue(null, previous);
        }
    }

    /// <summary>Observes the public Current rejection without publishing any instance.</summary>
    /// <returns>Whether Current is unavailable.</returns>
    private static bool CaptureCurrentFailure()
    {
        try
        {
            _ = Application.Current;
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Observes rejection of a separately completed replacement instance.</summary>
    /// <param name="application">The completed replacement candidate.</param>
    /// <returns>Whether activation rejects the replacement.</returns>
    private static bool CaptureActivationFailure(Application application)
    {
        try
        {
            PresentationRuntime.ActivateApplication(application);
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Observes constructor validation after an application has been activated.</summary>
    /// <returns>Whether construction rejects a second application.</returns>
    private static bool CaptureConstructionFailure()
    {
        try
        {
            _ = new Application();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Records completion at the end of the derived constructor.</summary>
    private sealed class ConstructedApplication : Application
    {
        /// <summary>Initializes a new instance of the <see cref="ConstructedApplication"/> class.</summary>
        public ConstructedApplication()
        {
            SawUnavailableCurrentInsideConstructor = CaptureCurrentFailure();
            ConstructionCompleted = true;
        }

        /// <summary>Gets whether the real derived constructor observed Current as unavailable.</summary>
        public bool SawUnavailableCurrentInsideConstructor { get; }

        /// <summary>Gets whether the derived constructor reached its final statement.</summary>
        public bool ConstructionCompleted { get; }
    }
}

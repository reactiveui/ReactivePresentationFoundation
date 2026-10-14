// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies genuine base-constructor publication before derived application initialization.</summary>
[NotInParallel]
public sealed class ApplicationTests
{
    /// <summary>Observes the actual current instance inside derived construction and verifies idempotent activation.</summary>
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
            var constructorCurrent = Application.Current;
            RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            var firstActivation = Application.Current;
            RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            var repeatedActivation = Application.Current;
            await Assert.That(application.ConstructionCompleted).IsTrue();
            await Assert.That(application.SawCurrentInsideConstructor).IsTrue();
            await Assert.That(constructorCurrent).IsSameReferenceAs(application);
            await Assert.That(firstActivation).IsSameReferenceAs(application);
            await Assert.That(((ConstructedApplication)firstActivation).ConstructionCompleted).IsTrue();
            await Assert.That(repeatedActivation).IsSameReferenceAs(application);
            await Assert.That(static () => RPF.Presentation.PresentationRuntime.ActivateApplication(null!)).Throws<ArgumentNullException>();
        }
        finally
        {
            currentField.SetValue(null, previous);
        }
    }

    /// <summary>Records completion at the end of the derived constructor.</summary>
    private sealed class ConstructedApplication : Application
    {
        /// <summary>Initializes a new instance of the <see cref="ConstructedApplication"/> class.</summary>
        public ConstructedApplication()
        {
            SawCurrentInsideConstructor = ReferenceEquals(Current, this);
            ConstructionCompleted = true;
        }

        /// <summary>Gets whether the real derived constructor observed its own current instance.</summary>
        public bool SawCurrentInsideConstructor { get; }

        /// <summary>Gets whether the derived constructor reached its final statement.</summary>
        public bool ConstructionCompleted { get; }
    }
}

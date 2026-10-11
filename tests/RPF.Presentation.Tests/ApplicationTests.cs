// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies that application publication follows derived construction.</summary>
[NotInParallel]
public sealed class ApplicationTests
{
    /// <summary>Publishes the completed instance only through explicit activation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ActivateApplicationPublishesCompletedDerivedInstance()
    {
        var currentField = typeof(Application).GetField("_current", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application current field was not found.");
        var previous = currentField.GetValue(null);
        try
        {
            var application = new ConstructedApplication();
            await Assert.That(application.ConstructionCompleted).IsTrue();
            if (previous is null)
            {
                await Assert.That(static () => Application.Current).Throws<InvalidOperationException>();
            }
            else
            {
                await Assert.That(Application.Current).IsSameReferenceAs(previous);
            }

            RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            await Assert.That(Application.Current).IsSameReferenceAs(application);
            await Assert.That(((ConstructedApplication)Application.Current).ConstructionCompleted).IsTrue();

            RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            await Assert.That(Application.Current).IsSameReferenceAs(application);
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
        public ConstructedApplication() => ConstructionCompleted = true;

        /// <summary>Gets whether the derived constructor reached its final statement.</summary>
        public bool ConstructionCompleted { get; }
    }
}
